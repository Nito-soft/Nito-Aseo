using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using NitoAseo.Features.Help;

namespace NitoAseo.Views.Help;

public partial class HelpChatPanel : UserControl
{
    private HelpChatViewModel? _viewModel;

    public HelpChatPanel()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.MessageAdded -= OnMessageAdded;

        _viewModel = e.NewValue as HelpChatViewModel;
        if (_viewModel is not null)
            _viewModel.MessageAdded += OnMessageAdded;
    }

    // Baja al último mensaje cuando el diseño ya está hecho (una sola vez por mensaje).
    private void OnMessageAdded(object? sender, EventArgs e)
        => Dispatcher.InvokeAsync(Scroller.ScrollToEnd, DispatcherPriority.Loaded);

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            Dispatcher.InvokeAsync(() =>
            {
                Scroller.ScrollToEnd();
                InputBox.Focus();
                Keyboard.Focus(InputBox);
            }, DispatcherPriority.Input);
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _viewModel is not null)
        {
            _viewModel.IsOpen = false;
            e.Handled = true;
            return;
        }

        base.OnPreviewKeyDown(e);
    }
}
