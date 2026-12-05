using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;

namespace NitoAseo.Features.Programs.Signatures;

/// <summary>
/// Verifica la firma Authenticode con la API de Windows (WinVerifyTrust).
/// Sin red: no consulta listas de revocación, así que nunca se queda esperando a internet.
/// Resultado en caché solo durante la sesión (por ruta).
/// </summary>
public sealed class AuthenticodeVerifier : ISignatureVerifier
{
    // Archivos muy grandes (juegos) tardarían en calcular el hash: no merece la pena.
    private const long MaxFileSizeBytes = 200L * 1024 * 1024;

    private const uint WTD_UI_NONE = 2;
    private const uint WTD_REVOKE_NONE = 0;
    private const uint WTD_CHOICE_FILE = 1;
    private const uint WTD_STATEACTION_VERIFY = 1;
    private const uint WTD_STATEACTION_CLOSE = 2;
    private const uint WTD_REVOCATION_CHECK_NONE = 0x10;
    private const uint WTD_CACHE_ONLY_URL_RETRIEVAL = 0x1000;

    private const int TRUST_E_NOSIGNATURE = unchecked((int)0x800B0100);
    private const int TRUST_E_SUBJECT_FORM_UNKNOWN = unchecked((int)0x800B0003);
    private const int TRUST_E_PROVIDER_UNKNOWN = unchecked((int)0x800B0001);
    private const int CRYPT_E_FILE_ERROR = unchecked((int)0x80092003);

    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    private readonly ConcurrentDictionary<string, SignatureStatus>? _cache;

    /// <param name="cacheResults">
    /// True para programas instalados (la ruta no cambia durante la sesión).
    /// False para Descargas: un archivo nuevo puede reutilizar el mismo nombre.
    /// </param>
    public AuthenticodeVerifier(bool cacheResults = true)
    {
        if (cacheResults)
            _cache = new ConcurrentDictionary<string, SignatureStatus>(StringComparer.OrdinalIgnoreCase);
    }

    public SignatureStatus Verify(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return SignatureStatus.NotChecked;

        return _cache is null ? VerifyCore(filePath) : _cache.GetOrAdd(filePath, VerifyCore);
    }

    private static SignatureStatus VerifyCore(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxFileSizeBytes)
                return SignatureStatus.NotChecked;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return SignatureStatus.NotChecked;
        }

        IntPtr pathPtr = IntPtr.Zero;
        IntPtr fileInfoPtr = IntPtr.Zero;
        try
        {
            pathPtr = Marshal.StringToHGlobalUni(path);

            var fileInfo = new WINTRUST_FILE_INFO
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
                pcwszFilePath = pathPtr,
            };
            fileInfoPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
            Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);

            var data = new WINTRUST_DATA
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
                dwUIChoice = WTD_UI_NONE,
                fdwRevocationChecks = WTD_REVOKE_NONE,
                dwUnionChoice = WTD_CHOICE_FILE,
                pFile = fileInfoPtr,
                dwStateAction = WTD_STATEACTION_VERIFY,
                dwProvFlags = WTD_REVOCATION_CHECK_NONE | WTD_CACHE_ONLY_URL_RETRIEVAL,
            };

            var action = GenericVerifyV2;
            int result = WinVerifyTrust(new IntPtr(-1), ref action, ref data);

            // Liberar el estado interno que reservó Windows.
            data.dwStateAction = WTD_STATEACTION_CLOSE;
            WinVerifyTrust(new IntPtr(-1), ref action, ref data);

            return result switch
            {
                0 => SignatureStatus.Valid,
                TRUST_E_NOSIGNATURE or TRUST_E_SUBJECT_FORM_UNKNOWN or TRUST_E_PROVIDER_UNKNOWN => SignatureStatus.Unsigned,
                CRYPT_E_FILE_ERROR => SignatureStatus.NotChecked,
                _ => SignatureStatus.Invalid,
            };
        }
        catch (DllNotFoundException)
        {
            return SignatureStatus.NotChecked;
        }
        finally
        {
            if (fileInfoPtr != IntPtr.Zero)
            {
                Marshal.DestroyStructure<WINTRUST_FILE_INFO>(fileInfoPtr);
                Marshal.FreeHGlobal(fileInfoPtr);
            }

            if (pathPtr != IntPtr.Zero)
                Marshal.FreeHGlobal(pathPtr);
        }
    }

    [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false)]
    private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid pgActionId, ref WINTRUST_DATA pWvtData);

    [StructLayout(LayoutKind.Sequential)]
    private struct WINTRUST_FILE_INFO
    {
        public uint cbStruct;
        public IntPtr pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WINTRUST_DATA
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }
}
