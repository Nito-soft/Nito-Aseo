using System;

namespace NitoAseo.Features.Downloads;

/// <summary>
/// Vigila UNA carpeta (sin subcarpetas) y avisa cuando un archivo nuevo ya terminó de escribirse.
/// Implementación: <see cref="DownloadsWatcher"/> con FileSystemWatcher (avisos de Windows, sin sondeo).
/// </summary>
public interface IDownloadsWatcher : IDisposable
{
    bool IsRunning { get; }

    string? WatchedFolder { get; }

    /// <summary>Se lanza en un hilo del pool, no en el de la interfaz.</summary>
    event EventHandler<DownloadDetectedEventArgs>? DownloadDetected;

    /// <summary>Un archivo se borró o se movió fuera (ruta completa). Hilo del pool.</summary>
    event EventHandler<string>? FileRemoved;

    void Start(string folderPath);

    void Stop();
}

public sealed class DownloadDetectedEventArgs : EventArgs
{
    public DownloadDetectedEventArgs(string fullPath, long sizeBytes)
    {
        FullPath = fullPath;
        SizeBytes = sizeBytes;
    }

    public string FullPath { get; }

    public long SizeBytes { get; }
}
