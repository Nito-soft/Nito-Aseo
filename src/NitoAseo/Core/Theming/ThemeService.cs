using System;
using System.Collections.ObjectModel;
using System.Windows;

namespace NitoAseo.Core.Theming;

/// <summary>
/// Cambia la paleta intercambiando UN diccionario de recursos (posición 0 de los
/// MergedDictionaries de App.xaml). Todos los estilos usan DynamicResource, así que
/// WPF repinta al instante. Cada paleta se carga una sola vez y se reutiliza.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private const int PaletteSlot = 0;

    private static readonly Uri LightUri = new("/NitoAseo;component/Themes/Colors.Light.xaml", UriKind.Relative);
    private static readonly Uri DarkUri = new("/NitoAseo;component/Themes/Colors.Dark.xaml", UriKind.Relative);

    private readonly Collection<ResourceDictionary> _merged;
    private ResourceDictionary? _light;
    private ResourceDictionary? _dark;
    private bool _applied;

    public ThemeService(Application app)
    {
        _merged = app.Resources.MergedDictionaries;
        _light = _merged[PaletteSlot]; // App.xaml arranca con la paleta clara: la reutilizamos.
    }

    public AppThemeMode Mode { get; private set; } = AppThemeMode.Auto;

    public bool IsDark { get; private set; }

    public event EventHandler? EffectiveThemeChanged;

    public void SetMode(AppThemeMode mode)
    {
        Mode = mode;
        Apply();
    }

    public void RefreshFromSystem()
    {
        if (Mode == AppThemeMode.Auto)
            Apply();
    }

    private void Apply()
    {
        bool dark = Mode switch
        {
            AppThemeMode.Dark => true,
            AppThemeMode.Light => false,
            _ => SystemThemeDetector.IsWindowsInDarkMode(),
        };

        if (_applied && dark == IsDark)
            return; // Nada que hacer: evitamos repintar sin motivo.

        IsDark = dark;
        _applied = true;

        _merged[PaletteSlot] = dark
            ? (_dark ??= new ResourceDictionary { Source = DarkUri })
            : (_light ??= new ResourceDictionary { Source = LightUri });

        EffectiveThemeChanged?.Invoke(this, EventArgs.Empty);
    }
}
