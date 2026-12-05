namespace NitoAseo.Features.Downloads.Texts;

public enum DownloadHistoryOutcome
{
    Alerted,
    AlreadyTrusted,
    MarkedNormal,
    SentToRecycleBin,
    DeleteFailed,
    AlreadyGone,
    DecideLater,
}

/// <summary>Textos del vigilante de Descargas. Mismo patrón que Programas: una interfaz, dos modos.</summary>
public interface IDownloadTexts
{
    string AlertHeader(bool highRisk);

    string Question { get; }

    string Signal(DownloadSignals signal, DownloadAssessment assessment);

    string Origin(DownloadAssessment assessment);

    string DefenderRunning { get; }

    string Defender(DefenderResult result);

    /// <summary>Siempre visible en la alerta: no somos un antivirus.</summary>
    string Disclaimer { get; }

    string History(DownloadHistoryOutcome outcome);

    string GuideTitle { get; }

    string GuideBody { get; }

    string TrustedTitle { get; }

    string TrustedBody { get; }

    string Status(bool running, string? folder);
}
