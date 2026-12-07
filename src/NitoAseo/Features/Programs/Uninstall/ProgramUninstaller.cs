using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace NitoAseo.Features.Programs.Uninstall;

/// <summary>
/// Ejecuta el desinstalador OFICIAL de cada programa (el mismo que usa Windows),
/// en modo interactivo: la persona ve y controla lo que pasa. Nunca borra archivos por su cuenta.
/// </summary>
public sealed partial class ProgramUninstaller : IProgramUninstaller
{
    private const int ErrorCancelled = 1223;          // UAC cancelado
    private const int ErrorFileNotFound = 2;
    private const int ErrorPathNotFound = 3;
    private const int MsiUserExit = 1602;
    private const int MsiUnknownProduct = 1605;
    private const int MsiAnotherInstall = 1618;
    private const int MsiRebootRequired = 3010;
    private const int MsiRebootInitiated = 1641;

    private readonly IInstalledProgramsReader _reader;
    private readonly OrphanEntryCleaner _orphanCleaner;

    public ProgramUninstaller(IInstalledProgramsReader reader, OrphanEntryCleaner orphanCleaner)
    {
        _reader = reader;
        _orphanCleaner = orphanCleaner;
    }

    public async Task<UninstallResult> UninstallAsync(InstalledProgram program, CancellationToken cancellationToken)
    {
        var failure = TryStart(program, out var process);

        // Si el desinstalador ya no existe, solo queda el nombre: se quita la entrada
        // (con copia de seguridad) para que no se quede atascada en la lista.
        // Lo mismo si la entrada es huérfana (su carpeta ya no existe) y no trae desinstalador:
        // antes acababa en «NoUninstaller» y la persona tenía que limpiar el registro a mano.
        if (failure is { Outcome: UninstallOutcome.Orphan }
            || (failure is { Outcome: UninstallOutcome.NoUninstaller } && program.IsOrphan))
            return await _orphanCleaner.RemoveAsync(program, cancellationToken).ConfigureAwait(true);

        if (failure is not null)
            return failure;

        if (process is null)
            return new(UninstallOutcome.StillPresent);

        int? exitCode;
        using (process)
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(true);
            exitCode = TryGetExitCode(process);
        }

        bool stillThere = _reader.StillExists(program);
        // Los códigos 1602/1605/1618/3010 solo significan eso en msiexec; en otros desinstaladores no.
        bool isMsi = TryBuildCommand(program, out var file, out _) && ExecutableResolver.IsMsiExec(file);
        var result = Interpret(exitCode, stillThere, isMsi);

        // msiexec 1605: Windows Installer ya no conoce el producto, pero su entrada sigue en la lista.
        // Sin esto la fila desaparecía y volvía a salir al pulsar Actualizar.
        if (result.Outcome == UninstallOutcome.AlreadyGone && stillThere)
            return await _orphanCleaner.RemoveAsync(program, cancellationToken).ConfigureAwait(true);

        return result;
    }

    /// <summary>
    /// ¿Para este programa solo se puede quitar su entrada de la lista? Es huérfano y su
    /// desinstalador no existe o no viene. Se usa para avisar en la confirmación antes de empezar.
    /// </summary>
    public static bool IsEntryOnly(InstalledProgram program)
    {
        if (!program.HasRegistryEntry || program.IsSelf)
            return false;

        if (!TryBuildCommand(program, out var file, out _))
            return program.IsOrphan;

        return Path.IsPathRooted(file) && !ExecutableResolver.IsMsiExec(file) && !File.Exists(file);
    }

    public UninstallResult LaunchOnly(InstalledProgram program)
    {
        var failure = TryStart(program, out var process);
        process?.Dispose();
        return failure ?? new(UninstallOutcome.Launched);
    }

    private static UninstallResult? TryStart(InstalledProgram program, out Process? process)
    {
        process = null;

        if (!TryBuildCommand(program, out var file, out var arguments))
            return new(UninstallOutcome.NoUninstaller);

        if (Path.IsPathRooted(file) && !File.Exists(file))
            return new(UninstallOutcome.Orphan, Detail: file);

        try
        {
            // UseShellExecute = true: si el desinstalador necesita administrador, Windows muestra el aviso UAC.
            process = Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true });
            return null;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return new(UninstallOutcome.UacCancelled, ErrorCancelled);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is ErrorFileNotFound or ErrorPathNotFound)
        {
            return new(UninstallOutcome.Orphan, ex.NativeErrorCode, file);
        }
        catch (Win32Exception ex)
        {
            return new(UninstallOutcome.LaunchFailed, ex.NativeErrorCode, ex.Message);
        }
    }

    internal static bool TryBuildCommand(InstalledProgram program, out string file, out string arguments)
    {
        // Programas MSI: la forma más fiable es msiexec /X{código-de-producto}.
        if (program.IsWindowsInstaller && Guid.TryParse(program.KeyName, out _))
        {
            file = "msiexec.exe";
            arguments = "/X" + program.KeyName;
            return true;
        }

        if (!UninstallCommandParser.TryParse(program.UninstallString, out file, out arguments))
            return false;

        // Algunos MSI registran "/I{GUID}" (modificar); lo cambiamos a "/X" (quitar).
        if (ExecutableResolver.IsMsiExec(file))
            arguments = MsiInstallSwitch().Replace(arguments, "/X$1");

        return true;
    }

    private static int? TryGetExitCode(Process process)
    {
        try
        {
            return process.ExitCode;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private static UninstallResult Interpret(int? exitCode, bool stillThere, bool isMsi)
    {
        if (exitCode == ErrorCancelled)
            return new(UninstallOutcome.UacCancelled, exitCode);

        if (isMsi)
        {
            switch (exitCode)
            {
                case MsiUserExit:
                    return new(UninstallOutcome.Cancelled, exitCode);
                case MsiRebootRequired or MsiRebootInitiated:
                    return new(UninstallOutcome.RebootRequired, exitCode);
                case MsiAnotherInstall:
                    return new(UninstallOutcome.AnotherInstallRunning, exitCode);
                case MsiUnknownProduct:
                    return new(UninstallOutcome.AlreadyGone, exitCode);
            }
        }

        if (!stillThere)
            return new(UninstallOutcome.Removed, exitCode);

        // Muchos desinstaladores (p. ej. Inno Setup) se copian a TEMP y cierran el proceso original
        // al instante, así que "sigue registrado" con código 0 no significa error.
        return exitCode is null or 0
            ? new(UninstallOutcome.StillPresent, exitCode)
            : new(UninstallOutcome.FailedExitCode, exitCode);
    }

    [GeneratedRegex(@"/I\s*(\{[0-9A-Fa-f\-]+\})", RegexOptions.IgnoreCase)]
    private static partial Regex MsiInstallSwitch();
}
