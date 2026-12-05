using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace NitoAseo.Core.Theming;

/// <summary>
/// Lee UN valor del registro: el modo de color de aplicaciones de Windows.
/// (No es el lector de registro de limpieza; ese vive en Features/Registry.)
/// </summary>
internal static class SystemThemeDetector
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsUseLightTheme = "AppsUseLightTheme";

    public static bool IsWindowsInDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            // 0 = oscuro, 1 = claro. Si no existe (Windows antiguo), asumimos claro.
            return key?.GetValue(AppsUseLightTheme) is int value && value == 0;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
