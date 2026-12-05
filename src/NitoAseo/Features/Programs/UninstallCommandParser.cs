using System;

namespace NitoAseo.Features.Programs;

/// <summary>Separa "C:\ruta\unins000.exe" /SILENT en ejecutable + argumentos.</summary>
internal static class UninstallCommandParser
{
    public static bool TryParse(string? command, out string file, out string arguments)
    {
        file = string.Empty;
        arguments = string.Empty;

        if (string.IsNullOrWhiteSpace(command))
            return false;

        var cmd = Environment.ExpandEnvironmentVariables(command.Trim());

        if (cmd.StartsWith('"'))
        {
            int end = cmd.IndexOf('"', 1);
            if (end < 0)
                return false;

            file = cmd[1..end];
            arguments = cmd[(end + 1)..].Trim();
            return file.Length > 0;
        }

        int exe = cmd.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe >= 0)
        {
            file = cmd[..(exe + 4)];
            arguments = cmd[(exe + 4)..].Trim();
            return true;
        }

        int space = cmd.IndexOf(' ');
        file = space < 0 ? cmd : cmd[..space];
        arguments = space < 0 ? string.Empty : cmd[(space + 1)..].Trim();
        return true;
    }
}
