using System;
using System.Windows;

namespace NitoAseo.Core.Theming;

/// <summary>
/// Tamaño del texto. «Normal» ya es cómodo (lectura a 15 px). «Grande» sube letra, interlineado
/// y huecos un 20 %. Los bordes siguen siendo de 1 px: no se escala la ventana, se cambian tamaños.
/// </summary>
public enum InterfaceSize
{
    Normal,
    Large,
}

public static class InterfaceSizeExtensions
{
    /// <summary>Cuánto más grande se abre la ventana con cada tamaño (para que quepa el texto).</summary>
    public static double WindowFactor(this InterfaceSize size) => size == InterfaceSize.Large ? 1.12 : 1.0;
}

/// <summary>
/// Cambia el diccionario de tamaños (posición 1 de MergedDictionaries en App.xaml), igual que
/// ThemeService hace con los colores. Todo usa DynamicResource: el cambio es instantáneo.
/// </summary>
public sealed class InterfaceSizeService
{
    private const int SlotIndex = 1;
    private static readonly Uri NormalUri = new("/NitoAseo;component/Themes/Sizes.Normal.xaml", UriKind.Relative);
    private static readonly Uri LargeUri = new("/NitoAseo;component/Themes/Sizes.Large.xaml", UriKind.Relative);

    private readonly Application _app;
    private ResourceDictionary? _normal;
    private ResourceDictionary? _large;

    public InterfaceSizeService(Application app)
    {
        _app = app;
    }

    public InterfaceSize Current { get; private set; } = InterfaceSize.Normal;

    public void Apply(InterfaceSize size)
    {
        var dictionary = size == InterfaceSize.Large
            ? (_large ??= new ResourceDictionary { Source = LargeUri })
            : (_normal ??= new ResourceDictionary { Source = NormalUri });

        var merged = _app.Resources.MergedDictionaries;
        if (merged.Count > SlotIndex && !ReferenceEquals(merged[SlotIndex], dictionary))
            merged[SlotIndex] = dictionary;

        Current = size;
    }
}
