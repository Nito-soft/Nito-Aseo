using System;
using System.Collections.Generic;

namespace NitoAseo.Features.Temp;

public enum TempRootKind
{
    /// <summary>%TEMP% del usuario (AppData\Local\Temp).</summary>
    User,

    /// <summary>C:\Windows\Temp (normalmente necesita permisos de administrador).</summary>
    Windows,
}

/// <summary>Resultado del análisis de una carpeta temporal.</summary>
public sealed record TempRootInfo(
    TempRootKind Kind,
    string Path,
    bool Exists,
    bool Accessible,
    long TotalBytes,
    int FileCount);

/// <summary>Un elemento de primer nivel dentro de una carpeta temporal (archivo o carpeta completa).</summary>
public sealed record TempEntry(
    TempRootKind Root,
    string FullPath,
    string Name,
    bool IsDirectory,
    long SizeBytes,
    int FileCount,
    DateTime LastWriteUtc);

public sealed record TempScanResult(IReadOnlyList<TempRootInfo> Roots, IReadOnlyList<TempEntry> Entries)
{
    public long TotalBytes
    {
        get
        {
            long total = 0;
            foreach (var root in Roots)
                total += root.TotalBytes;
            return total;
        }
    }
}

/// <summary>Lo que pasó al limpiar. FreedBytes = suma real de lo que sí se pudo borrar.</summary>
public sealed record TempCleanResult(
    long FreedBytes,
    int DeletedFiles,
    int SkippedFiles,
    long SkippedBytes,
    int KeptRecentFiles,
    IReadOnlyList<string> SkippedSamples,
    bool Cancelled);
