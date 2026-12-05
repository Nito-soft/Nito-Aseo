using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NitoAseo.Features.Downloads;

public sealed class DownloadInspectedEventArgs : EventArgs
{
    public DownloadInspectedEventArgs(DownloadAssessment assessment, bool alreadyTrusted)
    {
        Assessment = assessment;
        AlreadyTrusted = alreadyTrusted;
    }

    public DownloadAssessment Assessment { get; }

    /// <summary>La persona ya lo marcó como "normal": se registra, pero no se avisa.</summary>
    public bool AlreadyTrusted { get; }
}

/// <summary>
/// Orquesta el vigilante preventivo: watcher → inspector → lista de confianza → evento.
/// Vive mientras la app está abierta (no solo cuando se ve la página Descargas) y se
/// detiene al cerrarla. No es un servicio de Windows ni arranca con el sistema.
/// </summary>
public sealed class DownloadsGuard : IDisposable
{
    private readonly IDownloadsWatcher _watcher;
    private readonly DownloadInspector _inspector;
    private readonly TrustedFilesStore _trusted;
    private CancellationTokenSource _cts = new();

    public DownloadsGuard(IDownloadsWatcher watcher, DownloadInspector inspector, TrustedFilesStore trusted)
    {
        _watcher = watcher;
        _inspector = inspector;
        _trusted = trusted;
        _watcher.DownloadDetected += OnDownloadDetected;
        _watcher.FileRemoved += OnFileRemoved;
    }

    /// <summary>Un archivo de Descargas desapareció (se lanza en un hilo del pool).</summary>
    public event EventHandler<string>? FileRemoved;

    private DateTime? _stoppedAtUtc;

    /// <summary>Se lanza en un hilo del pool.</summary>
    public event EventHandler<DownloadInspectedEventArgs>? Inspected;

    public event EventHandler? StateChanged;

    public bool IsRunning => _watcher.IsRunning;

    public string? Folder => _watcher.WatchedFolder;

    public TrustedFilesStore Trusted => _trusted;

    public bool TryStart()
    {
        var folder = KnownFolders.Downloads();
        try
        {
            if (!Directory.Exists(folder))
                return false;

            _cts = new CancellationTokenSource();
            _watcher.Start(folder);

            // Si el vigilante estuvo apagado, se revisa una vez lo que llegó mientras tanto.
            if (_stoppedAtUtc is { } since)
            {
                _stoppedAtUtc = null;
                var token = _cts.Token;
                _ = Task.Run(() => CatchUp(folder, since, token), token);
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Stop()
    {
        _stoppedAtUtc ??= DateTime.UtcNow;
        _cts.Cancel();
        _watcher.Stop();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _watcher.DownloadDetected -= OnDownloadDetected;
        _watcher.FileRemoved -= OnFileRemoved;
        _cts.Cancel();
        _watcher.Dispose();
    }

    private void OnFileRemoved(object? sender, string path) => FileRemoved?.Invoke(this, path);

    /// <summary>Revisión única (no queda nada en marcha) de los archivos nuevos desde que se apagó.</summary>
    private void CatchUp(string folder, DateTime sinceUtc, CancellationToken token)
    {
        try
        {
            int checkedFiles = 0;
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles())
            {
                if (token.IsCancellationRequested || checkedFiles >= 50)
                    return;
                if (file.LastWriteTimeUtc < sinceUtc && file.CreationTimeUtc < sinceUtc)
                    continue;

                checkedFiles++;
                OnDownloadDetected(this, new DownloadDetectedEventArgs(file.FullName, file.Length));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private async void OnDownloadDetected(object? sender, DownloadDetectedEventArgs e)
    {
        try
        {
            var assessment = await _inspector.InspectAsync(e.FullPath, e.SizeBytes, _cts.Token).ConfigureAwait(false);
            if (assessment is null || !assessment.ShouldAlert)
                return;

            Inspected?.Invoke(this, new DownloadInspectedEventArgs(assessment, _trusted.IsTrusted(assessment.Sha256)));
        }
        catch (Exception)
        {
            // Manejador async void: nunca debe tumbar la app. Si un archivo desaparece o se
            // bloquea mientras lo leemos, simplemente no se avisa de él.
        }
    }
}
