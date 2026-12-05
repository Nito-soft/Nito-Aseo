using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace NitoAseo.Features.Temp;

/// <summary>
/// Borra temporales de forma segura:
///   • Solo dentro de las carpetas temporales analizadas (nunca la raíz, nunca fuera).
///   • No sigue enlaces/uniones.
///   • Archivo en uso o sin permiso → se omite y se sigue con el siguiente (nunca se bloquea).
///   • FreedBytes suma solo lo que de verdad se borró.
/// Borrado definitivo (no Papelera): son temporales y mandarlos a la Papelera no liberaría espacio.
/// </summary>
public sealed class TempCleaner
{
    private const int MaxSamples = 40;

    // Script de auto-desinstalación de Nito-Aseo: si existe, está trabajando. No se toca.
    private const string ProtectedPrefix = "NitoAseo-desinstalar-";

    private static readonly EnumerationOptions Deep = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        ReturnSpecialDirectories = false,
    };

    /// <param name="keepNewerThanUtc">Si se indica, los archivos modificados después de esa fecha se conservan.</param>
    public TempCleanResult Clean(IReadOnlyList<TempEntry> targets, IReadOnlyList<string> allowedRoots,
        DateTime? keepNewerThanUtc, IProgress<int>? progress, CancellationToken ct)
    {
        var state = new State(keepNewerThanUtc);
        try
        {
            foreach (var entry in targets)
            {
                ct.ThrowIfCancellationRequested();
                if (!allowedRoots.Any(r => TempLocations.IsStrictlyInside(entry.FullPath, r)))
                    continue;

                if (entry.IsDirectory)
                    CleanDirectory(entry.FullPath, state, progress, ct);
                else
                    TryDeleteFile(new FileInfo(entry.FullPath), state, progress);
            }
        }
        catch (OperationCanceledException)
        {
            state.Cancelled = true;
        }

        return new TempCleanResult(state.Freed, state.Deleted, state.Skipped, state.SkippedBytes,
            state.KeptRecent, state.Samples, state.Cancelled);
    }

    private static void CleanDirectory(string path, State state, IProgress<int>? progress, CancellationToken ct)
    {
        var dir = new DirectoryInfo(path);
        try
        {
            if (!dir.Exists || (dir.Attributes & FileAttributes.ReparsePoint) != 0)
                return;

            foreach (var file in dir.EnumerateFiles("*", Deep))
            {
                ct.ThrowIfCancellationRequested();
                TryDeleteFile(file, state, progress);
            }

            // Carpetas vacías, de la más profunda a la menos: Delete(false) falla si queda algo dentro.
            var subdirs = dir.EnumerateDirectories("*", Deep)
                .Select(d => d.FullName)
                .OrderByDescending(p => p.Length)
                .ToList();
            subdirs.Add(dir.FullName);
            foreach (var sub in subdirs)
            {
                try
                {
                    Directory.Delete(sub, recursive: false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // No vacía (algo en uso o reciente) o sin permiso: se queda.
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            state.AddSkipped(path, 0);
        }
    }

    private static void TryDeleteFile(FileInfo file, State state, IProgress<int>? progress)
    {
        long size = 0;
        try
        {
            file.Refresh();
            if (!file.Exists)
                return;

            size = file.Length;
            if (file.Name.StartsWith(ProtectedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                state.KeptRecent++;
                return;
            }

            if (state.KeepNewerThanUtc is { } limit && file.LastWriteTimeUtc > limit)
            {
                state.KeptRecent++;
                return;
            }

            if ((file.Attributes & FileAttributes.ReadOnly) != 0)
                file.Attributes &= ~FileAttributes.ReadOnly;

            file.Delete();
            state.Freed += size;
            state.Deleted++;
            if ((state.Deleted & 0xFF) == 0)
                progress?.Report(state.Deleted);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Lo más habitual: el archivo lo tiene abierto otra app o Windows.
            state.AddSkipped(file.FullName, size);
        }
    }

    private sealed class State
    {
        public State(DateTime? keepNewerThanUtc) => KeepNewerThanUtc = keepNewerThanUtc;

        public DateTime? KeepNewerThanUtc { get; }

        public long Freed;
        public int Deleted;
        public int Skipped;
        public long SkippedBytes;
        public int KeptRecent;
        public bool Cancelled;
        public readonly List<string> Samples = new();

        public void AddSkipped(string path, long bytes)
        {
            Skipped++;
            SkippedBytes += bytes;
            if (Samples.Count < MaxSamples)
                Samples.Add(path);
        }
    }
}
