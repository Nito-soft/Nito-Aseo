using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NitoAseo.Features.Downloads;

/// <summary>Un archivo que la persona marcó como "Es normal para mí".</summary>
public sealed record TrustedFile(string Sha256, string FileName, long SizeBytes, DateTime AddedAt);

/// <summary>
/// Lista de confianza en %LOCALAPPDATA%\Nito-Aseo\trusted-downloads.json.
/// Clave = SHA-256: si el archivo cambia un solo byte, deja de ser "el mismo" y vuelve a avisar.
/// Se lee una vez (perezosamente) y se escribe solo al añadir o quitar.
/// </summary>
public sealed class TrustedFilesStore
{
    private readonly string _filePath;
    private readonly object _gate = new();
    private Dictionary<string, TrustedFile>? _entries;

    public TrustedFilesStore(string filePath)
    {
        _filePath = filePath;
    }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nito-Aseo", "trusted-downloads.json");

    public event EventHandler? Changed;

    public bool IsTrusted(string sha256)
    {
        lock (_gate)
            return Entries().ContainsKey(sha256);
    }

    public IReadOnlyList<TrustedFile> All()
    {
        lock (_gate)
            return Entries().Values.OrderByDescending(e => e.AddedAt).ToList();
    }

    public void Add(TrustedFile file)
    {
        lock (_gate)
        {
            Entries()[file.Sha256] = file;
            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(string sha256)
    {
        lock (_gate)
        {
            if (!Entries().Remove(sha256))
                return;
            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private Dictionary<string, TrustedFile> Entries()
    {
        if (_entries is not null)
            return _entries;

        _entries = new Dictionary<string, TrustedFile>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (File.Exists(_filePath))
            {
                using var stream = File.OpenRead(_filePath);
                var list = JsonSerializer.Deserialize(stream, TrustedJsonContext.Default.ListTrustedFile);
                if (list is not null)
                {
                    foreach (var entry in list)
                        _entries[entry.Sha256] = entry;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Archivo dañado: empezamos con la lista vacía (como mucho, volverá a avisar).
        }

        return _entries;
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var tempPath = _filePath + ".tmp";
            using (var stream = File.Create(tempPath))
            {
                JsonSerializer.Serialize(stream, Entries().Values.ToList(), TrustedJsonContext.Default.ListTrustedFile);
            }

            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(List<TrustedFile>))]
internal sealed partial class TrustedJsonContext : JsonSerializerContext
{
}
