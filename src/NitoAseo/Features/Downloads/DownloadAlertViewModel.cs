using System;
using System.Linq;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Downloads.Texts;

namespace NitoAseo.Features.Downloads;

/// <summary>Una alerta (un archivo). Datos fijos; textos según el modo activo.</summary>
public sealed class DownloadAlertViewModel : ObservableObject
{
    // Orden en que se explican las señales: primero lo más grave.
    private static readonly DownloadSignals[] SignalOrder =
    {
        DownloadSignals.DoubleExtension,
        DownloadSignals.RightToLeftOverride,
        DownloadSignals.InvalidSignature,
        DownloadSignals.FakeExecutable,
        DownloadSignals.Executable,
        DownloadSignals.Script,
        DownloadSignals.Unsigned,
        DownloadSignals.ValidSignature,
        DownloadSignals.FromInternet,
    };

    private readonly Func<IDownloadTexts> _texts;
    private DefenderResult? _defender;
    private bool _isScanning;
    private DownloadHistoryOutcome? _feedback;

    public DownloadAlertViewModel(DownloadAssessment assessment, Func<IDownloadTexts> texts)
    {
        Assessment = assessment;
        _texts = texts;
    }

    public DownloadAssessment Assessment { get; }

    public string FileName => Assessment.FileName;

    public bool IsHighRisk => Assessment.IsHighRisk;

    public string Header => _texts().AlertHeader(IsHighRisk);

    public string ReasonsText
    {
        get
        {
            var texts = _texts();
            return string.Join("\n", SignalOrder
                .Where(Assessment.Has)
                .Select(s => "• " + texts.Signal(s, Assessment)));
        }
    }

    public string OriginText => _texts().Origin(Assessment);

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (SetProperty(ref _isScanning, value))
                RaiseDefender();
        }
    }

    public DefenderResult? DefenderResult
    {
        get => _defender;
        set
        {
            _defender = value;
            RaiseDefender();
        }
    }

    public string? DefenderText => _isScanning ? _texts().DefenderRunning : _defender is null ? null : _texts().Defender(_defender);

    public bool HasDefenderText => _isScanning || _defender is not null;

    public bool ThreatFound => _defender?.Outcome == DefenderOutcome.ThreatFound;

    /// <summary>Mensaje si una acción no pudo completarse (p. ej. no se pudo borrar).</summary>
    public DownloadHistoryOutcome? Feedback
    {
        get => _feedback;
        set
        {
            _feedback = value;
            OnPropertyChanged(nameof(FeedbackText));
            OnPropertyChanged(nameof(HasFeedback));
        }
    }

    public string? FeedbackText => _feedback is { } f ? _texts().History(f) : null;

    public bool HasFeedback => _feedback is not null;

    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(ReasonsText));
        OnPropertyChanged(nameof(OriginText));
        OnPropertyChanged(nameof(DefenderText));
        OnPropertyChanged(nameof(FeedbackText));
    }

    private void RaiseDefender()
    {
        OnPropertyChanged(nameof(DefenderText));
        OnPropertyChanged(nameof(HasDefenderText));
        OnPropertyChanged(nameof(ThreatFound));
    }
}
