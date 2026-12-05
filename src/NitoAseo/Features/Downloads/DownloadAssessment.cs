using System;
using System.IO;
using NitoAseo.Features.Programs.Signatures;

namespace NitoAseo.Features.Downloads;

[Flags]
public enum DownloadSignals
{
    None = 0,

    /// <summary>.exe, .msi, .scr... Programa que se ejecuta al abrirlo.</summary>
    Executable = 1 << 0,

    /// <summary>.bat, .cmd, .vbs, .ps1... Instrucciones que se ejecutan al abrirlo.</summary>
    Script = 1 << 1,

    /// <summary>"factura.pdf.exe": se disfraza de documento.</summary>
    DoubleExtension = 1 << 2,

    /// <summary>Carácter U+202E que da la vuelta al final del nombre.</summary>
    RightToLeftOverride = 1 << 3,

    Unsigned = 1 << 4,

    InvalidSignature = 1 << 5,

    ValidSignature = 1 << 6,

    /// <summary>Tiene "Mark of the Web" (Zone.Identifier): vino de internet.</summary>
    FromInternet = 1 << 7,

    /// <summary>Se llama .exe/.scr/.com… pero por dentro no empieza como un programa de Windows ("MZ").</summary>
    FakeExecutable = 1 << 8,
}

/// <summary>Resultado de inspeccionar un archivo nuevo. Solo datos: el texto lo pone el modo activo.</summary>
public sealed record DownloadAssessment(
    string FullPath,
    long SizeBytes,
    string Sha256,
    DownloadSignals Signals,
    SignatureStatus Signature,
    int? ZoneId,
    string? HostUrl,
    DateTime DetectedAt)
{
    private const DownloadSignals AlertTriggers =
        DownloadSignals.Executable | DownloadSignals.Script | DownloadSignals.DoubleExtension | DownloadSignals.RightToLeftOverride
        | DownloadSignals.FakeExecutable;

    public string FileName => Path.GetFileName(FullPath);

    public string Extension => Path.GetExtension(FullPath).ToLowerInvariant();

    /// <summary>Solo se avisa de programas, scripts o nombres engañosos. Fotos, PDFs... no.</summary>
    public bool ShouldAlert => (Signals & AlertTriggers) != 0;

    /// <summary>Señales fuertes de engaño o manipulación.</summary>
    public bool IsHighRisk => Signals.HasFlag(DownloadSignals.DoubleExtension)
        || Signals.HasFlag(DownloadSignals.RightToLeftOverride)
        || Signals.HasFlag(DownloadSignals.InvalidSignature);

    public bool Has(DownloadSignals signal) => Signals.HasFlag(signal);
}
