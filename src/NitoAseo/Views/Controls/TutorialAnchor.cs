using System.Windows;

namespace NitoAseo.Views.Controls;

/// <summary>
/// Marca un elemento como "destino" de un paso del tutorial:
/// &lt;Button controls:TutorialAnchor.Key="replay" /&gt;
/// Así los pasos (en Features/Tutorial) no dependen de nombres internos de la vista.
/// </summary>
public static class TutorialAnchor
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
        "Key", typeof(string), typeof(TutorialAnchor), new PropertyMetadata(null));

    public static string? GetKey(DependencyObject element) => (string?)element.GetValue(KeyProperty);

    public static void SetKey(DependencyObject element, string? value) => element.SetValue(KeyProperty, value);
}
