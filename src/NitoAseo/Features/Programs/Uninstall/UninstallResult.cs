namespace NitoAseo.Features.Programs.Uninstall;

public enum UninstallOutcome
{
    /// <summary>Confirmado: la clave del registro ya no existe.</summary>
    Removed,

    /// <summary>msiexec 1605: ya no estaba instalado.</summary>
    AlreadyGone,

    /// <summary>Desinstalado; Windows termina al reiniciar (3010 / 1641).</summary>
    RebootRequired,

    /// <summary>El desinstalador terminó pero la entrada sigue (p. ej. Inno Setup se relanza desde TEMP).</summary>
    StillPresent,

    /// <summary>Lanzado sin esperar (la propia Nito-Aseo con instalador).</summary>
    Launched,

    /// <summary>Cancelado en el propio desinstalador (msiexec 1602).</summary>
    Cancelled,

    /// <summary>Cancelado en el aviso de administrador (Win32 1223).</summary>
    UacCancelled,

    /// <summary>El desinstalador ya no existe en el disco.</summary>
    Orphan,

    /// <summary>Huérfana: se guardó copia .reg y se quitó la entrada del registro.</summary>
    OrphanCleaned,

    /// <summary>Huérfana: no se pudo quitar la entrada (o falló la copia de seguridad).</summary>
    OrphanCleanFailed,

    /// <summary>La entrada no trae comando de desinstalación.</summary>
    NoUninstaller,

    /// <summary>msiexec 1618: otra instalación en curso.</summary>
    AnotherInstallRunning,

    /// <summary>No se pudo iniciar el proceso.</summary>
    LaunchFailed,

    /// <summary>Terminó con un código de error y la entrada sigue.</summary>
    FailedExitCode,
}

/// <summary>
/// Resultado SIN texto: el mensaje lo genera el catálogo del modo activo (Tranquilo / Técnico).
/// </summary>
/// <param name="ExitCode">Código de salida del desinstalador, si se conoce.</param>
/// <param name="Detail">Ruta del desinstalador o mensaje de error del sistema (para el modo Técnico).</param>
public sealed record UninstallResult(UninstallOutcome Outcome, int? ExitCode = null, string? Detail = null)
{
    public bool IsSuccess => Outcome is UninstallOutcome.Removed or UninstallOutcome.AlreadyGone or UninstallOutcome.RebootRequired
        or UninstallOutcome.OrphanCleaned;

    /// <summary>¿Se debe quitar la fila de la lista?</summary>
    public bool IsGone => Outcome is UninstallOutcome.Removed or UninstallOutcome.AlreadyGone or UninstallOutcome.OrphanCleaned;
}
