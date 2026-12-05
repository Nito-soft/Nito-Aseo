using System.Windows;
using NitoAseo.Core.Dialogs;

namespace NitoAseo.Views.Dialogs;

/// <summary>Usa el cuadro de diálogo nativo de Windows: cero coste extra de memoria.</summary>
public sealed class MessageBoxDialogService : IDialogService
{
    public bool Confirm(string title, string message, bool isWarning = false)
    {
        var icon = isWarning ? MessageBoxImage.Warning : MessageBoxImage.Question;
        var owner = Application.Current?.MainWindow;

        var result = owner is null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, icon, MessageBoxResult.No)
            : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, icon, MessageBoxResult.No);

        return result == MessageBoxResult.Yes;
    }
}
