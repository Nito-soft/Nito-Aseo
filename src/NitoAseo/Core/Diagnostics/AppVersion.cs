using System;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace NitoAseo.Core.Diagnostics;

/// <summary>
/// Versión de la app al estilo SemVer: 1.0.0, 1.0.0-beta.1, etc.
/// Sirve para mostrarla y para comparar con las versiones publicadas en GitHub.
/// </summary>
public sealed class AppVersion : IComparable<AppVersion>
{
    private AppVersion(Version core, string[] preRelease)
    {
        Core = core;
        PreRelease = preRelease;
    }

    public Version Core { get; }

    /// <summary>Partes tras el guion: «beta.2» → ["beta", "2"]. Vacío en versiones finales.</summary>
    public string[] PreRelease { get; }

    public bool IsPreRelease => PreRelease.Length > 0;

    private static AppVersion? _current;

    /// <summary>La versión de este .exe (InformationalVersion, sin el «+hash» de compilación).</summary>
    public static AppVersion Current => _current ??= ReadCurrent();

    private static AppVersion ReadCurrent()
    {
        var assembly = typeof(AppVersion).Assembly;
        string? info = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (TryParse(info, out var parsed))
            return parsed;

        var v = assembly.GetName().Version ?? new Version(0, 0, 0);
        return new AppVersion(new Version(v.Major, v.Minor, Math.Max(v.Build, 0)), Array.Empty<string>());
    }

    /// <summary>Acepta «v1.2.3», «1.2.3-beta.1», «1.2.3-beta.1+abc». Devuelve false si no es una versión.</summary>
    public static bool TryParse(string? text, out AppVersion version)
    {
        version = null!;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string s = text.Trim();
        if (s.StartsWith('v') || s.StartsWith('V'))
            s = s[1..];

        int plus = s.IndexOf('+');
        if (plus >= 0)
            s = s[..plus];

        string corePart = s;
        string[] pre = Array.Empty<string>();
        int dash = s.IndexOf('-');
        if (dash >= 0)
        {
            corePart = s[..dash];
            pre = s[(dash + 1)..].Split('.', StringSplitOptions.RemoveEmptyEntries);
        }

        if (!Version.TryParse(corePart.Contains('.') ? corePart : corePart + ".0", out var core))
            return false;

        version = new AppVersion(new Version(core.Major, core.Minor, Math.Max(core.Build, 0)), pre);
        return true;
    }

    public int CompareTo(AppVersion? other)
    {
        if (other is null)
            return 1;

        int byCore = Core.CompareTo(other.Core);
        if (byCore != 0)
            return byCore;

        // Misma base: la versión final va DESPUÉS de cualquier beta (1.0.0 > 1.0.0-beta.9).
        if (!IsPreRelease || !other.IsPreRelease)
            return IsPreRelease == other.IsPreRelease ? 0 : (IsPreRelease ? -1 : 1);

        for (int i = 0; i < Math.Min(PreRelease.Length, other.PreRelease.Length); i++)
        {
            string a = PreRelease[i], b = other.PreRelease[i];
            bool aNum = long.TryParse(a, NumberStyles.None, CultureInfo.InvariantCulture, out long an);
            bool bNum = long.TryParse(b, NumberStyles.None, CultureInfo.InvariantCulture, out long bn);

            int cmp = (aNum, bNum) switch
            {
                (true, true) => an.CompareTo(bn),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.Compare(a, b, StringComparison.OrdinalIgnoreCase),
            };
            if (cmp != 0)
                return cmp;
        }

        return PreRelease.Length.CompareTo(other.PreRelease.Length);
    }

    public override string ToString()
        => IsPreRelease ? $"{Core}-{string.Join('.', PreRelease)}" : Core.ToString();

    /// <summary>Para mostrar: «1.0.0 beta 1».</summary>
    public string ToDisplayString()
        => IsPreRelease ? $"{Core} {string.Join(' ', PreRelease.Select(p => p.ToLowerInvariant()))}" : Core.ToString();
}
