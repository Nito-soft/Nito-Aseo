using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NitoAseo.Features.Tutorial;

namespace NitoAseo.Views.Controls;

/// <summary>
/// Dibuja el velo y el resaltado. Solo trabaja cuando cambia el paso o el tamaño
/// de la ventana, y nada en absoluto mientras está oculto.
/// </summary>
public partial class TutorialOverlay : UserControl
{
    private const double SpotPadding = 4;

    private TutorialViewModel? _viewModel;

    public TutorialOverlay()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        SizeChanged += (_, _) => UpdateSpotlight();
        IsVisibleChanged += OnIsVisibleChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _viewModel = e.NewValue as TutorialViewModel;

        if (_viewModel is not null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TutorialViewModel.CurrentStep))
            ScheduleUpdate();
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible)
            return;

        ScheduleUpdate();
        // Foco al botón principal para que Enter/Esc/flechas funcionen al momento.
        Dispatcher.InvokeAsync(() => NextButton.Focus(), DispatcherPriority.Input);
    }

    // Esperamos a que termine el layout del paso nuevo antes de medir.
    private void ScheduleUpdate() => Dispatcher.InvokeAsync(UpdateSpotlight, DispatcherPriority.Loaded);

    private void UpdateSpotlight()
    {
        if (!IsVisible || _viewModel?.CurrentStep is not { } step)
            return;

        var full = new Rect(0, 0, ActualWidth, ActualHeight);
        var target = step.AnchorKey is null ? null : FindAnchor(Window.GetWindow(this), step.AnchorKey);

        if (target is null || !target.IsVisible || target.ActualWidth <= 0)
        {
            Scrim.Data = Frozen(new RectangleGeometry(full));
            Spot.Visibility = Visibility.Collapsed;
            Card.VerticalAlignment = VerticalAlignment.Center;
            return;
        }

        var spot = target.TransformToVisual(this).TransformBounds(new Rect(target.RenderSize));
        spot.Inflate(SpotPadding, SpotPadding);
        spot.Intersect(full);

        Scrim.Data = Frozen(new CombinedGeometry(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(full),
            new RectangleGeometry(spot)));

        Spot.Margin = new Thickness(spot.X, spot.Y, 0, 0);
        Spot.Width = spot.Width;
        Spot.Height = spot.Height;
        Spot.Visibility = Visibility.Visible;

        // La tarjeta se coloca en la mitad opuesta para no tapar lo que se explica.
        bool targetInLowerHalf = spot.Top + (spot.Height / 2) > ActualHeight / 2;
        Card.VerticalAlignment = targetInLowerHalf ? VerticalAlignment.Top : VerticalAlignment.Bottom;
    }

    private FrameworkElement? FindAnchor(DependencyObject? root, string key)
    {
        if (root is null || ReferenceEquals(root, this))
            return null;

        if (root is FrameworkElement element && TutorialAnchor.GetKey(element) == key)
            return element;

        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var found = FindAnchor(VisualTreeHelper.GetChild(root, i), key);
            if (found is not null)
                return found;
        }

        return null;
    }

    private static Geometry Frozen(Geometry geometry)
    {
        geometry.Freeze();
        return geometry;
    }
}
