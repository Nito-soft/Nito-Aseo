using System;
using System.IO;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Downloads.Texts;

namespace NitoAseo.Features.Downloads;

/// <summary>
/// Cola de alertas que se muestran en la ventana principal (una cada vez, con contador).
/// No es modal: no bloquea la app ni roba el foco; si la ventana no está activa, la vista
/// hace parpadear el botón de la barra de tareas.
/// </summary>
public sealed class DownloadAlertsViewModel : ObservableObject, IDisposable
{
    private readonly DownloadsGuard _guard;
    private readonly DefenderScanner _defender;
    private readonly ExplanationService _explanations;
    private readonly DownloadHistory _history;
    private readonly Dispatcher _dispatcher;
    private readonly Func<IDownloadTexts> _textsAccessor;
    private readonly ObservableCollection<DownloadAlertViewModel> _queue = new();

    public DownloadAlertsViewModel(DownloadsGuard guard, DefenderScanner defender, ExplanationService explanations, DownloadHistory history)
    {
        _guard = guard;
        _defender = defender;
        _explanations = explanations;
        _history = history;
        _dispatcher = Dispatcher.CurrentDispatcher; // se crea en el hilo de la interfaz
        _textsAccessor = () => Texts;

        TrustCommand = new RelayCommand(Trust, () => Current is not null);
        DeleteCommand = new RelayCommand(Delete, () => Current is not null);
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => Current is { IsScanning: false });
        LaterCommand = new RelayCommand(Later, () => Current is not null);

        _guard.Inspected += OnInspected;
        _guard.FileRemoved += OnFileRemoved;
        _explanations.ModeChanged += OnModeChanged;
    }

    /// <summary>Para que la vista avise (parpadeo en la barra de tareas) sin robar el foco.</summary>
    public event EventHandler? AlertArrived;

    public IDownloadTexts Texts => _explanations.Pick<IDownloadTexts>(CalmDownloadTexts.Instance, TechnicalDownloadTexts.Instance);

    public DownloadAlertViewModel? Current => _queue.Count > 0 ? _queue[0] : null;

    public bool HasAlert => _queue.Count > 0;

    public string CounterText => _queue.Count > 1 ? $"1 / {_queue.Count}" : string.Empty;

    public bool IsDefenderAvailable => _defender.IsAvailable;

    public RelayCommand TrustCommand { get; }

    public RelayCommand DeleteCommand { get; }

    public AsyncRelayCommand ScanCommand { get; }

    public RelayCommand LaterCommand { get; }

    public void Dispose()
    {
        _guard.Inspected -= OnInspected;
        _guard.FileRemoved -= OnFileRemoved;
        _explanations.ModeChanged -= OnModeChanged;
    }

    private void OnInspected(object? sender, DownloadInspectedEventArgs e)
        => _dispatcher.InvokeAsync(() => Enqueue(e));

    // Si el archivo ya no está en Descargas, su tarjeta se cierra sola.
    private void OnFileRemoved(object? sender, string path)
        => _dispatcher.InvokeAsync(() =>
        {
            bool removed = false;
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                var alert = _queue[i];
                if (!string.Equals(alert.Assessment.FullPath, path, StringComparison.OrdinalIgnoreCase) || File.Exists(path))
                    continue;

                _queue.RemoveAt(i);
                _history.Add(alert.Assessment.FileName, DownloadHistoryOutcome.AlreadyGone);
                removed = true;
            }

            if (removed)
                RaiseQueueChanged();
        });

    private void Enqueue(DownloadInspectedEventArgs e)
    {
        var a = e.Assessment;
        if (e.AlreadyTrusted)
        {
            _history.Add(a.FileName, DownloadHistoryOutcome.AlreadyTrusted);
            return;
        }

        // Un mismo archivo puede generar varios eventos: una sola alerta por archivo.
        if (_queue.Any(q => string.Equals(q.Assessment.FullPath, a.FullPath, StringComparison.OrdinalIgnoreCase)
                            && q.Assessment.Sha256 == a.Sha256))
            return;

        _queue.Add(new DownloadAlertViewModel(a, _textsAccessor));
        _history.Add(a.FileName, DownloadHistoryOutcome.Alerted);
        RaiseQueueChanged();
        AlertArrived?.Invoke(this, EventArgs.Empty);
    }

    private void Trust()
    {
        if (Current is not { } alert)
            return;

        var a = alert.Assessment;
        _guard.Trusted.Add(new TrustedFile(a.Sha256, a.FileName, a.SizeBytes, DateTime.Now));
        _history.Add(a.FileName, DownloadHistoryOutcome.MarkedNormal);
        Dequeue();
    }

    private void Delete()
    {
        if (Current is not { } alert)
            return;

        var name = alert.FileName;
        if (RecycleBin.TrySend(alert.Assessment.FullPath, out var error))
        {
            _history.Add(name, DownloadHistoryOutcome.SentToRecycleBin);
            Dequeue();
        }
        else if (error == "not-found")
        {
            _history.Add(name, DownloadHistoryOutcome.AlreadyGone);
            Dequeue();
        }
        else
        {
            // Se queda la alerta con un aviso suave: la persona puede cerrar el archivo y reintentar.
            alert.Feedback = DownloadHistoryOutcome.DeleteFailed;
        }
    }

    private async Task ScanAsync()
    {
        if (Current is not { } alert)
            return;

        alert.IsScanning = true;
        ScanCommand.RaiseCanExecuteChanged();
        try
        {
            alert.DefenderResult = await _defender.ScanFileAsync(alert.Assessment.FullPath, CancellationToken.None);
        }
        finally
        {
            alert.IsScanning = false;
            ScanCommand.RaiseCanExecuteChanged();
        }
    }

    private void Later()
    {
        if (Current is not { } alert)
            return;

        _history.Add(alert.FileName, DownloadHistoryOutcome.DecideLater);
        Dequeue();
    }

    private void Dequeue()
    {
        if (_queue.Count > 0)
            _queue.RemoveAt(0);
        RaiseQueueChanged();
    }

    private void RaiseQueueChanged()
    {
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(HasAlert));
        OnPropertyChanged(nameof(CounterText));
        TrustCommand.RaiseCanExecuteChanged();
        DeleteCommand.RaiseCanExecuteChanged();
        ScanCommand.RaiseCanExecuteChanged();
        LaterCommand.RaiseCanExecuteChanged();
    }

    private void OnModeChanged(object? sender, EventArgs e)
    {
        foreach (var alert in _queue)
            alert.RefreshTexts();
        OnPropertyChanged(nameof(Texts));
    }
}
