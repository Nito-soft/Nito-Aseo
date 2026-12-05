using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NitoAseo.Views.Behaviors;

/// <summary>
/// Recorta el contenido de un Border a sus esquinas redondeadas, para que las cabeceras y pies
/// con fondo propio no "asomen" por las esquinas. Solo recalcula al cambiar de tamaño (coste ~0).
/// Uso: &lt;Border CornerRadius="12" behaviors:RoundedClip.IsEnabled="True"&gt;
/// </summary>
public static class RoundedClip
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(RoundedClip), new PropertyMetadata(false, OnChanged));

    public static bool GetIsEnabled(DependencyObject d) => (bool)d.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject d, bool value) => d.SetValue(IsEnabledProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Border border)
            return;

        border.SizeChanged -= OnSizeChanged;
        border.Loaded -= OnLoaded;
        if (e.NewValue is true)
        {
            border.SizeChanged += OnSizeChanged;
            border.Loaded += OnLoaded;
        }
        else if (border.Child is UIElement child)
        {
            child.Clip = null;
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) => Apply((Border)sender);

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) => Apply((Border)sender);

    private static void Apply(Border border)
    {
        if (border.Child is not FrameworkElement child || child.ActualWidth <= 0 || child.ActualHeight <= 0)
            return;

        // El recorte se expresa en coordenadas del hijo, que no incluyen su Margin ni el Padding
        // del Border: se desplaza para que coincida con el interior real del Border. Así el texto
        // con margen (p. ej. «TAMAÑO DEL TEXTO») no pierde su primera letra en la esquina.
        var bt = border.BorderThickness;
        var pad = border.Padding;
        var m = child.Margin;

        // Si el contenido ya está separado del borde (margen o padding), no hace falta recortar:
        // así nunca se come la primera letra de un título.
        if (pad.Left + m.Left > 0 || pad.Top + m.Top > 0)
        {
            child.Clip = null;
            return;
        }
        double innerW = border.ActualWidth - bt.Left - bt.Right;
        double innerH = border.ActualHeight - bt.Top - bt.Bottom;
        if (innerW <= 0 || innerH <= 0)
            return;
        double radius = Math.Max(0, border.CornerRadius.TopLeft - Math.Max(bt.Left, bt.Top));
        var rect = new Rect(-(pad.Left + m.Left), -(pad.Top + m.Top), innerW, innerH);
        var clip = new RectangleGeometry(rect, radius, radius);
        clip.Freeze();
        child.Clip = clip;
    }
}
