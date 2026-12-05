using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace NitoAseo.Features.Downloads;

/// <summary>
/// FileSystemWatcher + "estabilizador":
///   1. Windows avisa (Created / Changed / Renamed). Coste en reposo: cero.
///   2. Se ignoran los temporales de los navegadores (.crdownload, .part, .tmp...).
///      Cuando la descarga acaba, el navegador RENOMBRA el temporal al nombre final → lo detectamos.
///   3. El archivo queda "pendiente" hasta que esté estable: 2 s sin eventos, mismo tamaño
///      en dos comprobaciones seguidas y se puede abrir sin bloqueo.
///   4. El temporizador de comprobación SOLO existe mientras hay archivos pendientes.
/// </summary>
public sealed class DownloadsWatcher : IDownloadsWatcher
{
    private static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromMinutes(30);
    private const int TickMilliseconds = 1000;

    private static readonly HashSet<string> TemporaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".crdownload", ".part", ".partial", ".tmp", ".download", ".opdownload", ".!ut", ".aria2",
    };

    private readonly object _gate = new();
    private readonly Dictionary<string, PendingFile> _pending = new(StringComparer.OrdinalIgnoreCase);
    private FileSystemWatcher? _watcher;
    private Timer? _timer;

    public event EventHandler<DownloadDetectedEventArgs>? DownloadDetected;

    public event EventHandler<string>? FileRemoved;

    public bool IsRunning => _watcher is not null;

    public string? WatchedFolder { get; private set; }

    public void Start(string folderPath)
    {
        Stop();

        var watcher = new FileSystemWatcher(folderPath)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite,
            InternalBufferSize = 16 * 1024,
        };
        watcher.Created += (_, e) => Touch(e.FullPath);
        watcher.Changed += (_, e) => Touch(e.FullPath);
        watcher.Renamed += (_, e) =>
        {
            FileRemoved?.Invoke(this, e.OldFullPath);
            Touch(e.FullPath);
        };
        watcher.Deleted += (_, e) => FileRemoved?.Invoke(this, e.FullPath);
        watcher.Error += OnWatcherError;
        watcher.EnableRaisingEvents = true;

        _watcher = watcher;
        WatchedFolder = folderPath;
    }

    public void Stop()
    {
        var watcher = _watcher;
        _watcher = null;
        if (watcher is not null)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }

        lock (_gate)
        {
            _pending.Clear();
            _timer?.Dispose();
            _timer = null;
        }
    }

    public void Dispose() => Stop();

    private void Touch(string path)
    {
        if (TemporaryExtensions.Contains(Path.GetExtension(path)))
            return;

        lock (_gate)
        {
            if (_pending.TryGetValue(path, out var existing))
                existing.LastEventUtc = DateTime.UtcNow;
            else
                _pending[path] = new PendingFile { FirstSeenUtc = DateTime.UtcNow, LastEventUtc = DateTime.UtcNow, LastSize = -1 };

            _timer ??= new Timer(_ => Tick(), null, TickMilliseconds, TickMilliseconds);
        }
    }

    private void Tick()
    {
        List<(string Path, long Size)>? ready = null;
        var now = DateTime.UtcNow;

        lock (_gate)
        {
            var toRemove = new List<string>();
            foreach (var (path, pending) in _pending)
            {
                if (now - pending.FirstSeenUtc > GiveUpAfter)
                {
                    toRemove.Add(path);
                    continue;
                }

                if (now - pending.LastEventUtc < QuietPeriod)
                    continue;

                long size;
                try
                {
                    var info = new FileInfo(path);
                    if (!info.Exists)
                    {
                        toRemove.Add(path); // borrado, renombrado o era una carpeta
                        continue;
                    }

                    size = info.Length;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }

                if (size != pending.LastSize)
                {
                    pending.LastSize = size; // aún creciendo: esperamos otra vuelta
                    continue;
                }

                if (!CanOpen(path))
                    continue; // bloqueado por el navegador o el antivirus

                toRemove.Add(path);
                (ready ??= new List<(string, long)>()).Add((path, size));
            }

            foreach (var path in toRemove)
                _pending.Remove(path);

            if (_pending.Count == 0)
            {
                _timer?.Dispose();
                _timer = null; // sin pendientes, sin temporizador
            }
        }

        if (ready is null)
            return;

        foreach (var (path, size) in ready)
            DownloadDetected?.Invoke(this, new DownloadDetectedEventArgs(path, size));
    }

    private static bool CanOpen(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void OnWatcherError(object sender, ErrorEventArgs e)
    {
        // Desbordamiento del búfer u otra incidencia: reiniciamos el watcher una vez.
        var folder = WatchedFolder;
        if (folder is null)
            return;

        try
        {
            Start(folder);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException)
        {
            Stop();
        }
    }

    private sealed class PendingFile
    {
        public DateTime FirstSeenUtc { get; init; }

        public DateTime LastEventUtc { get; set; }

        public long LastSize { get; set; }
    }
}
