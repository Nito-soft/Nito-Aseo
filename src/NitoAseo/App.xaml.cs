using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using NitoAseo.Core.Diagnostics;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Modules;
using NitoAseo.Features.Programs;
using NitoAseo.Features.Programs.Classification;
using NitoAseo.Features.Programs.Self;
using NitoAseo.Features.Programs.Signatures;
using NitoAseo.Features.Programs.Uninstall;
using NitoAseo.Views.Dialogs;
using NitoAseo.Core.Settings;
using NitoAseo.Core.Theming;
using NitoAseo.Features.Downloads;
using NitoAseo.Features.Downloads.Texts;
using NitoAseo.Features.Temp;
using NitoAseo.Features.Tutorial;
using NitoAseo.Features.Updates;
using NitoAseo.ViewModels;
using NitoAseo.Views;

namespace NitoAseo;

/// <summary>
/// Raíz de composición: aquí se crean y conectan todos los servicios "a mano".
/// Sin contenedor de inyección de dependencias (menos ensamblados, arranque más rápido).
/// </summary>
public partial class App : Application
{
    private ModuleHost? _modules;
    private DownloadsGuard? _downloadsGuard;
    private DownloadAlertsViewModel? _downloadAlerts;

    private bool _mainShown;
    private bool _showingError;

    protected override void OnStartup(StartupEventArgs e)
    {
        // 0. Registro local de errores: lo primero, para no perder ningún fallo.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                ErrorLog.Write("Error no controlado", ex);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ErrorLog.Write("Tarea en segundo plano", args.Exception);
            args.SetObserved();
        };

        base.OnStartup(e);

        // 1. Ajustes (una lectura de un JSON pequeño)
        var settings = new JsonSettingsService(JsonSettingsService.DefaultPath());
        settings.Load();

        // Migración: con la tipografía nueva, «Normal» ya lee a 15 px. Quien venía de la escala
        // anterior (Grande = ventana entera ampliada) vuelve a Normal para no quedar enorme.
        if (settings.Current.SchemaVersion < AppSettings.CurrentSchemaVersion)
        {
            settings.Current.InterfaceSize = InterfaceSize.Normal;
            settings.Current.SchemaVersion = AppSettings.CurrentSchemaVersion;
            settings.Save();
        }

        // 2. Tema y tamaño de texto: se aplican ANTES de crear la ventana para que no parpadee.
        var theme = new ThemeService(this);
        theme.SetMode(settings.Current.Theme);
        var interfaceSize = new InterfaceSizeService(this);
        interfaceSize.Apply(settings.Current.InterfaceSize);

        // Bienvenida con el logo grande. Se muestra ya con el tema correcto y, en cuanto se ha
        // pintado, se prepara el resto de la app (así la bienvenida no se queda en blanco).
        var splash = new SplashWindow(SplashMinimum);
        var shownAt = Stopwatch.StartNew();
        splash.Show();
        Dispatcher.BeginInvoke(DispatcherPriority.Background,
            new Action(() => ContinueStartup(settings, theme, interfaceSize, splash, shownAt)));
    }

    // Tiempo mínimo de la bienvenida (si la app tarda más en prepararse, se espera solo lo necesario).
    private static readonly TimeSpan SplashMinimum = TimeSpan.FromMilliseconds(1300);

    private void ContinueStartup(JsonSettingsService settings, ThemeService theme, InterfaceSizeService interfaceSize,
        SplashWindow splash, Stopwatch shownAt)
    {
        // 3. Modo de explicación (Tranquilo / Técnico): un único servicio compartido.
        var explanations = new ExplanationService(settings.Current.ExplanationMode);

        // 4. Módulos. Cada uno se crea "dormido": no hace nada hasta que lo abres.
        var dialogs = new MessageBoxDialogService();
        var programsReader = new RegistryInstalledProgramsReader();

        _modules = new ModuleHost();
        _modules.Register(new PlannedModule("home", "Inicio",
            "Resumen de Nito-Aseo. Elige «Programas» a la izquierda para analizar lo que tienes instalado.", isAvailable: true));
        _modules.Register(new ProgramsModule(
            programsReader,
            new AuthenticodeVerifier(),
            new ProgramClassifier(),
            new ProgramUninstaller(programsReader, new OrphanEntryCleaner(programsReader)),
            new SelfUninstaller(),
            dialogs,
            explanations,
            requestShutdown: () => Shutdown()));
        // Vigilante de Descargas: vive mientras la app esté abierta (no solo en su página).
        _downloadsGuard = new DownloadsGuard(
            new DownloadsWatcher(),
            new DownloadInspector(new AuthenticodeVerifier(cacheResults: false)),
            new TrustedFilesStore(TrustedFilesStore.DefaultPath()));
        var downloadHistory = new DownloadHistory(
            () => explanations.Pick<IDownloadTexts>(CalmDownloadTexts.Instance, TechnicalDownloadTexts.Instance));
        _downloadAlerts = new DownloadAlertsViewModel(_downloadsGuard, new DefenderScanner(), explanations, downloadHistory);

        _modules.Register(new DownloadsModule(_downloadsGuard, downloadHistory, explanations, enabled =>
        {
            settings.Current.WatchDownloads = enabled;
            settings.Save();
        }));
        // Temporales: solo bajo demanda (al abrir la sección o pulsar Analizar).
        _modules.Register(new TempModule(new TempScanner(), new TempCleaner(), dialogs, explanations));
        _modules.Register(new PlannedModule("registry", "Registro",
            "Analizará entradas huérfanas del registro (por ejemplo, las que deja un desinstalador que ya no existe). Solo bajo demanda."));

        // 5. Tutorial: al cerrarlo (terminar o saltar) se recuerda que ya se vio.
        var tutorial = new TutorialViewModel(TutorialSteps.Default, () =>
        {
            if (settings.Current.TutorialCompleted)
                return;
            settings.Current.TutorialCompleted = true;
            settings.Save();
        });

        // 6. Actualizaciones (GitHub Releases): solo una petición, al arrancar si toca o al pulsar el botón.
        var updates = new UpdatesViewModel(new UpdateChecker(), settings);

        // 7. Ventana principal
        var viewModel = new MainViewModel(theme, interfaceSize, settings, explanations, _modules, tutorial, _downloadAlerts, updates);
        var window = new MainWindow(viewModel, theme);
        MainWindow = window;

        if (!settings.Current.TutorialCompleted)
        {
            void StartTutorialOnce(object? sender, EventArgs args)
            {
                window.ContentRendered -= StartTutorialOnce;
                tutorial.Start();
            }

            window.ContentRendered += StartTutorialOnce;
        }

        // La ventana principal aparece cuando la bienvenida ha cumplido su tiempo mínimo;
        // entonces la bienvenida se funde y se CIERRA (no queda oculta en memoria).
        void ShowMain()
        {
            window.Show();
            window.Activate();
            splash.FadeOutAndClose();
            _mainShown = true;

            if (settings.Current.WatchDownloads)
                _downloadsGuard!.TryStart();

            // Sin bloquear nada: si hay versión nueva aparece un aviso en la barra de estado.
            _ = updates.CheckOnStartupIfDueAsync();
        }

        var remaining = SplashMinimum - shownAt.Elapsed;
        if (remaining <= TimeSpan.Zero)
        {
            ShowMain();
            return;
        }

        var timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = remaining };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            ShowMain();
        };
        timer.Start();
    }

    /// <summary>
    /// Un fallo inesperado no cierra la app de golpe: se guarda en el registro y se avisa con calma.
    /// Si pasa antes de que la ventana esté lista, se cierra (no se queda la bienvenida colgada).
    /// </summary>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ErrorLog.Write("Error en la interfaz", e.Exception);
        e.Handled = true;

        if (_showingError)
            return;

        _showingError = true;
        try
        {
            string body = _mainShown
                ? "Algo salió mal, pero Nito-Aseo sigue funcionando."
                : "Nito-Aseo no pudo arrancar.";
            MessageBox.Show(
                body + "\n\nGuardé los detalles en:\n" + ErrorLog.FilePath +
                "\n\nSi se repite, envía ese archivo a quien te pasó la app. No contiene contraseñas; puede incluir rutas de carpetas.",
                "Nito-Aseo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _showingError = false;
        }

        if (!_mainShown)
            Shutdown(1);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _downloadsGuard?.Dispose();
        _downloadAlerts?.Dispose();
        _modules?.Dispose();
        base.OnExit(e);
    }
}
