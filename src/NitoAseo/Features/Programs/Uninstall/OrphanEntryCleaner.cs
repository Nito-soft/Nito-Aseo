using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace NitoAseo.Features.Programs.Uninstall;

/// <summary>
/// Quita de «Programas instalados» una entrada HUÉRFANA: su desinstalador ya no existe en el disco,
/// así que solo queda el nombre en el registro.
/// Reglas de seguridad:
///  • Solo toca la subclave exacta de ese programa bajo ...\CurrentVersion\Uninstall (nunca otra cosa).
///  • Antes de borrar guarda una copia .reg en %LOCALAPPDATA%\Nito-Aseo\respaldos-registro
///    (doble clic en ese archivo la restaura). Si la copia falla, NO se borra.
///  • Entradas de todos los usuarios (HKLM): Windows pide permiso de administrador (UAC).
///  • No deja nada en marcha: dos procesos cortos de reg.exe y listo.
/// </summary>
public sealed class OrphanEntryCleaner
{
    private const int ErrorCancelled = 1223;

    private readonly IInstalledProgramsReader _reader;

    public OrphanEntryCleaner(IInstalledProgramsReader reader)
    {
        _reader = reader;
    }

    public static string BackupFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nito-Aseo", "respaldos-registro");

    public async Task<UninstallResult> RemoveAsync(InstalledProgram program, CancellationToken cancellationToken)
    {
        // Nombre de subclave válido: no vacío y sin separadores (evita salir de ...\Uninstall).
        if (!program.HasRegistryEntry || program.KeyName.IndexOfAny(new[] { '\\', '/' }) >= 0)
            return new(UninstallOutcome.Orphan);

        string keyPath = RegistryInstalledProgramsReader.UninstallPath + "\\" + program.KeyName;
        string hiveName = program.Hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
        string fullKey = hiveName + "\\" + keyPath;
        string viewSwitch = program.View == RegistryView.Registry32 ? "/reg:32" : "/reg:64";

        // 1. Copia de seguridad (sin permisos especiales: leer HKLM no los necesita).
        string backup;
        try
        {
            Directory.CreateDirectory(BackupFolder);
            backup = Path.Combine(BackupFolder,
                $"{SafeFileName(program.DisplayName)}-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.reg");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(UninstallOutcome.OrphanCleanFailed, Detail: ex.Message);
        }

        int? exportCode = await RunRegAsync($"export \"{fullKey}\" \"{backup}\" /y {viewSwitch}", elevated: false, cancellationToken)
            .ConfigureAwait(true);
        if (exportCode != 0 || !File.Exists(backup))
            return new(UninstallOutcome.OrphanCleanFailed, exportCode, "reg export: " + fullKey);

        // 2. Borrar solo esa subclave.
        if (program.Hive == RegistryHive.CurrentUser)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(program.Hive, program.View);
                baseKey.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
            }
            catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
            {
                return new(UninstallOutcome.OrphanCleanFailed, Detail: ex.Message);
            }
        }
        else
        {
            int? deleteCode;
            try
            {
                deleteCode = await RunRegAsync($"delete \"{fullKey}\" /f {viewSwitch}", elevated: true, cancellationToken)
                    .ConfigureAwait(true);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                // No se borró nada: la copia de seguridad sobra.
                TryDelete(backup);
                return new(UninstallOutcome.UacCancelled, ErrorCancelled);
            }

            if (deleteCode != 0 && _reader.StillExists(program))
                return new(UninstallOutcome.OrphanCleanFailed, deleteCode, fullKey);
        }

        // 3. Confirmar releyendo el registro.
        return _reader.StillExists(program)
            ? new(UninstallOutcome.OrphanCleanFailed, Detail: fullKey)
            : new(UninstallOutcome.OrphanCleaned, Detail: backup);
    }

    private static async Task<int?> RunRegAsync(string arguments, bool elevated, CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo("reg.exe", arguments)
        {
            UseShellExecute = elevated,          // runas exige ShellExecute
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        if (elevated)
            info.Verb = "runas";

        using var process = Process.Start(info);
        if (process is null)
            return null;

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(true);
        return process.ExitCode;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (cleaned.Length > 60)
            cleaned = cleaned[..60];
        return cleaned.Length == 0 ? "programa" : cleaned;
    }
}
