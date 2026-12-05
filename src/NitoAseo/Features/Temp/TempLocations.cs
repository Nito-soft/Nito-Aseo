using System;
using System.Collections.Generic;
using System.IO;

namespace NitoAseo.Features.Temp;

/// <summary>Carpetas temporales que se analizan. Rutas resueltas por Windows, nunca escritas a mano.</summary>
public static class TempLocations
{
    public static IReadOnlyList<(TempRootKind Kind, string Path)> All()
    {
        var list = new List<(TempRootKind, string)>();

        // %TEMP% del usuario. GetTempPath devuelve con barra final: la quitamos para comparar rutas.
        var user = Normalize(Path.GetTempPath());
        if (user is not null)
            list.Add((TempRootKind.User, user));

        var windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var windows = string.IsNullOrEmpty(windowsDir) ? null : Normalize(Path.Combine(windowsDir, "Temp"));

        // Si %TEMP% apuntara a Windows\Temp (p. ej. cuenta de sistema), no lo contamos dos veces.
        if (windows is not null && !string.Equals(windows, user, StringComparison.OrdinalIgnoreCase))
            list.Add((TempRootKind.Windows, windows));

        return list;
    }

    public static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>¿Está <paramref name="path"/> DENTRO de <paramref name="root"/>? (nunca la raíz misma)</summary>
    public static bool IsStrictlyInside(string path, string root)
    {
        var full = Normalize(path);
        return full is not null
               && full.Length > root.Length + 1
               && full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
