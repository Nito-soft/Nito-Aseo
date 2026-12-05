using System;
using System.Linq;

namespace NitoAseo.Features.Temp.Texts;

public sealed class TechnicalTempTexts : ITempTexts
{
    public static readonly TechnicalTempTexts Instance = new();

    private TechnicalTempTexts()
    {
    }

    public string GuideTitle => "Temporales: rutas, criterios y salvaguardas";

    public string GuideBody =>
        "Rutas: Path.GetTempPath() (%TEMP%) y %WINDIR%\\Temp. Medición en un hilo del pool, cancelable, " +
        "sin seguir reparse points (IgnoreInaccessible, AttributesToSkip=ReparsePoint). " +
        "Borrado: File.Delete por archivo (quita ReadOnly), luego Directory.Delete(recursive:false) de abajo arriba. " +
        "IOException/UnauthorizedAccessException → archivo omitido (en uso o sin ACL). " +
        "Limpieza rápida: todas las entradas, conserva archivos con LastWriteTime < 24 h. " +
        "Nunca borra la raíz ni rutas fuera de ella. Liberado = suma de Length de los archivos realmente eliminados.";

    public string RootTitle(TempRootKind kind) => kind switch
    {
        TempRootKind.User => "%TEMP%",
        _ => "%WINDIR%\\Temp",
    };

    public string RootDetail(TempRootInfo root)
    {
        if (!root.Exists)
            return $"{root.Path} — no existe";
        if (!root.Accessible)
            return $"{root.Path} — acceso denegado (proceso asInvoker; requiere elevación)";
        return $"{root.Path} — {SizeText.Format(root.TotalBytes)} · {SizeText.Count(root.FileCount)} archivos";
    }

    public string EntryDetail(TempEntry entry, DateTime nowUtc) =>
        $"{entry.FullPath} · {(entry.IsDirectory ? $"dir, {SizeText.Count(entry.FileCount)} arch." : "archivo")} · " +
        $"mod. {entry.LastWriteUtc.ToLocalTime():yyyy-MM-dd HH:mm}";

    public string NotScanned => "Sin datos. «Analizar temporales» → enumeración bajo demanda.";

    public string Scanning(TempRootKind kind) => $"Enumerando {RootTitle(kind)}…";

    public string ScanCancelled => "Enumeración cancelada (CancellationToken).";

    public string ScanSummary(TempScanResult result, int shown)
    {
        var roots = string.Join(" | ", result.Roots.Select(r =>
            r.Accessible ? $"{RootTitle(r.Kind)}: {SizeText.Format(r.TotalBytes)}" : $"{RootTitle(r.Kind)}: denegado"));
        return $"Total {SizeText.Format(result.TotalBytes)} en {SizeText.Count(result.Entries.Count)} entradas de primer nivel " +
               $"(mostrando {shown}, orden por tamaño desc.). {roots}";
    }

    public string Cleaning(int deleted) => $"Eliminando… {SizeText.Count(deleted)} archivos";

    public string ConfirmTitle => "Eliminar temporales";

    public string ConfirmQuick(long bytes) =>
        $"Limpieza rápida: todas las entradas de %TEMP% y %WINDIR%\\Temp accesibles (máx. {SizeText.Format(bytes)}).\n" +
        "Se conservan archivos con LastWriteTime < 24 h y los bloqueados. Borrado permanente (sin Papelera).\n\n¿Continuar?";

    public string ConfirmSelected(int count, long bytes) =>
        $"Eliminar {count} entrada(s), {SizeText.Format(bytes)} medidos. Borrado permanente; los archivos bloqueados se omiten.\n\n¿Continuar?";

    public string CleanResult(TempCleanResult r)
    {
        var text = $"Liberado: {SizeText.Format(r.FreedBytes)} ({r.FreedBytes:N0} B) · eliminados: {SizeText.Count(r.DeletedFiles)} · " +
                   $"omitidos (en uso/ACL): {SizeText.Count(r.SkippedFiles)} ({SizeText.Format(r.SkippedBytes)}) · " +
                   $"conservados (< 24 h / protegidos): {SizeText.Count(r.KeptRecentFiles)}" +
                   (r.Cancelled ? " · CANCELADO" : string.Empty);
        if (r.SkippedSamples.Count > 0)
        {
            var sample = r.SkippedSamples.Take(8).Select(p => "  " + p);
            text += "\nOmitidos (muestra):\n" + string.Join("\n", sample);
            if (r.SkippedFiles > 8)
                text += $"\n  … y {SizeText.Count(r.SkippedFiles - 8)} más";
        }

        return text;
    }

    public string ScanFailed(string message) => "Error en la enumeración: " + message;
}
