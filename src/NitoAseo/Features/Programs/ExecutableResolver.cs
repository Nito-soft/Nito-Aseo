using System;
using System.IO;

namespace NitoAseo.Features.Programs;

/// <summary>Deduce el ejecutable principal de un programa a partir de su entrada del registro.</summary>
internal static class ExecutableResolver
{
    private static readonly string[] HelperPrefixes = { "unins", "uninst", "update", "crash", "setup" };

    public static string? Resolve(string? displayIcon, string? installLocation, string? uninstallExe)
    {
        // 1. El icono suele apuntar al .exe principal: "C:\App\app.exe,0"
        var icon = CleanPath(displayIcon);
        if (icon is not null && icon.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(icon))
            return icon;

        // 2. Primer .exe "normal" en la carpeta de instalación (solo el primer nivel: rápido).
        var dir = CleanPath(installLocation);
        if (dir is not null)
        {
            try
            {
                if (Directory.Exists(dir))
                {
                    foreach (var exe in Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly))
                    {
                        if (!IsHelper(Path.GetFileName(exe)))
                            return exe;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Carpeta protegida: seguimos con la siguiente pista.
            }
        }

        // 3. El propio desinstalador (suele estar firmado por el mismo fabricante).
        if (uninstallExe is not null && Path.IsPathRooted(uninstallExe) && !IsMsiExec(uninstallExe) && File.Exists(uninstallExe))
            return uninstallExe;

        return null;
    }

    public static string? CleanPath(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var s = Environment.ExpandEnvironmentVariables(raw.Trim());

        // Quita el índice de icono: "app.exe,0"
        int comma = s.LastIndexOf(',');
        if (comma > 0 && int.TryParse(s.AsSpan(comma + 1).Trim(), out _))
            s = s[..comma];

        s = s.Trim().Trim('"').TrimEnd('\\');
        return s.Length > 2 && Path.IsPathRooted(s) ? s : null;
    }

    public static bool IsMsiExec(string file)
        => Path.GetFileNameWithoutExtension(file).Equals("msiexec", StringComparison.OrdinalIgnoreCase);

    private static bool IsHelper(string fileName)
    {
        foreach (var prefix in HelperPrefixes)
        {
            if (fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
