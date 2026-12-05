using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace NitoAseo.Core.Theming;

/// <summary>
/// Escucha el aviso WM_SETTINGCHANGE("ImmersiveColorSet") que Windows envía a la ventana
/// cuando cambias de tema. Es un gancho en el bucle de mensajes que YA existe:
/// cero hilos, cero temporizadores, cero sondeo (polling).
/// </summary>
public sealed class SystemThemeWatcher : IDisposable
{
    private const int WM_SETTINGCHANGE = 0x001A;

    private readonly Action _onSystemThemeChanged;
    private readonly HwndSourceHook _hook;
    private HwndSource? _source;

    public SystemThemeWatcher(Window window, Action onSystemThemeChanged)
    {
        _onSystemThemeChanged = onSystemThemeChanged;
        _hook = WndProc;

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
            throw new InvalidOperationException("Crear el watcher en OnSourceInitialized o después.");

        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(_hook);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_SETTINGCHANGE
            && lParam != IntPtr.Zero
            && Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
        {
            _onSystemThemeChanged();
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source?.RemoveHook(_hook);
        _source = null;
    }
}
