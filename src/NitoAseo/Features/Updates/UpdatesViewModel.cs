using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using NitoAseo.Core.Diagnostics;
using NitoAseo.Core.Mvvm;
using NitoAseo.Core.Settings;

namespace NitoAseo.Features.Updates;

/// <summary>
/// «Versión y actualizaciones» en Inicio, el aviso de versión nueva en la barra de estado,
/// el registro de errores y los documentos legales.
/// </summary>
public sealed class UpdatesViewModel : ObservableObject
{
    private static readonly TimeSpan StartupCheckInterval = TimeSpan.FromHours(20);

    private readonly UpdateChecker _checker;
    private readonly ISettingsService _settings;
    private bool _isChecking;
    private bool _isUpdateAvailable;
    private string _statusText = "Pulsa «Buscar actualizaciones» para comprobar si hay una versión nueva.";
    private string? _downloadUrl;
    private string _availableText = string.Empty;

    public UpdatesViewModel(UpdateChecker checker, ISettingsService settings)
    {
        _checker = checker;
        _settings = settings;

        CheckCommand = new AsyncRelayCommand(() => CheckAsync(quiet: false), () => !IsChecking);
        DownloadCommand = new RelayCommand(() => Open(_downloadUrl ?? UpdateChecker.ReleasesPage));
        OpenReleasesCommand = new RelayCommand(() => Open(UpdateChecker.ReleasesPage));
        OpenLogFolderCommand = new RelayCommand(OpenLogFolder);
        OpenLegalCommand = new RelayCommand<string>(OpenLegal);
    }

    public string VersionText => $"Versión {AppVersion.Current.ToDisplayString()}";

    public bool IsBeta => AppVersion.Current.IsPreRelease;

    public AsyncRelayCommand CheckCommand { get; }
    public RelayCommand DownloadCommand { get; }
    public RelayCommand OpenReleasesCommand { get; }
    public RelayCommand OpenLogFolderCommand { get; }
    public RelayCommand<string> OpenLegalCommand { get; }

    public bool IsChecking
    {
        get => _isChecking;
        private set
        {
            if (SetProperty(ref _isChecking, value))
                CheckCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsUpdateAvailable
    {
        get => _isUpdateAvailable;
        private set => SetProperty(ref _isUpdateAvailable, value);
    }

    /// <summary>Texto corto del aviso en la barra de estado: «Nueva versión 1.0.1».</summary>
    public string AvailableText
    {
        get => _availableText;
        private set => SetProperty(ref _availableText, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string ErrorLogPath => ErrorLog.FilePath;

    /// <summary>Comprobar al abrir la app (como mucho una vez al día). Se puede apagar.</summary>
    public bool CheckOnStartup
    {
        get => _settings.Current.CheckUpdatesOnStartup;
        set
        {
            if (_settings.Current.CheckUpdatesOnStartup == value)
                return;
            _settings.Current.CheckUpdatesOnStartup = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    /// <summary>Al arrancar: en silencio, solo si toca. Si falla, no molesta.</summary>
    public Task CheckOnStartupIfDueAsync()
    {
        if (!CheckOnStartup)
            return Task.CompletedTask;

        var last = _settings.Current.LastUpdateCheckUtc;
        if (last is { } l && DateTime.UtcNow - l < StartupCheckInterval)
            return Task.CompletedTask;

        return CheckAsync(quiet: true);
    }

    private async Task CheckAsync(bool quiet)
    {
        if (IsChecking)
            return;

        IsChecking = true;
        if (!quiet)
            StatusText = "Buscando…";

        try
        {
            var result = await _checker.CheckAsync(AppVersion.Current);

            // Cuenta como comprobación del día aunque el repo sea privado: así no se pregunta en cada arranque.
            if (result.Status is UpdateStatus.UpToDate or UpdateStatus.Available or UpdateStatus.NotReachable)
            {
                _settings.Current.LastUpdateCheckUtc = DateTime.UtcNow;
                _settings.Save();
            }

            switch (result.Status)
            {
                case UpdateStatus.Available:
                    _downloadUrl = result.PageUrl;
                    AvailableText = $"Nueva versión {result.Latest!.ToDisplayString()}";
                    IsUpdateAvailable = true;
                    StatusText = $"Hay una versión nueva: {result.Latest.ToDisplayString()}. Pulsa «Descargar» para bajar el instalador; tus ajustes se conservan.";
                    break;
                case UpdateStatus.UpToDate:
                    IsUpdateAvailable = false;
                    StatusText = "Tienes la versión más reciente.";
                    break;
                case UpdateStatus.NotReachable:
                    // Al arrancar no se dice nada: solo cuando lo pide la persona.
                    if (quiet)
                        break;
                    StatusText = "Las descargas son privadas, así que las consulto en tu navegador. " +
                                 "Si ves una versión más nueva que la tuya, descarga su instalador e instálalo encima.";
                    Open(UpdateChecker.ReleasesPage);
                    break;
                default:
                    if (!quiet)
                        StatusText = $"No pude comprobar las actualizaciones. ¿Hay conexión a Internet? ({result.Detail})";
                    break;
            }
        }
        finally
        {
            IsChecking = false;
        }
    }

    private static void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(ErrorLog.Folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        Open(ErrorLog.Folder);
    }

    private static void OpenLegal(string fileName)
    {
        // Solo nombres simples de la carpeta Legal (nada de rutas).
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return;

        Open(Path.Combine(AppContext.BaseDirectory, "Legal", fileName));
    }

    private static void Open(string target)
    {
        try
        {
            using var _ = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            ErrorLog.Write($"No se pudo abrir «{target}»", ex);
        }
    }
}
