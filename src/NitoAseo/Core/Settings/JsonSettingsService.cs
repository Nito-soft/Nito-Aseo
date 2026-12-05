using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NitoAseo.Core.Settings;

/// <summary>
/// Guarda los ajustes en %LOCALAPPDATA%\Nito-Aseo\settings.json.
/// Lectura una vez al arrancar, escritura solo cuando algo cambia. Sin registro de Windows,
/// sin temporizadores y sin reflexión (usa el generador de código de System.Text.Json).
/// </summary>
public sealed class JsonSettingsService : ISettingsService
{
    private readonly string _filePath;

    public JsonSettingsService(string filePath)
    {
        _filePath = filePath;
    }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Nito-Aseo",
        "settings.json");

    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return;

            using var stream = File.OpenRead(_filePath);
            Current = JsonSerializer.Deserialize(stream, SettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Archivo dañado o inaccesible: seguimos con valores por defecto en vez de fallar.
            Current = new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

            // Escritura atómica: primero a un temporal y luego se reemplaza.
            var tempPath = _filePath + ".tmp";
            using (var stream = File.Create(tempPath))
            {
                JsonSerializer.Serialize(stream, Current, SettingsJsonContext.Default.AppSettings);
            }

            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // No es crítico: la app funciona igual, solo no recordará el cambio.
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext
{
}
