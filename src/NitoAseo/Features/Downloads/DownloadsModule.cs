using System;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Modules;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Downloads.Texts;

namespace NitoAseo.Features.Downloads;

/// <summary>
/// Página "Descargas": encender/apagar el vigilante, historial de la sesión y lista de
/// archivos marcados como normales (revisable y reversible).
/// El vigilante NO depende de que esta página esté visible: funciona mientras la app esté abierta.
/// </summary>
public sealed class DownloadsModule : ObservableObject, IAppModule
{
    private readonly DownloadsGuard _guard;
    private readonly ExplanationService _explanations;
    private readonly Action<bool> _persistEnabled;
    private readonly Dispatcher _dispatcher;

    public DownloadsModule(DownloadsGuard guard, DownloadHistory history, ExplanationService explanations, Action<bool> persistEnabled)
    {
        _guard = guard;
        _explanations = explanations;
        _persistEnabled = persistEnabled;
        _dispatcher = Dispatcher.CurrentDispatcher;
        History = history;

        RemoveTrustedCommand = new RelayCommand<TrustedFile>(file => _guard.Trusted.Remove(file.Sha256));

        _guard.StateChanged += OnGuardStateChanged;
        _guard.Trusted.Changed += OnTrustedChanged;
        _explanations.ModeChanged += OnModeChanged;
    }

    // ── IAppModule ──
    public string Id => "downloads";

    public string Title => "Descargas";

    public override string ToString() => Title;

    public string Description => "Vigilante preventivo de la carpeta Descargas mientras Nito-Aseo está abierta.";

    public bool IsAvailable => true;

    public bool IsActive { get; private set; }

    public void Activate()
    {
        IsActive = true;
        ReloadTrusted(); // la lista de confianza solo se lee cuando abres la página
    }

    public void Deactivate() => IsActive = false;

    public void Dispose()
    {
        _guard.StateChanged -= OnGuardStateChanged;
        _guard.Trusted.Changed -= OnTrustedChanged;
        _explanations.ModeChanged -= OnModeChanged;
    }

    // ── Vista ──
    public IDownloadTexts Texts => _explanations.Pick<IDownloadTexts>(CalmDownloadTexts.Instance, TechnicalDownloadTexts.Instance);

    public DownloadHistory History { get; }

    public ObservableCollection<TrustedFile> TrustedFiles { get; } = new();

    public bool HasTrustedFiles => TrustedFiles.Count > 0;

    public RelayCommand<TrustedFile> RemoveTrustedCommand { get; }

    public bool IsWatching
    {
        get => _guard.IsRunning;
        set
        {
            if (value == _guard.IsRunning)
                return;

            if (value)
                _guard.TryStart();
            else
                _guard.Stop();

            _persistEnabled(_guard.IsRunning);
        }
    }

    public string StatusText => Texts.Status(_guard.IsRunning, _guard.Folder);

    private void ReloadTrusted()
    {
        TrustedFiles.Clear();
        foreach (var file in _guard.Trusted.All())
            TrustedFiles.Add(file);
        OnPropertyChanged(nameof(HasTrustedFiles));
    }

    private void OnGuardStateChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsWatching));
        OnPropertyChanged(nameof(StatusText));
    }

    private void OnTrustedChanged(object? sender, EventArgs e)
    {
        if (IsActive)
            _dispatcher.InvokeAsync(ReloadTrusted);
    }

    private void OnModeChanged(object? sender, EventArgs e)
    {
        History.RefreshTexts();
        OnPropertyChanged(nameof(Texts));
        OnPropertyChanged(nameof(StatusText));
    }
}
