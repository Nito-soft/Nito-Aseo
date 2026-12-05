using System;
using System.Collections.Generic;
using NitoAseo.Features.Programs.Signatures;

namespace NitoAseo.Features.Programs.Classification;

/// <summary>
/// Clasificador por reglas, transparente: cada decisión trae sus motivos como códigos
/// (ReasonCode) que se convierten en texto Tranquilo o Técnico al mostrarlos. Función pura.
///
/// Orden de evaluación:
///   1. Nito-Aseo                → Usuario (marcada como "esta app")
///   2. Puntuación de riesgo ≥ 3 → Sospechoso
///   3. Runtime / controlador    → Esencial
///   4. Huérfano o preinstalado  → Innecesario
///   5. Resto                    → Usuario
/// </summary>
public sealed class ProgramClassifier
{
    private const int SuspiciousThreshold = 3;

    public ClassificationResult Classify(InstalledProgram program, SignatureStatus signature)
    {
        if (program.IsSelf)
        {
            return new ClassificationResult(ProgramCategory.User, new[] { ReasonCode.SelfApp }, "Herramienta de limpieza ligera");
        }

        string name = program.DisplayName;
        string publisher = program.Publisher ?? string.Empty;
        var reasons = new List<ReasonCode>(4);

        // ── 1. Señales de riesgo ──
        int risk = 0;
        if (signature == SignatureStatus.Invalid)
        {
            risk += 3;
            reasons.Add(ReasonCode.InvalidSignature);
        }
        else if (signature == SignatureStatus.Unsigned)
        {
            risk += 1;
            reasons.Add(ReasonCode.Unsigned);
        }

        if (IsOddPath(program.MainExecutable) || IsOddPath(program.InstallLocation))
        {
            risk += 3;
            reasons.Add(ReasonCode.OddPath);
        }

        if (publisher.Length == 0)
        {
            risk += 1;
            reasons.Add(ReasonCode.NoPublisher);
        }

        if (KnownPatterns.ContainsAny(name, KnownPatterns.UnwantedKeywords)
            || KnownPatterns.ContainsAny(publisher, KnownPatterns.UnwantedKeywords))
        {
            risk += 3;
            reasons.Add(ReasonCode.UnwantedPattern);
        }

        if (risk >= SuspiciousThreshold)
            return Result(ProgramCategory.Suspicious, program, reasons);

        // ── 2. Esenciales ──
        if (IsEssential(name, publisher))
        {
            reasons.Insert(0, ReasonCode.EssentialComponent);
            return Result(ProgramCategory.Essential, program, reasons);
        }

        // ── 3. Innecesarios ──
        if (program.IsOrphan)
        {
            reasons.Insert(0, ReasonCode.Orphan);
            return Result(ProgramCategory.Junk, program, reasons);
        }

        if (KnownPatterns.ContainsAny(name, KnownPatterns.BloatKeywords))
        {
            reasons.Insert(0, ReasonCode.Bloat);
            return Result(ProgramCategory.Junk, program, reasons);
        }

        // ── 4. Instalados por el usuario ──
        if (program.InstallDate is { } date && date < DateOnly.FromDateTime(DateTime.Today).AddYears(-2))
            reasons.Insert(0, ReasonCode.OldInstall);

        return Result(ProgramCategory.User, program, reasons);
    }

    private static bool IsEssential(string name, string publisher)
    {
        if (KnownPatterns.ContainsAny(name, KnownPatterns.RuntimeKeywords))
            return true;

        bool hardwareVendor = KnownPatterns.ContainsAny(publisher, KnownPatterns.HardwareVendors);
        return hardwareVendor && KnownPatterns.ContainsAny(name, KnownPatterns.HardwareComponentKeywords);
    }

    private static bool IsOddPath(string? path)
        => !string.IsNullOrEmpty(path) && KnownPatterns.ContainsAny(path + "\\", KnownPatterns.OddPathMarkers);

    private static ClassificationResult Result(ProgramCategory category, InstalledProgram program, List<ReasonCode> reasons)
        => new(category, reasons, ProgramDescriber.Describe(program, category));
}
