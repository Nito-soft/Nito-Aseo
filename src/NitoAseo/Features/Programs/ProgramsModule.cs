using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Threading;
using NitoAseo.Core.Dialogs;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Modules;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Programs.Classification;
using NitoAseo.Features.Programs.Self;
using NitoAseo.Features.Programs.Signatures;
using NitoAseo.Features.Programs.Texts;
using NitoAseo.Features.Programs.Uninstall;

namespace NitoAseo.Features.Programs;

public enum ProgramFilter
{
    All,
    Essential,
    User,
    Junk,
    Suspicious,
}

public enum NoticeKind
{
    Info,
    Success,
    Warning,
    Error,
}

/// <summary>
/// Módulo "Programas": lee, clasifica y desinstala.
/// Bajo consumo: solo trabaja al abrir el módulo por primera vez o al pulsar Actualizar.
/// La lectura y la verificación de firmas van en un hilo del pool que se libera al terminar.
/// Los textos (motivos, avisos, guías) se generan al mostrarlos según el modo Tranquilo/Técnico:
/// cambiar de modo solo vuelve a pedir textos, nunca relee ni reclasifica.
/// </summary>
public sealed class ProgramsModule : ObservableObject, IAppModule
{
    private readonly IInstalledProgramsReader _reader;
    private readonly ISignatureVerifier _signatures;
    private readonly ProgramClassifier _classifier;
    private readonly IProgramUninstaller _uninstaller;
    private readonly SelfUninstaller _selfUninstaller;
    private readonly IDialogService _dialogs;
    private readonly ExplanationService _explanations;
    private readonly Action _requestShutdown;
    private readonly Func<IProgramTexts> _textsAccessor;

    private ObservableCollection<ProgramItemViewModel> _items = new();
    private ListCollectionView _view;
    private CancellationTokenSource? _scanCts;
    private bool _loaded;
    private bool _isActive;
    private bool _isBusy;
    private bool _isScanning;
    private ProgramFilter _filter = ProgramFilter.All;
    private string _searchText = string.Empty;
    private string _statusText = "Abriendo…";
    private Func<IProgramTexts, string>? _notice;
    private NoticeKind _noticeKind;
    private bool _isGuideVisible = true;
    private int _essentialCount, _userCount, _junkCount, _suspiciousCount, _selectedCount;

    public ProgramsModule(
        IInstalledProgramsReader reader,
        ISignatureVerifier signatures,
        ProgramClassifier classifier,
        IProgramUninstaller uninstaller,
        SelfUninstaller selfUninstaller,
        IDialogService dialogs,
        ExplanationService explanations,
        Action requestShutdown)
    {
        _reader = reader;
        _signatures = signatures;
        _classifier = classifier;
        _uninstaller = uninstaller;
        _selfUninstaller = selfUninstaller;
        _dialogs = dialogs;
        _explanations = explanations;
        _requestShutdown = requestShutdown;
        _textsAccessor = () => Texts;
        _view = CreateView(_items);
        _explanations.ModeChanged += OnExplanationModeChanged;

        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        UninstallCommand = new AsyncRelayCommand(UninstallSelectedAsync, () => !IsBusy && SelectedCount > 0);
        CancelCommand = new RelayCommand(() => _scanCts?.Cancel(), () => IsScanning);
        ClearSelectionCommand = new RelayCommand(ClearSelection, () => SelectedCount > 0);
        DismissNoticeCommand = new RelayCommand(() => SetNotice(NoticeKind.Info, null));
        ToggleGuideCommand = new RelayCommand(() => IsGuideVisible = !IsGuideVisible);
    }

    // ── IAppModule ──
    public string Id => "programs";

    public string Title => "Programas";

    public override string ToString() => Title;

    public string Description => "Lee los programas instalados, los clasifica y te ayuda a desinstalar lo que sobra.";

    public bool IsAvailable => true;

    public bool IsActive => _isActive;

    public void Activate()
    {
        _isActive = true;
        if (!_loaded && !IsBusy)
            RefreshCommand.Execute(null);
    }

    public void Deactivate()
    {
        _isActive = false;
        _scanCts?.Cancel(); // Si cambias de módulo a mitad de análisis, se para.
    }

    public void Dispose()
    {
        _explanations.ModeChanged -= OnExplanationModeChanged;
        _scanCts?.Cancel();
        _scanCts?.Dispose();
        _items.Clear();
    }

    // ── Estado para la vista ──
    public ICollectionView View => _view;

    public AsyncRelayCommand RefreshCommand { get; }

    public AsyncRelayCommand UninstallCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand ClearSelectionCommand { get; }

    public RelayCommand DismissNoticeCommand { get; }

    public RelayCommand ToggleGuideCommand { get; }

    /// <summary>Catálogo de textos del modo activo (Tranquilo o Técnico).</summary>
    public IProgramTexts Texts => _explanations.Pick<IProgramTexts>(CalmProgramTexts.Instance, TechnicalProgramTexts.Instance);

    /// <summary>Explicación de la categoría que estás viendo (cambia con el filtro y con el modo).</summary>
    public string GuideTitle => Texts.GuideTitle(_filter);

    public string GuideBody => Texts.GuideBody(_filter);

    public bool IsGuideVisible
    {
        get => _isGuideVisible;
        set => SetProperty(ref _isGuideVisible, value);
    }

    public ProgramFilter Filter
    {
        get => _filter;
        set
        {
            if (!SetProperty(ref _filter, value))
                return;

            ApplyFilter();
            OnPropertyChanged(nameof(GuideTitle));
            OnPropertyChanged(nameof(GuideBody));
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                ApplyFilter();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
                RaiseCommandStates();
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
                RaiseCommandStates();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>El aviso se guarda como "receta" y se redacta con el modo activo al mostrarlo.</summary>
    public string? NoticeText => _notice?.Invoke(Texts);

    public bool HasNotice => _notice is not null;

    public NoticeKind NoticeKind
    {
        get => _noticeKind;
        private set => SetProperty(ref _noticeKind, value);
    }

    public int TotalCount => _items.Count;

    public int EssentialCount { get => _essentialCount; private set => SetProperty(ref _essentialCount, value); }

    public int UserCount { get => _userCount; private set => SetProperty(ref _userCount, value); }

    public int JunkCount { get => _junkCount; private set => SetProperty(ref _junkCount, value); }

    public int SuspiciousCount { get => _suspiciousCount; private set => SetProperty(ref _suspiciousCount, value); }

    public int SelectedCount
    {
        get => _selectedCount;
        private set
        {
            if (SetProperty(ref _selectedCount, value))
                RaiseCommandStates();
        }
    }

    // ── Lectura y clasificación ──
    private async Task RefreshAsync()
    {
        _scanCts?.Cancel();
        _scanCts?.Dispose();
        var cts = new CancellationTokenSource();
        _scanCts = cts;
        var ct = cts.Token;

        IsBusy = true;
        IsScanning = true;
        SetNotice(NoticeKind.Info, null); // el aviso anterior ya no aplica a la lista nueva
        StatusText = "Leyendo programas instalados…";
        var watch = Stopwatch.StartNew();

        try
        {
            // Fase 1: registro (rápido). Se muestra ya, sin esperar a las firmas.
            var programs = await Task.Run(() => _reader.ReadAll(ct), ct);
            programs = WithSelf(programs);

            var items = new ObservableCollection<ProgramItemViewModel>(
                programs.Select(p => new ProgramItemViewModel(p, _classifier.Classify(p, SignatureStatus.NotChecked), _textsAccessor, UpdateSelectedCount)));
            ReplaceItems(items);
            long readMs = watch.ElapsedMilliseconds;

            // Fase 2: firmas digitales (más lenta). Cada fila se actualiza al terminar la suya.
            var pending = items.Where(i => !i.Program.IsSelf && i.Program.MainExecutable is not null).ToList();
            int done = 0;
            var progress = new Progress<(ProgramItemViewModel Item, ClassificationResult Result, SignatureStatus Signature)>(update =>
            {
                update.Item.Apply(update.Result, update.Signature);
                done++;
                StatusText = $"{items.Count} programas leídos en {readMs} ms · verificando firmas {done}/{pending.Count}…";
            });
            IProgress<(ProgramItemViewModel, ClassificationResult, SignatureStatus)> reporter = progress;

            StatusText = $"{items.Count} programas leídos en {readMs} ms · verificando firmas…";
            await Task.Run(() =>
            {
                foreach (var item in pending)
                {
                    ct.ThrowIfCancellationRequested();
                    var signature = _signatures.Verify(item.Program.MainExecutable);
                    reporter.Report((item, _classifier.Classify(item.Program, signature), signature));
                }
            }, ct);

            // Deja que se apliquen las últimas filas pendientes antes de recontar.
            await Dispatcher.Yield(DispatcherPriority.Background);
            ApplyFilter();
            UpdateCounts();
            _loaded = true;
            StatusText = $"{items.Count} programas · análisis completo en {watch.Elapsed.TotalSeconds:0.0} s";
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.Yield(DispatcherPriority.Background);
            ApplyFilter();
            UpdateCounts();
            StatusText = "Análisis detenido. Pulsa Actualizar para repetirlo.";
        }
        catch (Exception ex)
        {
            var message = ex.Message;
            SetNotice(NoticeKind.Error, t => t.ReadFailed(message));
            StatusText = "Error al leer.";
        }
        finally
        {
            if (ReferenceEquals(_scanCts, cts))
            {
                IsScanning = false;
                IsBusy = false;
            }
        }
    }

    private static IReadOnlyList<InstalledProgram> WithSelf(IReadOnlyList<InstalledProgram> programs)
    {
        var list = new List<InstalledProgram>(programs.Count + 1);
        bool found = false;
        foreach (var program in programs)
        {
            if (!found && SelfInfo.Matches(program))
            {
                list.Add(program with { IsSelf = true });
                found = true;
            }
            else
            {
                list.Add(program);
            }
        }

        if (!found)
            list.Add(SelfInfo.CreateEntry());

        return list;
    }

    // ── Desinstalación ──
    private async Task UninstallSelectedAsync()
    {
        var selected = _items.Where(i => i.IsChecked).ToList();
        if (selected.Count == 0)
            return;

        var self = selected.FirstOrDefault(i => i.Program.IsSelf);
        var others = selected.Where(i => !i.Program.IsSelf).ToList();
        bool anyEssential = others.Any(i => i.Category == ProgramCategory.Essential);

        // Los huérfanos sin desinstalador no abren nada: solo se quita su entrada (con copia .reg).
        // Se avisa aparte para que quede claro qué va a pasar con cada uno.
        var entryOnly = others.Where(i => ProgramUninstaller.IsEntryOnly(i.Program)).ToList();
        var names = others.Except(entryOnly).Select(i => i.Name).ToList();
        var entryOnlyNames = entryOnly.Select(i => i.Name).ToList();
        if (!_dialogs.Confirm("Desinstalar programas",
                Texts.ConfirmUninstall(names, entryOnlyNames, anyEssential, self is not null), anyEssential))
            return;

        IsBusy = true;
        SetNotice(NoticeKind.Info, null);
        var problems = new List<(string Name, UninstallResult Result)>();
        int removed = 0;

        try
        {
            for (int i = 0; i < others.Count; i++)
            {
                var item = others[i];
                item.MarkBusy();
                StatusText = $"Desinstalando {item.Name} ({i + 1}/{others.Count})…";

                UninstallResult result;
                try
                {
                    result = await _uninstaller.UninstallAsync(item.Program, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    result = new UninstallResult(UninstallOutcome.LaunchFailed, Detail: ex.Message);
                }

                item.SetResult(result);
                if (result.IsSuccess)
                {
                    removed++;
                    item.IsChecked = false;
                    if (result.IsGone)
                        _items.Remove(item);
                }
                else
                {
                    problems.Add((item.Name, result));
                }
            }

            UpdateCounts();
            ReportUninstallSummary(others.Count, removed, problems);
        }
        finally
        {
            IsBusy = false;
        }

        if (self is not null)
            UninstallSelf(self);
    }

    private void UninstallSelf(ProgramItemViewModel self)
    {
        // Caso 1: Nito-Aseo tiene instalador registrado → abrimos su desinstalador y cerramos la app
        // para que pueda borrar el .exe sin que esté bloqueado.
        if (self.Program.HasRegistryEntry)
        {
            var result = _uninstaller.LaunchOnly(self.Program);
            if (result.Outcome == UninstallOutcome.Launched)
                _requestShutdown();
            else
                SetNotice(NoticeKind.Warning, t => t.Outcome(result));
            return;
        }

        // Caso 2: versión portable → script que espera a que la app se cierre y luego borra.
        var plan = _selfUninstaller.CreatePlan();
        if (plan.Problem is { } problem
            && !_dialogs.Confirm("Desinstalar Nito-Aseo", Texts.SelfFolderWarning(problem, plan.SettingsFolder)))
            return;

        if (_selfUninstaller.TrySchedule(plan, out var error))
            _requestShutdown();
        else
            SetNotice(NoticeKind.Error, t => t.SelfScheduleFailed(error));
    }

    private void ReportUninstallSummary(int total, int removed, List<(string Name, UninstallResult Result)> problems)
    {
        if (total == 0)
            return;

        if (problems.Count == 0)
        {
            SetNotice(NoticeKind.Success, t => t.UninstallAllOk(removed));
            StatusText = "Listo.";
            return;
        }

        // La "receta" del aviso: se redacta de nuevo si cambias de modo mientras está visible.
        SetNotice(removed > 0 ? NoticeKind.Warning : NoticeKind.Info, t =>
            t.UninstallPartial(removed, total) + "\n" +
            string.Join("\n", problems.Select(p => $"• {p.Name}: {t.Outcome(p.Result)}")));
        StatusText = "Terminado. Pulsa Actualizar si cerraste algún desinstalador a mano.";
    }

    private void OnExplanationModeChanged(object? sender, EventArgs e)
    {
        // Sin recargar la lista: solo se vuelven a pedir los textos.
        foreach (var item in _items)
            item.RefreshTexts();

        OnPropertyChanged(nameof(Texts));
        OnPropertyChanged(nameof(GuideTitle));
        OnPropertyChanged(nameof(GuideBody));
        OnPropertyChanged(nameof(NoticeText));
    }

    // ── Utilidades ──
    private void ReplaceItems(ObservableCollection<ProgramItemViewModel> items)
    {
        _items = items;
        _view = CreateView(items);
        _view.Filter = FilterItem;
        OnPropertyChanged(nameof(HasNoResults));
        OnPropertyChanged(nameof(View));
        OnPropertyChanged(nameof(TotalCount));
        UpdateCounts();
        UpdateSelectedCount();
    }

    private ListCollectionView CreateView(ObservableCollection<ProgramItemViewModel> items)
        => new(items) { CustomSort = ItemComparer.Instance, Filter = FilterItem };

    private bool FilterItem(object obj)
    {
        if (obj is not ProgramItemViewModel item)
            return false;

        bool categoryOk = _filter switch
        {
            ProgramFilter.Essential => item.Category == ProgramCategory.Essential,
            ProgramFilter.User => item.Category == ProgramCategory.User,
            ProgramFilter.Junk => item.Category == ProgramCategory.Junk,
            ProgramFilter.Suspicious => item.Category == ProgramCategory.Suspicious,
            _ => true,
        };

        if (!categoryOk)
            return false;

        if (_searchText.Length == 0)
            return true;

        return item.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase)
            || (item.Program.Publisher?.Contains(_searchText, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private void UpdateCounts()
    {
        int essential = 0, user = 0, junk = 0, suspicious = 0;
        foreach (var item in _items)
        {
            switch (item.Category)
            {
                case ProgramCategory.Essential: essential++; break;
                case ProgramCategory.User: user++; break;
                case ProgramCategory.Junk: junk++; break;
                case ProgramCategory.Suspicious: suspicious++; break;
            }
        }

        EssentialCount = essential;
        UserCount = user;
        JunkCount = junk;
        SuspiciousCount = suspicious;
        OnPropertyChanged(nameof(TotalCount));
        UpdateSelectedCount();
    }

    private void UpdateSelectedCount() => SelectedCount = _items.Count(i => i.IsChecked);

    /// <summary>
    /// Aplica búsqueda y categoría. Las marcas de lo que deja de verse se QUITAN: así nunca se
    /// desinstala algo que no está a la vista (el botón solo cuenta lo que ves marcado).
    /// </summary>
    private void ApplyFilter()
    {
        _view.Refresh();
        foreach (var item in _items)
        {
            if (item.IsChecked && !FilterItem(item))
                item.IsChecked = false;
        }

        OnPropertyChanged(nameof(HasNoResults));
        OnPropertyChanged(nameof(NoResultsText));
    }

    /// <summary>Hay programas, pero el filtro actual no deja ver ninguno.</summary>
    public bool HasNoResults => _items.Count > 0 && _view.IsEmpty;

    public string NoResultsText => _searchText.Length > 0
        ? $"Sin resultados para «{_searchText}»."
        : "No hay programas en esta categoría.";

    private void ClearSelection()
    {
        foreach (var item in _items)
            item.IsChecked = false;
    }

    private void SetNotice(NoticeKind kind, Func<IProgramTexts, string>? notice)
    {
        NoticeKind = kind;
        _notice = notice;
        OnPropertyChanged(nameof(NoticeText));
        OnPropertyChanged(nameof(HasNotice));
    }

    private void RaiseCommandStates()
    {
        RefreshCommand.RaiseCanExecuteChanged();
        UninstallCommand.RaiseCanExecuteChanged();
        CancelCommand.RaiseCanExecuteChanged();
        ClearSelectionCommand.RaiseCanExecuteChanged();
    }

    /// <summary>Nito-Aseo primero; después sospechosos, innecesarios, usuario y esenciales; luego por nombre.</summary>
    private sealed class ItemComparer : IComparer
    {
        public static readonly ItemComparer Instance = new();

        public int Compare(object? x, object? y)
        {
            if (x is not ProgramItemViewModel a || y is not ProgramItemViewModel b)
                return 0;

            int self = b.Program.IsSelf.CompareTo(a.Program.IsSelf);
            if (self != 0)
                return self;

            int category = ProgramCategoryText.SortOrder(a.Category).CompareTo(ProgramCategoryText.SortOrder(b.Category));
            return category != 0 ? category : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        }
    }
}
