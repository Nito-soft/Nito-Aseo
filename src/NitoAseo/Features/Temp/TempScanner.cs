using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace NitoAseo.Features.Temp;

/// <summary>
/// Mide las carpetas temporales. Solo lectura, en un hilo del pool, cancelable.
/// No sigue enlaces/uniones (reparse points) para no salir de la carpeta temporal
/// ni contar dos veces el mismo espacio. Las subcarpetas sin permiso se saltan en silencio.
/// </summary>
public sealed class TempScanner
{
    private static readonly EnumerationOptions TopLevel = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        AttributesToSkip = 0,
        ReturnSpecialDirectories = false,
    };

    private static readonly EnumerationOptions Deep = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        ReturnSpecialDirectories = false,
    };

    public TempScanResult Scan(IReadOnlyList<(TempRootKind Kind, string Path)> roots, IProgress<TempRootKind>? progress,
        CancellationToken ct)
    {
        var rootInfos = new List<TempRootInfo>();
        var entries = new List<TempEntry>();

        foreach (var (kind, path) in roots)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report(kind);

            if (!Directory.Exists(path))
            {
                rootInfos.Add(new TempRootInfo(kind, path, false, false, 0, 0));
                continue;
            }

            var rootEntries = new List<TempEntry>();
            try
            {
                // Sin IgnoreInaccessible aquí arriba no sabríamos si la raíz está denegada:
                // forzamos una primera lectura que lanza si no hay permiso.
                using (var probe = Directory.EnumerateFileSystemEntries(path).GetEnumerator())
                    probe.MoveNext();

                foreach (var info in new DirectoryInfo(path).EnumerateFileSystemInfos("*", TopLevel))
                {
                    ct.ThrowIfCancellationRequested();
                    var entry = Measure(kind, info, ct);
                    if (entry is not null)
                        rootEntries.Add(entry);
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            {
                rootInfos.Add(new TempRootInfo(kind, path, true, false, 0, 0));
                continue;
            }

            rootInfos.Add(new TempRootInfo(kind, path, true, true,
                rootEntries.Sum(e => e.SizeBytes), rootEntries.Sum(e => e.FileCount)));
            entries.AddRange(rootEntries);
        }

        entries.Sort((a, b) => b.SizeBytes.CompareTo(a.SizeBytes));
        return new TempScanResult(rootInfos, entries);
    }

    private static TempEntry? Measure(TempRootKind kind, FileSystemInfo info, CancellationToken ct)
    {
        try
        {
            if (info is FileInfo file)
                return new TempEntry(kind, file.FullName, file.Name, false, file.Length, 1, file.LastWriteTimeUtc);

            var dir = (DirectoryInfo)info;
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                return null; // Enlace a otro sitio: ni se mide ni se ofrece para borrar.

            long size = 0;
            int count = 0;
            var newest = dir.LastWriteTimeUtc;
            foreach (var f in dir.EnumerateFiles("*", Deep))
            {
                if ((count & 0x3FF) == 0)
                    ct.ThrowIfCancellationRequested();

                size += f.Length;
                count++;
                if (f.LastWriteTimeUtc > newest)
                    newest = f.LastWriteTimeUtc;
            }

            return new TempEntry(kind, dir.FullName, dir.Name, true, size, count, newest);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return null; // Desapareció mientras la medíamos o no hay permiso: se ignora.
        }
    }
}
