using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace NitoAseo.Views;

/// <summary>
/// Bienvenida con el logo grande. Aparece con un fundido de 200 ms y se cierra con otro igual.
/// Si en Windows están desactivados los «Efectos de animación», aparece y se va sin fundidos.
/// </summary>
public partial class SplashWindow : Window
{
    private static readonly Duration Fade = new(TimeSpan.FromMilliseconds(200));
    private static readonly IEasingFunction Ease = CreateEase();

    private readonly bool _animate = SystemParameters.ClientAreaAnimation;
    private bool _closing;

    public SplashWindow(TimeSpan expectedDuration)
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (!_animate)
            {
                Opacity = 1;
                Progress.Width = 180;
                return;
            }

            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Fade) { EasingFunction = Ease });
            Progress.BeginAnimation(WidthProperty,
                new DoubleAnimation(0, 180, new Duration(expectedDuration)) { EasingFunction = Ease });
        };
    }

    /// <summary>Fundido de salida y cierre real de la ventana (libera todo).</summary>
    public void FadeOutAndClose()
    {
        if (_closing)
            return;
        _closing = true;

        if (!_animate)
        {
            Close();
            return;
        }

        var fade = new DoubleAnimation(Opacity, 0, Fade) { EasingFunction = Ease };
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    private static IEasingFunction CreateEase()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        ease.Freeze();
        return ease;
    }
}
