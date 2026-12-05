namespace NitoAseo.Core.Dialogs;

/// <summary>Los ViewModels piden confirmaciones sin conocer las ventanas.</summary>
public interface IDialogService
{
    bool Confirm(string title, string message, bool isWarning = false);
}
