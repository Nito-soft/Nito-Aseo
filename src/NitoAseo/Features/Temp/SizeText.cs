using System.Globalization;

namespace NitoAseo.Features.Temp;

/// <summary>Tamaños legibles en español: "850 KB", "12,4 MB", "1,25 GB".</summary>
public static class SizeText
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    public static string Format(long bytes)
    {
        const double Kb = 1024, Mb = Kb * 1024, Gb = Mb * 1024;
        if (bytes >= Gb)
            return (bytes / Gb).ToString("0.##", Es) + " GB";
        if (bytes >= Mb)
            return (bytes / Mb).ToString("0.#", Es) + " MB";
        if (bytes >= Kb)
            return (bytes / Kb).ToString("0", Es) + " KB";
        return bytes.ToString(Es) + " B";
    }

    public static string Count(int value) => value.ToString("N0", Es);
}
