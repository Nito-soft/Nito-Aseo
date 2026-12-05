using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NitoAseo.Features.Programs.Signatures;

namespace NitoAseo.Features.Downloads;

/// <summary>
/// Evalúa señales SENCILLAS y baratas. Primero mira solo el nombre (gratis);
/// únicamente si el archivo es ejecutable/script o tiene un nombre engañoso,
/// calcula hash, firma y origen. Un PDF o una foto no cuestan nada.
/// </summary>
public sealed class DownloadInspector
{
    public static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".msix", ".appx", ".com", ".scr", ".pif", ".cpl",
    };

    public static readonly HashSet<string> ScriptExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bat", ".cmd", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".ps1", ".psm1", ".hta", ".lnk", ".reg", ".jar",
    };

    private static readonly HashSet<string> DocumentLikeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".rtf", ".odt",
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".mp3", ".mp4", ".avi", ".mkv", ".wav", ".zip", ".rar",
    };

    // Formatos que WinVerifyTrust sabe verificar (PE y paquetes de Windows Installer).
    // Extensiones que deben ser un ejecutable PE (los .msi/.msix/.appx tienen otro formato).
    private static readonly HashSet<string> PeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".scr", ".com", ".cpl", ".pif",
    };

    private static bool StartsWithMz(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            Span<byte> head = stackalloc byte[2];
            return stream.Read(head) == 2 && head[0] == (byte)'M' && head[1] == (byte)'Z';
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true; // si no se puede leer, no lo acusamos de falso
        }
    }

    private static readonly HashSet<string> SignableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".msix", ".appx", ".scr", ".cpl", ".com",
    };

    private readonly ISignatureVerifier _signatures;

    public DownloadInspector(ISignatureVerifier signatures)
    {
        _signatures = signatures;
    }

    /// <summary>Paso 1, gratis: señales a partir del nombre.</summary>
    public static DownloadSignals NameSignals(string fileName)
    {
        var signals = DownloadSignals.None;
        string outer = Path.GetExtension(fileName);

        if (ExecutableExtensions.Contains(outer))
            signals |= DownloadSignals.Executable;
        if (ScriptExtensions.Contains(outer))
            signals |= DownloadSignals.Script;

        // "foto.jpg.exe" o "foto.jpg      .exe"
        string inner = Path.GetExtension(Path.GetFileNameWithoutExtension(fileName).TrimEnd());
        if ((signals & (DownloadSignals.Executable | DownloadSignals.Script)) != 0 && DocumentLikeExtensions.Contains(inner))
            signals |= DownloadSignals.DoubleExtension;

        if (fileName.Contains('‮'))
            signals |= DownloadSignals.RightToLeftOverride;

        return signals;
    }

    /// <summary>Paso 2: solo si el nombre ya es llamativo. Devuelve null si no hay que avisar.</summary>
    public async Task<DownloadAssessment?> InspectAsync(string path, long size, CancellationToken cancellationToken)
    {
        var signals = NameSignals(Path.GetFileName(path));
        if (signals == DownloadSignals.None)
            return null;

        string hash = await ComputeSha256Async(path, cancellationToken).ConfigureAwait(false);

        // La extensión puede mentir: un programa de Windows (PE) siempre empieza por "MZ".
        if (signals.HasFlag(DownloadSignals.Executable) && PeExtensions.Contains(Path.GetExtension(path)) && !StartsWithMz(path))
        {
            signals &= ~DownloadSignals.Executable;
            signals |= DownloadSignals.FakeExecutable;
        }

        var signature = SignatureStatus.NotChecked;
        if (SignableExtensions.Contains(Path.GetExtension(path)) && !signals.HasFlag(DownloadSignals.FakeExecutable))
        {
            signature = _signatures.Verify(path);
            signals |= signature switch
            {
                SignatureStatus.Valid => DownloadSignals.ValidSignature,
                SignatureStatus.Unsigned => DownloadSignals.Unsigned,
                SignatureStatus.Invalid => DownloadSignals.InvalidSignature,
                _ => DownloadSignals.None,
            };
        }

        var (zoneId, hostUrl) = ReadMarkOfTheWeb(path);
        if (zoneId is >= 3)
            signals |= DownloadSignals.FromInternet;

        return new DownloadAssessment(path, size, hash, signals, signature, zoneId, hostUrl, DateTime.Now);
    }

    public static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash);
    }

    /// <summary>
    /// Lee el flujo alternativo "Zone.Identifier" que Windows/navegadores añaden a lo descargado.
    /// ZoneId 3 = Internet, 4 = sitios restringidos.
    /// </summary>
    private static (int? ZoneId, string? HostUrl) ReadMarkOfTheWeb(string path)
    {
        try
        {
            int? zone = null;
            string? host = null;
            foreach (var line in File.ReadLines(path + ":Zone.Identifier"))
            {
                if (line.StartsWith("ZoneId=", StringComparison.OrdinalIgnoreCase) && int.TryParse(line.AsSpan(7), out var z))
                    zone = z;
                else if (line.StartsWith("HostUrl=", StringComparison.OrdinalIgnoreCase))
                    host = line[8..].Trim();
            }

            return (zone, host);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return (null, null); // sin marca: copiado a mano, generado localmente o en un disco FAT
        }
    }
}
