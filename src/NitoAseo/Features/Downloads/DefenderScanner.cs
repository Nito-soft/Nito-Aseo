using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NitoAseo.Features.Downloads;

public enum DefenderOutcome
{
    NotAvailable,
    Clean,
    ThreatFound,
    Failed,
}

public sealed record DefenderResult(DefenderOutcome Outcome, int? ExitCode = null);

/// <summary>
/// Análisis PUNTUAL de un único archivo con la línea de comandos de Windows Defender (MpCmdRun.exe).
/// Solo se ejecuta si la persona pulsa "Análisis rápido". -DisableRemediation: Defender informa,
/// pero la decisión (borrar o no) la toma la persona en Nito-Aseo.
/// </summary>
public sealed class DefenderScanner
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);
    private readonly Lazy<string?> _executable = new(FindMpCmdRun);

    public bool IsAvailable => _executable.Value is not null;

    public async Task<DefenderResult> ScanFileAsync(string path, CancellationToken cancellationToken)
    {
        var exe = _executable.Value;
        if (exe is null)
            return new DefenderResult(DefenderOutcome.NotAvailable);

        var startInfo = new ProcessStartInfo(exe, $"-Scan -ScanType 3 -File \"{path}\" -DisableRemediation")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
                return new DefenderResult(DefenderOutcome.Failed);

            // Vaciar las salidas para que el proceso no se bloquee si escribe mucho.
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).ConfigureAwait(false);

            return process.ExitCode switch
            {
                0 => new DefenderResult(DefenderOutcome.Clean, 0),
                2 => new DefenderResult(DefenderOutcome.ThreatFound, 2),
                var code => new DefenderResult(DefenderOutcome.Failed, code),
            };
        }
        catch (OperationCanceledException)
        {
            return new DefenderResult(DefenderOutcome.Failed);
        }
        catch (Win32Exception ex)
        {
            return new DefenderResult(DefenderOutcome.Failed, ex.NativeErrorCode);
        }
    }

    private static string? FindMpCmdRun()
    {
        try
        {
            // Versión actualizada de la plataforma (la que usa Windows 10/11 hoy).
            var platform = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Microsoft", "Windows Defender", "Platform");
            if (Directory.Exists(platform))
            {
                var newest = Directory.GetDirectories(platform)
                    .Select(dir => (Dir: dir, Version: ParseVersion(Path.GetFileName(dir))))
                    .Where(x => x.Version is not null && File.Exists(Path.Combine(x.Dir, "MpCmdRun.exe")))
                    .OrderByDescending(x => x.Version)
                    .FirstOrDefault();
                if (newest.Dir is not null)
                    return Path.Combine(newest.Dir, "MpCmdRun.exe");
            }

            var classic = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender", "MpCmdRun.exe");
            return File.Exists(classic) ? classic : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // "4.18.24090.11-0" → 4.18.24090.11
    private static Version? ParseVersion(string name)
    {
        int dash = name.IndexOf('-');
        return Version.TryParse(dash > 0 ? name[..dash] : name, out var v) ? v : null;
    }
}
