using System;
using System.Linq;

namespace NitoAseo.Features.Temp.Texts;

public sealed class CalmTempTexts : ITempTexts
{
    public static readonly CalmTempTexts Instance = new();

    private CalmTempTexts()
    {
    }

    public string GuideTitle => "¿Qué son los archivos temporales?";

    public string GuideBody =>
        "Son como los papeles de borrador que usan los programas mientras trabajan: instaladores a medio descomprimir, " +
        "copias de seguridad de un momento, restos de actualizaciones… Muchas apps se olvidan de tirarlos, " +
        "y con el tiempo pueden ocupar varios GB. Borrarlos NO daña tus fotos, documentos ni programas. " +
        "Si algo todavía se está usando, Nito-Aseo lo deja tranquilo y sigue con lo demás.";

    public string RootTitle(TempRootKind kind) => kind switch
    {
        TempRootKind.User => "Temporales de tu usuario",
        _ => "Temporales de Windows",
    };

    public string RootDetail(TempRootInfo root)
    {
        if (!root.Exists)
            return "No existe en este PC.";
        if (!root.Accessible)
            return "Windows la protege. Para revisarla, abre Nito-Aseo como administrador (clic derecho → «Ejecutar como administrador»).";
        return root.TotalBytes == 0 ? "Está vacía. ¡Bien!" : $"Ocupa {SizeText.Format(root.TotalBytes)}.";
    }

    public string EntryDetail(TempEntry entry, DateTime nowUtc)
    {
        var what = entry.IsDirectory
            ? $"Carpeta con {SizeText.Count(entry.FileCount)} archivo{(entry.FileCount == 1 ? "" : "s")}"
            : "Archivo";
        return $"{what} · {Age(nowUtc - entry.LastWriteUtc)} · {RootTitle(entry.Root).ToLowerInvariant()}";
    }

    public string NotScanned => "Pulsa «Analizar temporales» para ver cuánto ocupan.";

    public string Scanning(TempRootKind kind) => kind == TempRootKind.User
        ? "Mirando tus temporales…"
        : "Mirando los temporales de Windows…";

    public string ScanCancelled => "Análisis detenido. Puedes volver a empezar cuando quieras.";

    public string ScanSummary(TempScanResult result, int shown) =>
        result.TotalBytes == 0
            ? "No hay temporales que limpiar ahora mismo."
            : $"En total, los temporales ocupan {SizeText.Format(result.TotalBytes)}. Abajo tienes lo más pesado primero.";

    public string Cleaning(int deleted) => $"Limpiando… ({SizeText.Count(deleted)} archivos borrados)";

    public string ConfirmTitle => "Limpiar temporales";

    public string ConfirmQuick(long bytes) =>
        $"Se borrarán los temporales que tengan más de un día (hasta {SizeText.Format(bytes)}).\n\n" +
        "Tus documentos, fotos y programas no se tocan. Lo que esté en uso se salta solo.\n\n¿Seguimos?";

    public string ConfirmSelected(int count, long bytes) =>
        $"Se borrarán {count} elemento{(count == 1 ? "" : "s")} ({SizeText.Format(bytes)}).\n\n" +
        "Son temporales: no se pueden recuperar, pero tampoco hacen falta. Lo que esté en uso se salta solo.\n\n¿Seguimos?";

    public string CleanResult(TempCleanResult r)
    {
        var text = r.FreedBytes > 0
            ? $"¡Listo! Has liberado {SizeText.Format(r.FreedBytes)}."
            : "No se pudo liberar espacio esta vez.";
        if (r.SkippedFiles > 0)
            text += $" {SizeText.Count(r.SkippedFiles)} archivo{(r.SkippedFiles == 1 ? " estaba" : "s estaban")} en uso y se " +
                    $"dej{(r.SkippedFiles == 1 ? "ó" : "aron")} como estaba{(r.SkippedFiles == 1 ? "" : "n")}; no pasa nada, se pueden limpiar otro día.";
        if (r.KeptRecentFiles > 0)
            text += " Los temporales más recientes se guardaron por si algún programa los sigue usando.";
        if (r.Cancelled)
            text += " (Limpieza detenida antes de terminar.)";
        return text;
    }

    public string ScanFailed(string message) => "No se pudieron revisar los temporales. Inténtalo otra vez en un momento.";

    private static string Age(TimeSpan age) => age.TotalMinutes < 60
        ? "de hace un rato"
        : age.TotalHours < 24
            ? "de hoy"
            : age.TotalDays < 2
                ? "de ayer"
                : $"de hace {(int)age.TotalDays} días";
}
