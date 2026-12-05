using System;
using System.IO;
using Microsoft.VisualBasic.FileIO;

namespace NitoAseo.Features.Downloads;

/// <summary>"Borrar" en Nito-Aseo = enviar a la Papelera. Si te equivocas, se puede recuperar.</summary>
public static class RecycleBin
{
    public static bool TrySend(string path, out string? error)
    {
        error = null;
        try
        {
            if (!File.Exists(path))
            {
                error = "not-found";
                return false;
            }

            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException or System.Security.SecurityException)
        {
            error = ex.Message;
            return false;
        }
    }
}
