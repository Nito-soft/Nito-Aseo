using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NitoAseo.Features.Programs.Self;

/// <summary>Por qué no se puede borrar la carpeta de la app (el texto lo pone el catálogo del modo activo).</summary>
public enum SelfFolderProblem
{
    NotOurFolder,
    ProtectedFolder,
    SourceCodeNearby,
    CouldNotCheck,
}

/// <param name="Problem">Null si es seguro borrar los archivos de la app.</param>
/// <param name="OwnFiles">Solo los archivos PROPIOS de Nito-Aseo (nunca otros archivos de esa carpeta).</param>
/// <param name="RemoveEmptyFolder">Si la carpeta queda vacía y no es una carpeta importante, se quita (rmdir sin /s).</param>
public sealed record SelfRemovalPlan(string AppFolder, string SettingsFolder, SelfFolderProblem? Problem,
    IReadOnlyList<string> OwnFiles, bool RemoveEmptyFolder)
{
    public bool CanDeleteAppFiles => Problem is null;
}

/// <summary>
/// Desinstala la versión portable de Nito-Aseo sin intentar borrarse mientras está en uso:
///   1. Escribe un pequeño script .cmd en %TEMP%.
///   2. Lo lanza oculto y la app se cierra.
///   3. El script espera a que el proceso de Nito-Aseo termine (máx. ~60 s),
///      borra SOLO los archivos propios de la app (NitoAseo.*, Assets\…), sus ajustes, y se borra a sí mismo.
/// Seguridad: NUNCA borra la carpeta entera con rmdir /s. Si alguien ejecutó NitoAseo.exe desde
/// Descargas o el Escritorio, el resto de sus archivos no se toca. La carpeta solo se quita si queda vacía
/// (rmdir sin /s, que falla si hay algo dentro) y no es una carpeta importante.
/// </summary>
public sealed class SelfUninstaller
{
    private const int MaxWaitSeconds = 60;

    public SelfRemovalPlan CreatePlan()
    {
        string appFolder = SelfInfo.AppDirectory;
        string settingsFolder = SelfInfo.SettingsDirectory;

        var problem = CheckAppFolder(appFolder);
        var ownFiles = problem is null ? FindOwnFiles(appFolder) : Array.Empty<string>();
        bool removeFolder = problem is null && !IsProtected(Path.TrimEndingDirectorySeparator(Path.GetFullPath(appFolder)));
        return new SelfRemovalPlan(appFolder, settingsFolder, problem, ownFiles, removeFolder);
    }

    /// <summary>Lanza el script de limpieza. Después hay que cerrar la app.</summary>
    public bool TrySchedule(SelfRemovalPlan plan, out string? error)
    {
        error = null;
        try
        {
            int pid = Environment.ProcessId;
            string scriptPath = Path.Combine(Path.GetTempPath(), $"NitoAseo-desinstalar-{pid}.cmd");
            File.WriteAllText(scriptPath, BuildScript(plan, pid), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            var startInfo = new ProcessStartInfo("cmd.exe", $"/c \"\"{scriptPath}\"\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetTempPath(), // nunca dentro de la carpeta que se va a borrar
            };

            using var _ = Process.Start(startInfo);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            error = ex.Message;
            return false;
        }
    }

    private static string BuildScript(SelfRemovalPlan plan, int pid)
    {
        static string Escape(string path) => path.Replace("%", "%%");

        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("chcp 65001 >nul");
        sb.AppendLine("set /a tries=0");
        sb.AppendLine(":wait");
        sb.AppendLine($"tasklist /FI \"PID eq {pid}\" /NH 2>nul | find \"{pid}\" >nul");
        sb.AppendLine("if errorlevel 1 goto remove");
        sb.AppendLine("set /a tries+=1");
        sb.AppendLine($"if %tries% geq {MaxWaitSeconds} goto remove");
        sb.AppendLine("ping -n 2 127.0.0.1 >nul");
        sb.AppendLine("goto wait");
        sb.AppendLine(":remove");
        if (plan.CanDeleteAppFiles)
        {
            // Archivo por archivo: solo lo que es de Nito-Aseo.
            foreach (var file in plan.OwnFiles)
                sb.AppendLine($"del /f /q \"{Escape(file)}\" 2>nul");

            // Carpetas de la app solo si quedaron vacías (rmdir SIN /s no borra nada que tenga contenido).
            sb.AppendLine($"rmdir \"{Escape(Path.Combine(plan.AppFolder, "Assets", "Fonts"))}\" 2>nul");
            sb.AppendLine($"rmdir \"{Escape(Path.Combine(plan.AppFolder, "Assets"))}\" 2>nul");
            sb.AppendLine($"rmdir \"{Escape(Path.Combine(plan.AppFolder, "Legal"))}\" 2>nul");
            if (plan.RemoveEmptyFolder)
                sb.AppendLine($"rmdir \"{Escape(plan.AppFolder)}\" 2>nul");
        }

        // Los ajustes viven en %LOCALAPPDATA%\Nito-Aseo: esa carpeta es solo nuestra.
        if (IsOurSettingsFolder(plan.SettingsFolder))
            sb.AppendLine($"rmdir /s /q \"{Escape(plan.SettingsFolder)}\"");

        // DLL nativas de WPF que el .exe autocontenido extrae la primera vez. Carpeta con nuestro nombre exacto.
        string extracted = Path.Combine(Path.GetTempPath(), ".net", "NitoAseo");
        if (Directory.Exists(extracted))
            sb.AppendLine($"rmdir /s /q \"{Escape(Path.TrimEndingDirectorySeparator(extracted))}\" 2>nul");
        sb.AppendLine("del \"%~f0\"");
        return sb.ToString();
    }

    /// <summary>Devuelve null si es seguro borrar la carpeta; si no, el motivo.</summary>
    private static SelfFolderProblem? CheckAppFolder(string folder)
    {
        try
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));

            // Debe contener el ejecutable de Nito-Aseo.
            if (!File.Exists(Path.Combine(full, "NitoAseo.exe")) && !File.Exists(Path.Combine(full, "NitoAseo.dll")))
                return SelfFolderProblem.NotOurFolder;

            // Ya no es un problema que esté en una carpeta importante (Descargas, Escritorio…):
            // solo se borran los archivos propios y esa carpeta nunca se elimina (ver IsProtected).

            // Si hay código fuente cerca (ejecución desde Visual Studio), no tocamos nada.
            var dir = new DirectoryInfo(full);
            for (int level = 0; dir is not null && level < 6; level++, dir = dir.Parent)
            {
                if (dir.EnumerateFiles("*.sln").Any() || dir.EnumerateFiles("*.slnx").Any() || dir.EnumerateFiles("*.csproj").Any())
                    return SelfFolderProblem.SourceCodeNearby;
            }

            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return SelfFolderProblem.CouldNotCheck;
        }
    }

    private static readonly string[] LegalFiles = { "LICENCIA.txt", "PRIVACIDAD.txt", "AVISOS-DE-TERCEROS.txt" };

    /// <summary>Archivos propios: NitoAseo.* en la carpeta del .exe y los recursos que publicamos en Assets.</summary>
    private static IReadOnlyList<string> FindOwnFiles(string folder)
    {
        var files = new List<string>();
        foreach (var file in Directory.EnumerateFiles(folder, "NitoAseo.*", SearchOption.TopDirectoryOnly))
            files.Add(file);

        string license = Path.Combine(folder, "Assets", "Fonts", "OFL-ChakraPetch.txt");
        if (File.Exists(license))
            files.Add(license);

        // Documentos legales que publicamos (por nombre exacto: nunca otros .txt de esa carpeta).
        foreach (var name in LegalFiles)
        {
            string legal = Path.Combine(folder, "Legal", name);
            if (File.Exists(legal))
                files.Add(legal);
        }

        return files;
    }

    private static bool IsOurSettingsFolder(string folder)
    {
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nito-Aseo");
        return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)),
            Path.TrimEndingDirectorySeparator(expected), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsProtected(string fullPath)
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] protectedFolders =
        {
            Path.GetPathRoot(fullPath) ?? string.Empty,
            profile,
            Path.Combine(profile, "Downloads"),
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Environment.GetEnvironmentVariable("OneDrive") ?? string.Empty,
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        };

        foreach (var folder in protectedFolders)
        {
            if (folder.Length > 0 && string.Equals(
                    Path.TrimEndingDirectorySeparator(folder), fullPath, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
