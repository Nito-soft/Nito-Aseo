using System;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Temp.Texts;

namespace NitoAseo.Features.Temp;

public sealed class TempEntryViewModel : ObservableObject
{
    private readonly Func<ITempTexts> _texts;
    private readonly Action _selectionChanged;
    private readonly DateTime _scannedAtUtc;
    private bool _isSelected;

    public TempEntryViewModel(TempEntry entry, DateTime scannedAtUtc, Func<ITempTexts> texts, Action selectionChanged)
    {
        Entry = entry;
        _scannedAtUtc = scannedAtUtc;
        _texts = texts;
        _selectionChanged = selectionChanged;
    }

    public TempEntry Entry { get; }

    public string Name => Entry.Name;

    /// <summary>Lo que leen los lectores de pantalla en la fila.</summary>
    public override string ToString() => Name;

    public string SizeText => Temp.SizeText.Format(Entry.SizeBytes);

    public bool IsDirectory => Entry.IsDirectory;

    public string Detail => _texts().EntryDetail(Entry, _scannedAtUtc);

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                _selectionChanged();
        }
    }

    public void SetSelectedSilently(bool value)
    {
        _isSelected = value;
        OnPropertyChanged(nameof(IsSelected));
    }

    public void RefreshTexts() => OnPropertyChanged(nameof(Detail));
}

public sealed class TempRootViewModel : ObservableObject
{
    private readonly Func<ITempTexts> _texts;

    public TempRootViewModel(TempRootInfo root, Func<ITempTexts> texts)
    {
        Root = root;
        _texts = texts;
    }

    public TempRootInfo Root { get; }

    public string Title => _texts().RootTitle(Root.Kind);

    public string Detail => _texts().RootDetail(Root);

    public string SizeText => Root.Accessible ? Temp.SizeText.Format(Root.TotalBytes) : "—";

    public bool IsAccessible => Root.Accessible;

    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Detail));
    }
}
