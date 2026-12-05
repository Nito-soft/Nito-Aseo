using System;

namespace NitoAseo.Features.Programs.Classification;

/// <summary>
/// Listas de patrones usadas por el clasificador. Son heurísticas: puedes ajustarlas aquí
/// sin tocar el resto del código. Todo en minúsculas.
/// </summary>
internal static class KnownPatterns
{
    /// <summary>Runtimes y componentes de los que dependen otros programas.</summary>
    public static readonly string[] RuntimeKeywords =
    {
        "redistributable", "runtime", "visual c++", "vcredist", ".net", "webview2", "directx",
        "windows app runtime", "windows sdk", "update health tools", "microsoft edge", "physx",
        "vulkan", "openal", "windows driver package", "controlador", "driver",
    };

    /// <summary>Fabricantes de hardware.</summary>
    public static readonly string[] HardwareVendors =
    {
        "intel", "advanced micro devices", "amd", "nvidia", "realtek", "qualcomm", "broadcom",
        "mediatek", "synaptics", "elan", "conexant", "dolby", "dts", "killer", "rivet networks",
        "marvell", "asmedia", "via technologies",
    };

    /// <summary>Palabras que, junto a un fabricante de hardware, indican un controlador.</summary>
    public static readonly string[] HardwareComponentKeywords =
    {
        "chipset", "graphics", "audio", "bluetooth", "wireless", "wi-fi", "wifi", "ethernet",
        "lan", "management engine", "serial io", "rapid storage", "thunderbolt", "firmware",
        "touchpad", "usb", "sound", "display",
    };

    /// <summary>Software que suele venir preinstalado o en modo prueba.</summary>
    public static readonly string[] BloatKeywords =
    {
        "wildtangent", "candy crush", "booking.com", "mcafee", "trial", "(prueba)", "versión de prueba",
        "dropbox promotion", "hp jumpstart", "hp documentation", "power2go", "game explorer",
    };

    /// <summary>Patrones comunes de software no deseado (barras, adware, "optimizadores" agresivos).</summary>
    public static readonly string[] UnwantedKeywords =
    {
        "toolbar", "search protect", "searchprotect", "browser defender", "browser helper",
        "coupon", "shopping assistant", "conduit", "babylon", "mywebsearch", "ask toolbar",
        "opencandy", "wajam", "superfish", "delta search", "yontoo", "crossrider",
        "pc optimizer", "registry cleaner", "speedup", "speed up my pc", "driver updater",
    };

    /// <summary>Rutas donde un programa instalado no debería vivir.</summary>
    public static readonly string[] OddPathMarkers =
    {
        @"\temp\", @"\tmp\", @"\downloads\", @"\$recycle.bin\", @"\appdata\local\temp\",
    };

    public static bool ContainsAny(string text, string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
