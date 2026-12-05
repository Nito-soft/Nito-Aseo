using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using System.Threading;
using Microsoft.Win32;

namespace NitoAseo.Features.Programs;

/// <summary>
/// Lee las mismas entradas que "Aplicaciones instaladas" de Windows, en una sola pasada:
///   HKLM 64 bits, HKLM 32 bits (WOW6432Node) y HKCU.
/// Solo lectura, sin caché persistente y sin vigilancia: cada llamada es una foto del momento.
/// </summary>
public sealed class RegistryInstalledProgramsReader : IInstalledProgramsReader
{
    internal const string UninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private static readonly (RegistryHive Hive, RegistryView View)[] Sources =
    {
        (RegistryHive.LocalMachine, RegistryView.Registry64),
        (RegistryHive.LocalMachine, RegistryView.Registry32),
        (RegistryHive.CurrentUser, RegistryView.Registry64),
    };

    public IReadOnlyList<InstalledProgram> ReadAll(CancellationToken cancellationToken)
    {
        var result = new List<InstalledProgram>(256);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (hive, view) in Sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ReadSource(hive, view, result, seen, cancellationToken);
        }

        return result;
    }

    public bool StillExists(InstalledProgram program)
    {
        if (!program.HasRegistryEntry)
            return false;

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(program.Hive, program.View);
            using var key = baseKey.OpenSubKey(UninstallPath + "\\" + program.KeyName);
            return key is not null;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return true; // Si no podemos comprobarlo, asumimos que sigue (mensaje prudente).
        }
    }

    private static void ReadSource(RegistryHive hive, RegistryView view, List<InstalledProgram> result,
        HashSet<string> seen, CancellationToken cancellationToken)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var root = baseKey.OpenSubKey(UninstallPath);
            if (root is null)
                return;

            foreach (var keyName in root.GetSubKeyNames())
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using var key = root.OpenSubKey(keyName);
                    if (key is null)
                        continue;

                    var program = TryRead(key, keyName, hive, view);
                    // En Windows de 32 bits las vistas 32/64 son la misma: evitamos duplicados.
                    if (program is not null && seen.Add($"{hive}|{keyName}|{program.DisplayName}"))
                        result.Add(program);
                }
                catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
                {
                    // Una entrada protegida no debe romper toda la lectura.
                }
            }
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
        }
    }

    private static InstalledProgram? TryRead(RegistryKey key, string keyName, RegistryHive hive, RegistryView view)
    {
        if (key.GetValue("DisplayName") is not string name || string.IsNullOrWhiteSpace(name))
            return null;

        // Lo mismo que oculta el Panel de control: componentes internos y actualizaciones.
        if (key.GetValue("SystemComponent") is int systemComponent && systemComponent == 1)
            return null;
        if (key.GetValue("ParentKeyName") is string parent && parent.Length > 0)
            return null;
        if (key.GetValue("ReleaseType") is string releaseType
            && (releaseType.Contains("Update", StringComparison.OrdinalIgnoreCase)
                || releaseType.Contains("Hotfix", StringComparison.OrdinalIgnoreCase)))
            return null;

        var uninstall = key.GetValue("UninstallString") as string;
        var location = key.GetValue("InstallLocation") as string;
        string? uninstallExe = UninstallCommandParser.TryParse(uninstall, out var file, out _) ? file : null;

        var cleanLocation = ExecutableResolver.CleanPath(location);
        bool orphan =
            (cleanLocation is not null && !Directory.Exists(cleanLocation))
            || (uninstallExe is not null
                && Path.IsPathRooted(uninstallExe)
                && !ExecutableResolver.IsMsiExec(uninstallExe)
                && !File.Exists(uninstallExe));

        return new InstalledProgram
        {
            DisplayName = name.Trim(),
            Publisher = (key.GetValue("Publisher") as string)?.Trim(),
            Version = (key.GetValue("DisplayVersion") as string)?.Trim(),
            InstallDate = ParseDate(key.GetValue("InstallDate") as string),
            EstimatedSizeKb = key.GetValue("EstimatedSize") is int size && size > 0 ? size : null,
            InstallLocation = cleanLocation,
            UninstallString = uninstall,
            IsWindowsInstaller = key.GetValue("WindowsInstaller") is int msi && msi == 1,
            Scope = hive == RegistryHive.CurrentUser ? InstallScope.User : InstallScope.Machine,
            Hive = hive,
            View = view,
            KeyName = keyName,
            IsOrphan = orphan,
            MainExecutable = orphan ? null : ExecutableResolver.Resolve(key.GetValue("DisplayIcon") as string, location, uninstallExe),
        };
    }

    private static DateOnly? ParseDate(string? raw)
        => raw is not null && DateOnly.TryParseExact(raw.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
}
