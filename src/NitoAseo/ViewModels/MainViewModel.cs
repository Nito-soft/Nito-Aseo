using System;
using System.Collections.Generic;
using System.Linq;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Modules;
using NitoAseo.Core.Mvvm;
using NitoAseo.Core.Settings;
using NitoAseo.Core.Theming;
using NitoAseo.Features.Downloads;
using NitoAseo.Features.Help;
using NitoAseo.Features.Tutorial;
using NitoAseo.Features.Updates;

namespace NitoAseo.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private readonly InterfaceSizeService _interfaceSize;
    private readonly ISettingsService _settings;
    private IAppModule? _selectedModule;

    public MainViewModel(IThemeService theme, InterfaceSizeService interfaceSize, ISettingsService settings, ExplanationService explanations,
        ModuleHost modules, TutorialViewModel tutorial, DownloadAlertsViewModel downloadAlerts, UpdatesViewModel updates)
    {
        Updates = updates;
        DownloadAlerts = downloadAlerts;
        _theme = theme;
        _interfaceSize = interfaceSize;
        Explanations = explanations;
        _settings = settings;
        Modules = modules.Modules;
        Tutorial = tutorial;
        _selectedModule = Modules.Count > 0 ? Modules[0] : null;
        _selectedModule?.Activate();

        _theme.EffectiveThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeStatus));

        HelpChat = new HelpChatViewModel(new HelpEngine(), explanations, RunHelpAction);
        Tutorial.ShowModule = ShowModuleForTutorial;
    }

    /// <summary>Versión, actualizaciones, registro de errores y documentos legales.</summary>
    public UpdatesViewModel Updates { get; }

    /// <summary>Mini-chat de ayuda (panel lateral derecho, cerrado por defecto).</summary>
    public HelpChatViewModel HelpChat { get; }

    public IReadOnlyList<IAppModule> Modules { get; }

    public TutorialViewModel Tutorial { get; }

    /// <summary>Alertas del vigilante de Descargas (tarjeta flotante en la ventana).</summary>
    public DownloadAlertsViewModel DownloadAlerts { get; }

    /// <summary>Para enlazar textos generales: {Binding Explanations.App.AboutBody}.</summary>
    public ExplanationService Explanations { get; }

    /// <summary>Enlazado a los botones Tranquilo / Técnico. Cambia los textos al instante.</summary>
    public ExplanationMode ExplanationMode
    {
        get => Explanations.Mode;
        set
        {
            if (Explanations.Mode == value)
                return;

            Explanations.Mode = value;
            _settings.Current.ExplanationMode = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    public IAppModule? SelectedModule
    {
        get => _selectedModule;
        set
        {
            var previous = _selectedModule;
            if (!SetProperty(ref _selectedModule, value))
                return;

            // Solo el módulo visible está activo: el resto no gasta nada.
            previous?.Deactivate();
            value?.Activate();
        }
    }

    /// <summary>Enlazado a los botones Auto / Claro / Oscuro.</summary>
    public AppThemeMode ThemeMode
    {
        get => _theme.Mode;
        set
        {
            if (_theme.Mode == value)
                return;

            _theme.SetMode(value);
            _settings.Current.Theme = value;
            _settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ThemeStatus));
        }
    }

    /// <summary>Enlazado a «Tamaño del texto» (barra de estado e Inicio). Cambia al instante y se guarda.</summary>
    public InterfaceSize InterfaceSize
    {
        get => _settings.Current.InterfaceSize;
        set
        {
            if (_settings.Current.InterfaceSize == value)
                return;

            _interfaceSize.Apply(value);
            _settings.Current.InterfaceSize = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    public string ThemeStatus
    {
        get
        {
            string name = _theme.IsDark ? "Oscuro" : "Claro";
            return _theme.Mode == AppThemeMode.Auto ? $"Tema: {name} (según Windows)" : $"Tema: {name}";
        }
    }

    // Botones bajo las respuestas del chat: llevan directamente al sitio del que se habla.
    private void RunHelpAction(HelpAction action)
    {
        switch (action)
        {
            case HelpAction.OpenHome:
                SelectModule("home");
                break;
            case HelpAction.OpenPrograms:
                SelectModule("programs");
                break;
            case HelpAction.OpenDownloads:
                SelectModule("downloads");
                break;
            case HelpAction.OpenTemp:
                SelectModule("temp");
                break;
            case HelpAction.StartTutorial:
                HelpChat.IsOpen = false;
                Tutorial.Start();
                break;
        }
    }

    // El tutorial abre «Programas» para enseñar a desinstalar y luego deja todo como estaba.
    private IAppModule? _moduleBeforeTutorial;
    private bool _tutorialMovedModule;

    private void ShowModuleForTutorial(string? moduleId)
    {
        if (moduleId is not null)
        {
            if (!_tutorialMovedModule)
            {
                _moduleBeforeTutorial = SelectedModule;
                _tutorialMovedModule = true;
            }

            SelectModule(moduleId);
            return;
        }

        if (_tutorialMovedModule)
        {
            _tutorialMovedModule = false;
            SelectedModule = _moduleBeforeTutorial;
            _moduleBeforeTutorial = null;
        }
    }

    private void SelectModule(string id)
    {
        var module = Modules.FirstOrDefault(m => m.Id == id);
        if (module is not null)
            SelectedModule = module;
    }
}
