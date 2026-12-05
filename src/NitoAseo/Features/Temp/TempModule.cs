using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NitoAseo.Core.Dialogs;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Modules;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Programs;
using NitoAseo.Features.Temp.Texts;

namespace NitoAseo.Features.Temp;

/// <summary>
/// Módulo "Temporales". Trabaja SOLO bajo demanda: al abrir la sección por primera vez o al pulsar
/// «Analizar temporales». Sin vigilantes, sin temporizadores. El análisis y la limpieza van en un hilo
/// del pool (la ventana nunca se congela) y se cancelan si cambias de sección.
/// </summary>
public sealed class TempModule : ObservableObject, IAppModule
{
    /// <summary>Filas que se muestran (las más pesadas). El total sí cuenta todo.</summary>
    private const int MaxRows = 200;

    /// <summary>La limpieza rápida conserva lo modificado en las últimas 24 h.</summary>
    private static readonly TimeSpan QuickKeepWindow = TimeSpan.FromHours(24);

    private readonly TempScanner _scanner;
    private readonly TempCleaner _cleaner;
    private readonly IDialogService _dialogs;
    private readonly ExplanationService _explanations;
    private readonly Func<ITempTexts> _textsAccessor;

    private TempScanResult? _lastScan;
    private CancellationTokenSource? _cts;
    private bool _loaded;
    private bool _isBusy;
    private bool _isGuideVisible = true;
    private Func<ITempTexts, string> _status;
    private Func<ITempTexts, string>? _notice;
    private NoticeKind _noticeKind;
    private int _selectedCount;
    private long _selectedBytes;

    public TempModule(TempScanner scanner, TempCleaner cleaner, IDialogService dialogs, ExplanationService explanations)
    {
        _scanner = scanner;
        _cleaner = cleaner;
        _dialogs = dialogs;
        _explanations = explanations;
        _textsAccessor = () => Texts;
        _status = t => t.NotScanned;
        _explanations.ModeChanged += OnModeChanged;

        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync, () => !IsBusy);
        QuickCleanCommand = new AsyncRelayCommand(QuickCleanAsync, () => !IsBusy && TotalBytes > 0);
        CleanSelectedCommand = new AsyncRelayCommand(CleanSelectedAsync, () => !IsBusy && SelectedCount > 0);
        CancelCommand = new RelayCommand(() => _cts?.Cancel(), () => IsBusy);
        SelectAllCommand = new RelayCommand(() => SetAll(true), () => !IsBusy && Entries.Count > 0);
        ClearSelectionCommand = new RelayCommand(() => SetAll(false), () => SelectedCount > 0);
        DismissNoticeCommand = new RelayCommand(() => SetNotice(NoticeKind.Info, null));
        ToggleGuideCommand = new RelayCommand(() => IsGuideVisible = !IsGuideVisible);
    }

    // ── IAppModule ──
    public string Id => "temp";

    public string Title => "Temporales";

    public override string ToString() => Title;

    public string Description => "Mide los archivos temporales y libera espacio de forma segura.";

    public bool IsAvailable => true;

    public bool IsActive { get; private set; }

    public void Activate()
    {
        IsActive = true;
        if (!_loaded && !IsBusy)
            AnalyzeCommand.Execute(null);
    }

    public void Deactivate()
    {
        IsActive = false;
        _cts?.Cancel();
    }

    public void Dispose()
    {
        _explanations.ModeChanged -= OnModeChanged;
        _cts?.Cancel();
        _cts?.Dispose();
        Entries.Clear();
    }

    // ── Para la vista ──
    public ITempTexts Texts => _explanations.Pick<ITempTexts>(CalmTempTexts.Instance, TechnicalTempTexts.Instance);

    public ObservableCollection<TempRootViewModel> Roots { get; } = new();

    public ObservableCollection<TempEntryViewModel> Entries { get; } = new();

    public AsyncRelayCommand AnalyzeCommand { get; }

    public AsyncRelayCommand QuickCleanCommand { get; }

    public AsyncRelayCommand CleanSelectedCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand SelectAllCommand { get; }

    public RelayCommand ClearSelectionCommand { get; }

    public RelayCommand DismissNoticeCommand { get; }

    public RelayCommand ToggleGuideCommand { get; }

    public long TotalBytes => _lastScan?.TotalBytes ?? 0;

    public string TotalText => _lastScan is null ? "—" : SizeText.Format(TotalBytes);

    public string StatusText => _status(Texts);

    public string? NoticeText => _notice?.Invoke(Texts);

    public bool HasNotice => _notice is not null;

    public NoticeKind NoticeKind
    {
        get => _noticeKind;
        private set => SetProperty(ref _noticeKind, value);
    }

    public bool IsGuideVisible
    {
        get => _isGuideVisible;
        set => SetProperty(ref _isGuideVisible, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value))
                return;

            AnalyzeCommand.RaiseCanExecuteChanged();
            QuickCleanCommand.RaiseCanExecuteChanged();
            CleanSelectedCommand.RaiseCanExecuteChanged();
            CancelCommand.RaiseCanExecuteChanged();
            SelectAllCommand.RaiseCanExecuteChanged();
        }
    }

    public int SelectedCount
    {
        get => _selectedCount;
        private set
        {
            if (!SetProperty(ref _selectedCount, value))
                return;

            CleanSelectedCommand.RaiseCanExecuteChanged();
            ClearSelectionCommand.RaiseCanExecuteChanged();
        }
    }

    public string SelectedText => SizeText.Format(_selectedBytes);

    // ── Análisis ──
    private async Task AnalyzeAsync()
    {
        _loaded = true;
        var ct = BeginWork();
        SetNotice(NoticeKind.Info, null);
        var progress = new Progress<TempRootKind>(kind => SetStatus(t => t.Scanning(kind)));
        try
        {
            var roots = TempLocations.All();
            var result = await Task.Run(() => _scanner.Scan(roots, progress, ct), ct);
            ApplyScan(result);
        }
        catch (OperationCanceledException)
        {
            _loaded = _lastScan is not null; // Si se cortó el primero, se vuelve a intentar al abrir.
            SetStatus(t => t.ScanCancelled);
        }
        catch (Exception ex)
        {
            SetStatus(t => t.ScanFailed(ex.Message));
            SetNotice(NoticeKind.Error, t => t.ScanFailed(ex.Message));
        }
        finally
        {
            EndWork();
        }
    }

    private void ApplyScan(TempScanResult result)
    {
        _lastScan = result;
        var now = DateTime.UtcNow;

        Roots.Clear();
        foreach (var root in result.Roots)
            Roots.Add(new TempRootViewModel(root, _textsAccessor));

        Entries.Clear();
        foreach (var entry in result.Entries.Take(MaxRows))
            Entries.Add(new TempEntryViewModel(entry, now, _textsAccessor, RecountSelection));

        RecountSelection();
        int shown = Entries.Count;
        SetStatus(t => t.ScanSummary(result, shown));
        OnPropertyChanged(nameof(TotalBytes));
        OnPropertyChanged(nameof(TotalText));
        QuickCleanCommand.RaiseCanExecuteChanged();
        SelectAllCommand.RaiseCanExecuteChanged();
    }

    // ── Limpieza ──
    private Task QuickCleanAsync()
    {
        if (_lastScan is null)
            return Task.CompletedTask;

        if (!_dialogs.Confirm(Texts.ConfirmTitle, Texts.ConfirmQuick(TotalBytes)))
            return Task.CompletedTask;

        return CleanAsync(_lastScan.Entries, DateTime.UtcNow - QuickKeepWindow);
    }

    private Task CleanSelectedAsync()
    {
        var targets = Entries.Where(e => e.IsSelected).Select(e => e.Entry).ToList();
        if (targets.Count == 0)
            return Task.CompletedTask;

        if (!_dialogs.Confirm(Texts.ConfirmTitle, Texts.ConfirmSelected(targets.Count, _selectedBytes), isWarning: true))
            return Task.CompletedTask;

        return CleanAsync(targets, keepNewerThanUtc: null);
    }

    private async Task CleanAsync(IReadOnlyList<TempEntry> targets, DateTime? keepNewerThanUtc)
    {
        var ct = BeginWork();
        var allowedRoots = (_lastScan?.Roots ?? Array.Empty<TempRootInfo>())
            .Where(r => r.Accessible).Select(r => r.Path).ToList();
        var progress = new Progress<int>(n => SetStatus(t => t.Cleaning(n)));
        SetStatus(t => t.Cleaning(0));

        TempCleanResult? result = null;
        try
        {
            result = await Task.Run(() => _cleaner.Clean(targets, allowedRoots, keepNewerThanUtc, progress, ct));
        }
        catch (Exception ex)
        {
            SetNotice(NoticeKind.Error, t => t.ScanFailed(ex.Message));
        }
        finally
        {
            EndWork();
        }

        if (result is null)
            return;

        var kind = result.FreedBytes > 0 ? NoticeKind.Success : NoticeKind.Warning;
        if (result.SkippedFiles > 0 && kind == NoticeKind.Success)
            kind = NoticeKind.Info;
        SetNotice(kind, t => t.CleanResult(result));

        // Volvemos a medir para que lo que se ve coincida con el disco. El aviso se conserva.
        var notice = _notice;
        var noticeKind = NoticeKind;
        await AnalyzeAsync();
        SetNotice(noticeKind, notice);
    }

    // ── Utilidades ──
    private CancellationToken BeginWork()
    {
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        IsBusy = true;
        return _cts.Token;
    }

    private void EndWork() => IsBusy = false;

    private void SetAll(bool value)
    {
        foreach (var e in Entries)
            e.SetSelectedSilently(value);
        RecountSelection();
    }

    private void RecountSelection()
    {
        int count = 0;
        long bytes = 0;
        foreach (var e in Entries)
        {
            if (!e.IsSelected)
                continue;
            count++;
            bytes += e.Entry.SizeBytes;
        }

        _selectedBytes = bytes;
        SelectedCount = count;
        OnPropertyChanged(nameof(SelectedText));
        SelectAllCommand.RaiseCanExecuteChanged();
    }

    private void SetStatus(Func<ITempTexts, string> status)
    {
        _status = status;
        OnPropertyChanged(nameof(StatusText));
    }

    private void SetNotice(NoticeKind kind, Func<ITempTexts, string>? notice)
    {
        _notice = notice;
        NoticeKind = kind;
        OnPropertyChanged(nameof(NoticeText));
        OnPropertyChanged(nameof(HasNotice));
    }

    private void OnModeChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(Texts));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(NoticeText));
        foreach (var root in Roots)
            root.RefreshTexts();
        foreach (var entry in Entries)
            entry.RefreshTexts();
    }
}
