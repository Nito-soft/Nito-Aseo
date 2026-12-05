using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace NitoAseo.Views.Behaviors;

/// <summary>
/// Animaciones sutiles de entrada: el elemento aparece con un fundido corto y sube unos pocos píxeles.
///   • Duran 120–180 ms y se detienen solas: en reposo no hay nada animándose (0 % CPU).
///   • Respetan Windows: si «Efectos de animación» está desactivado (Accesibilidad), no se anima nada.
/// Uso: &lt;Border behaviors:Motion.Entrance="Rise"/&gt;  (Rise = fundido + subida, Fade = solo fundido)
/// </summary>
public static class Motion
{
    public enum Kind
    {
        None,
        Fade,
        Rise,
    }

    private static readonly Duration Short = new(TimeSpan.FromMilliseconds(150));
    private static readonly IEasingFunction Ease = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });

    public static readonly DependencyProperty EntranceProperty = DependencyProperty.RegisterAttached(
        "Entrance", typeof(Kind), typeof(Motion), new PropertyMetadata(Kind.None, OnEntranceChanged));

    public static Kind GetEntrance(DependencyObject d) => (Kind)d.GetValue(EntranceProperty);

    public static void SetEntrance(DependencyObject d, Kind value) => d.SetValue(EntranceProperty, value);

    /// <summary>Windows → Accesibilidad → Efectos visuales → «Efectos de animación».</summary>
    public static bool AnimationsEnabled => SystemParameters.ClientAreaAnimation;

    private static void OnEntranceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        element.Loaded -= OnLoaded;
        element.IsVisibleChanged -= OnIsVisibleChanged;
        if ((Kind)e.NewValue == Kind.None)
            return;

        element.Loaded += OnLoaded;
        element.IsVisibleChanged += OnIsVisibleChanged;
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) => Play((FrameworkElement)sender);

    private static void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
            Play((FrameworkElement)sender);
    }

    public static void Play(FrameworkElement element)
    {
        if (!AnimationsEnabled || !element.IsVisible)
            return;

        var kind = GetEntrance(element);
        var fade = new DoubleAnimation(0, 1, Short) { EasingFunction = Ease };
        fade.Freeze();
        // HoldEnd por defecto deja Opacity=1 "sujeta" por la animación, lo cual es correcto y no gasta CPU.
        element.BeginAnimation(UIElement.OpacityProperty, fade);

        if (kind != Kind.Rise)
            return;

        if (element.RenderTransform is not TranslateTransform move || move.IsFrozen)
        {
            move = new TranslateTransform();
            element.RenderTransform = move;
        }

        var rise = new DoubleAnimation(5, 0, Short) { EasingFunction = Ease };
        rise.Freeze();
        move.BeginAnimation(TranslateTransform.YProperty, rise);
    }

    private static IEasingFunction Freeze(CubicEase ease)
    {
        ease.Freeze();
        return ease;
    }
}
