using System;
using System.IO;
using System.Text;

namespace NitoAseo.Core.Diagnostics;

/// <summary>
/// Registro local de errores: %LOCALAPPDATA%\Nito-Aseo\registro\errores.log.
/// Nunca se envía a ningún sitio. Si alguien quiere reportar un fallo, puede mandar ese archivo.
/// Tamaño acotado: al pasar de 512 KB se guarda como errores.anterior.log y se empieza otro.
/// </summary>
public static class ErrorLog
{
    private const long MaxBytes = 512 * 1024;
    private static readonly object Gate = new();

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nito-Aseo", "registro");

    public static string FilePath => Path.Combine(Folder, "errores.log");

    public static void Write(string where, Exception exception)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);

                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > MaxBytes)
                    File.Move(FilePath, Path.Combine(Folder, "errores.anterior.log"), overwrite: true);

                var sb = new StringBuilder();
                sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {where}");
                sb.AppendLine($"Nito-Aseo {AppVersion.Current} · Windows {Environment.OSVersion.Version} · .NET {Environment.Version}");
                sb.AppendLine(exception.ToString());
                sb.AppendLine(new string('─', 60));
                File.AppendAllText(FilePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si ni siquiera se puede escribir el registro, no hay nada más que hacer.
        }
    }
}
