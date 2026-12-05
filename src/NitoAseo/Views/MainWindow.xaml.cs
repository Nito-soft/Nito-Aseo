using System;
using System.ComponentModel;
using System.Windows;
using NitoAseo.Core.Theming;
using NitoAseo.ViewModels;

namespace NitoAseo.Views;

public partial class MainWindow : Window
{
    private readonly IThemeService _theme;
    private readonly MainViewModel _viewModel;
    private SystemThemeWatcher? _systemThemeWatcher;

    public MainWindow(MainViewModel viewModel, IThemeService theme)
    {
        InitializeComponent();
        DataContext = viewModel;
        _viewModel = viewModel;
        _viewModel.DownloadAlerts.AlertArrived += OnDownloadAlertArrived;
        _theme = theme;
        _theme.EffectiveThemeChanged += OnEffectiveThemeChanged;

        // Tamaño inicial según la escala elegida y la pantalla (antes de mostrarse: se centra bien).
        ApplyWindowSize(initial: true);
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    // Tamaño de diseño con texto Normal. Con «Grande» la ventana se abre un 12 % mayor (si cabe).
    private const double BaseWidth = 1320, BaseHeight = 800, BaseMinWidth = 1100, BaseMinHeight = 620;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.InterfaceSize))
            ApplyWindowSize(initial: false);
    }

    /// <summary>
    /// Ajusta la ventana a la escala sin salirse nunca del área de trabajo (pantalla menos barra de tareas).
    /// Al pasar a «Grande» solo crece (y se recoloca si se sale); al pasar a «Normal» no encoge lo que elegiste.
    /// </summary>
    private void ApplyWindowSize(bool initial)
    {
        double scale = _viewModel.InterfaceSize.WindowFactor();
        var area = SystemParameters.WorkArea;

        MinWidth = Math.Min(BaseMinWidth * scale, area.Width);
        MinHeight = Math.Min(BaseMinHeight * scale, area.Height);

        double targetWidth = Math.Min(BaseWidth * scale, area.Width * 0.96);
        double targetHeight = Math.Min(BaseHeight * scale, area.Height * 0.96);

        if (initial)
        {
            Width = Math.Max(targetWidth, MinWidth);
            Height = Math.Max(targetHeight, MinHeight);
            return;
        }

        if (WindowState != WindowState.Normal)
            return;

        if (Width < targetWidth)
            Width = targetWidth;
        if (Height < targetHeight)
            Height = targetHeight;

        // Si al crecer se sale de la pantalla, la devolvemos dentro.
        if (Left + Width > area.Right)
            Left = Math.Max(area.Left, area.Right - Width);
        if (Top + Height > area.Bottom)
            Top = Math.Max(area.Top, area.Bottom - Height);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // El HWND ya existe: enganchamos el aviso de cambio de tema y ajustamos la barra de título.
        _systemThemeWatcher = new SystemThemeWatcher(this, _theme.RefreshFromSystem);
        NativeTitleBar.Apply(this, _theme.IsDark);
    }

    private void OnEffectiveThemeChanged(object? sender, EventArgs e) => NativeTitleBar.Apply(this, _theme.IsDark);

    // Si la ventana está en segundo plano, parpadea en la barra de tareas (sin robar el foco).
    private void OnDownloadAlertArrived(object? sender, EventArgs e)
    {
        if (!IsActive)
            NativeTaskbar.Flash(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.DownloadAlerts.AlertArrived -= OnDownloadAlertArrived;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _systemThemeWatcher?.Dispose();
        _theme.EffectiveThemeChanged -= OnEffectiveThemeChanged;
        base.OnClosed(e);
    }
}
