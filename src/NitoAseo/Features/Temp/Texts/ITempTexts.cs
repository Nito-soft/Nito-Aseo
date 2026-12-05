using System;

namespace NitoAseo.Features.Temp.Texts;

/// <summary>Textos del módulo Temporales, uno por modo (Tranquilo / Técnico).</summary>
public interface ITempTexts
{
    string GuideTitle { get; }

    string GuideBody { get; }

    string RootTitle(TempRootKind kind);

    /// <summary>Línea bajo el nombre de la carpeta en las tarjetas de resumen.</summary>
    string RootDetail(TempRootInfo root);

    string EntryDetail(TempEntry entry, DateTime nowUtc);

    string NotScanned { get; }

    string Scanning(TempRootKind kind);

    string ScanCancelled { get; }

    string ScanSummary(TempScanResult result, int shown);

    string Cleaning(int deleted);

    string ConfirmTitle { get; }

    string ConfirmQuick(long bytes);

    string ConfirmSelected(int count, long bytes);

    string CleanResult(TempCleanResult result);

    string ScanFailed(string message);
}
