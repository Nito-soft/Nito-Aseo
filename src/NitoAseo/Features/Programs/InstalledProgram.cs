using System;
using Microsoft.Win32;

namespace NitoAseo.Features.Programs;

public enum InstallScope
{
    /// <summary>Para todos los usuarios (HKLM).</summary>
    Machine,

    /// <summary>Solo para el usuario actual (HKCU).</summary>
    User,
}

/// <summary>Una entrada de "Programas instalados", tal como la registra Windows.</summary>
public sealed record InstalledProgram
{
    public required string DisplayName { get; init; }

    public string? Publisher { get; init; }

    public string? Version { get; init; }

    public DateOnly? InstallDate { get; init; }

    public long? EstimatedSizeKb { get; init; }

    public string? InstallLocation { get; init; }

    public string? UninstallString { get; init; }

    public bool IsWindowsInstaller { get; init; }

    public InstallScope Scope { get; init; }

    // Dónde está en el registro (para comprobar después si se desinstaló).
    public RegistryHive Hive { get; init; }

    public RegistryView View { get; init; }

    public string KeyName { get; init; } = string.Empty;

    /// <summary>Ejecutable principal deducido (para verificar su firma). Puede ser null.</summary>
    public string? MainExecutable { get; init; }

    /// <summary>La entrada existe pero sus archivos ya no.</summary>
    public bool IsOrphan { get; init; }

    /// <summary>Es la propia Nito-Aseo.</summary>
    public bool IsSelf { get; init; }

    public bool HasRegistryEntry => KeyName.Length > 0;
}
