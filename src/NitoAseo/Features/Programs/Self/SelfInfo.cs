using System;
using System.IO;
using System.Reflection;

namespace NitoAseo.Features.Programs.Self;

/// <summary>Datos de la propia Nito-Aseo para mostrarla en la lista de programas.</summary>
public static class SelfInfo
{
    public const string DisplayName = "Nito-Aseo";

    public static string AppDirectory => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    public static string SettingsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nito-Aseo");

    /// <summary>¿Esta entrada del registro es Nito-Aseo (si algún día se instala con instalador)?</summary>
    public static bool Matches(InstalledProgram program)
        => program.DisplayName.Equals(DisplayName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Entrada "sintética" cuando Nito-Aseo es portable (sin instalador).</summary>
    public static InstalledProgram CreateEntry()
    {
        var exe = Environment.ProcessPath;
        DateOnly? installDate = null;
        long? sizeKb = null;

        try
        {
            if (exe is not null)
                installDate = DateOnly.FromDateTime(File.GetCreationTime(exe));

            long bytes = 0;
            foreach (var file in new DirectoryInfo(AppDirectory).EnumerateFiles())
                bytes += file.Length;
            sizeKb = bytes / 1024;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        var version = Assembly.GetExecutingAssembly().GetName().Version;

        return new InstalledProgram
        {
            DisplayName = DisplayName,
            Publisher = "Nito-Aseo",
            Version = version is null ? null : $"{version.Major}.{version.Minor}.{version.Build}",
            InstallDate = installDate,
            EstimatedSizeKb = sizeKb,
            InstallLocation = AppDirectory,
            MainExecutable = exe,
            Scope = InstallScope.User,
            IsSelf = true,
        };
    }
}
