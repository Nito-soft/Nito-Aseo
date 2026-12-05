using System;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Theming;

namespace NitoAseo.Core.Settings;

/// <summary>Estado persistente de la app. Se guarda como un JSON pequeño.</summary>
public sealed class AppSettings
{
    /// <summary>Para migrar el formato en versiones futuras sin romper archivos viejos.</summary>
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>2 = tipografía nueva (Normal ya lee a 15 px; «Grande» +20 %).</summary>
    public const int CurrentSchemaVersion = 2;

    public AppThemeMode Theme { get; set; } = AppThemeMode.Auto;

    /// <summary>Normal ya es cómodo (15 px). Grande = texto un 20 % más grande.</summary>
    public InterfaceSize InterfaceSize { get; set; } = InterfaceSize.Normal;

    public ExplanationMode ExplanationMode { get; set; } = ExplanationMode.Calm;

    /// <summary>Vigilante de Descargas activo mientras la app está abierta.</summary>
    public bool WatchDownloads { get; set; } = true;

    public bool TutorialCompleted { get; set; }

    /// <summary>Al abrir la app, preguntar a GitHub si hay versión nueva (máx. una vez al día).</summary>
    public bool CheckUpdatesOnStartup { get; set; } = true;

    /// <summary>Última comprobación que llegó a GitHub (UTC).</summary>
    public DateTime? LastUpdateCheckUtc { get; set; }
}
