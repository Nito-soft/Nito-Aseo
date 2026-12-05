using System;
using System.Collections.ObjectModel;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Downloads.Texts;

namespace NitoAseo.Features.Downloads;

public sealed class DownloadHistoryItem : ObservableObject
{
    private readonly Func<IDownloadTexts> _texts;

    public DownloadHistoryItem(string fileName, DownloadHistoryOutcome outcome, Func<IDownloadTexts> texts)
    {
        FileName = fileName;
        Outcome = outcome;
        Time = DateTime.Now;
        _texts = texts;
    }

    public DateTime Time { get; }

    public string TimeText => Time.ToString("HH:mm");

    public string FileName { get; }

    public DownloadHistoryOutcome Outcome { get; }

    public string Text => _texts().History(Outcome);

    public void RefreshTexts() => OnPropertyChanged(nameof(Text));
}

/// <summary>Historial de la sesión, solo en memoria y con tope (no crece sin límite).</summary>
public sealed class DownloadHistory
{
    private const int MaxItems = 50;
    private readonly Func<IDownloadTexts> _texts;

    public DownloadHistory(Func<IDownloadTexts> texts)
    {
        _texts = texts;
    }

    public ObservableCollection<DownloadHistoryItem> Items { get; } = new();

    /// <summary>Llamar en el hilo de la interfaz.</summary>
    public void Add(string fileName, DownloadHistoryOutcome outcome)
    {
        // Una sola fila por archivo: la decisión nueva sustituye a la anterior y sube arriba.
        for (int i = Items.Count - 1; i >= 0; i--)
        {
            if (string.Equals(Items[i].FileName, fileName, StringComparison.OrdinalIgnoreCase))
                Items.RemoveAt(i);
        }

        Items.Insert(0, new DownloadHistoryItem(fileName, outcome, _texts));
        while (Items.Count > MaxItems)
            Items.RemoveAt(Items.Count - 1);
    }

    public void RefreshTexts()
    {
        foreach (var item in Items)
            item.RefreshTexts();
    }
}
