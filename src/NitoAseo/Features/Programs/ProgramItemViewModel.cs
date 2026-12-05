using System;
using System.Globalization;
using System.Linq;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Programs.Classification;
using NitoAseo.Features.Programs.Signatures;
using NitoAseo.Features.Programs.Texts;
using NitoAseo.Features.Programs.Uninstall;

namespace NitoAseo.Features.Programs;

/// <summary>
/// Una fila de la lista. Guarda DATOS (categoría, códigos de motivo, resultado),
/// y genera los textos al pedirlos con el catálogo del modo activo.
/// </summary>
public sealed class ProgramItemViewModel : ObservableObject
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    private readonly Func<IProgramTexts> _texts;
    private readonly Action _onCheckedChanged;
    private ClassificationResult _classification;
    private SignatureStatus _signature;
    private UninstallResult? _lastResult;
    private bool _isBusy;
    private bool _isChecked;

    public ProgramItemViewModel(InstalledProgram program, ClassificationResult classification,
        Func<IProgramTexts> texts, Action onCheckedChanged)
    {
        Program = program;
        _classification = classification;
        _texts = texts;
        _onCheckedChanged = onCheckedChanged;
    }

    public InstalledProgram Program { get; }

    public string Name => Program.DisplayName;

    /// <summary>Lo que leen los lectores de pantalla en la fila.</summary>
    public override string ToString() => Name;

    public string VersionText => string.IsNullOrEmpty(Program.Version) ? string.Empty : "v" + Program.Version;

    public string SubtitleText => $"{(string.IsNullOrEmpty(Program.Publisher) ? "Fabricante desconocido" : Program.Publisher)} · {_classification.Description}";

    public ProgramCategory Category => _classification.Category;

    public string CategoryLabel => Program.IsSelf ? "ESTA APP" : ProgramCategoryText.Label(Category);

    public string ReasonsText
    {
        get
        {
            var texts = _texts();
            return string.Join(" ", _classification.Reasons.Select(code => texts.Reason(code, Program)));
        }
    }

    public bool HasReasons => _classification.Reasons.Count > 0;

    public string SizeText => Program.EstimatedSizeKb is { } kb ? FormatSize(kb) : string.Empty;

    public string InstallDateText => Program.InstallDate is { } d ? d.ToString("dd/MM/yyyy", Spanish) : string.Empty;

    public string SignatureText => _texts().Signature(_signature);

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (SetProperty(ref _isChecked, value))
                _onCheckedChanged();
        }
    }

    /// <summary>Resultado de la última acción, en el idioma del modo activo.</summary>
    public string? Status => _isBusy ? "Desinstalando…" : _lastResult is null ? null : _texts().Outcome(_lastResult);

    public bool HasStatus => _isBusy || _lastResult is not null;

    public void Apply(ClassificationResult classification, SignatureStatus signature)
    {
        _classification = classification;
        _signature = signature;
        OnPropertyChanged(nameof(Category));
        OnPropertyChanged(nameof(CategoryLabel));
        OnPropertyChanged(nameof(HasReasons));
        OnPropertyChanged(nameof(SubtitleText));
        RefreshTexts();
    }

    public void MarkBusy()
    {
        _isBusy = true;
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(HasStatus));
    }

    public void SetResult(UninstallResult result)
    {
        _isBusy = false;
        _lastResult = result;
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(HasStatus));
    }

    /// <summary>Se llama al cambiar de modo: solo vuelve a pedir los textos, sin tocar los datos.</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(ReasonsText));
        OnPropertyChanged(nameof(SignatureText));
        OnPropertyChanged(nameof(Status));
    }

    private static string FormatSize(long kb) => kb switch
    {
        >= 1024 * 1024 => (kb / (1024d * 1024d)).ToString("0.0", Spanish) + " GB",
        >= 1024 => (kb / 1024d).ToString("0", Spanish) + " MB",
        _ => kb + " KB",
    };
}
