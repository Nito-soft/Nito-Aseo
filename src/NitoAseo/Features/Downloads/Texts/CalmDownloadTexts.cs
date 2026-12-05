using System;

namespace NitoAseo.Features.Downloads.Texts;

/// <summary>Modo Tranquilo: claro, cercano y sin alarmar.</summary>
public sealed class CalmDownloadTexts : IDownloadTexts
{
    public static readonly CalmDownloadTexts Instance = new();

    private CalmDownloadTexts()
    {
    }

    public string AlertHeader(bool highRisk) => highRisk ? "OJO CON ESTE ARCHIVO" : "ARCHIVO NUEVO PARA REVISAR";

    public string Question => "¿Sabes qué es este archivo? Si lo descargaste tú a propósito y sabes de dónde viene, seguramente esté bien.";

    public string Signal(DownloadSignals signal, DownloadAssessment a) => signal switch
    {
        DownloadSignals.DoubleExtension => "Su nombre engaña: parece un documento o una foto, pero en realidad es un programa. Es un truco muy usado para colar virus.",
        DownloadSignals.RightToLeftOverride => "Su nombre tiene una letra invisible que da la vuelta al final del nombre para disfrazar qué tipo de archivo es. Es una trampa conocida.",
        DownloadSignals.InvalidSignature => "Lleva un «sello de fábrica», pero está roto: el archivo pudo cambiarse después de crearlo.",
        DownloadSignals.FakeExecutable => "Tiene nombre de programa, pero por dentro no lo es. No funcionará como programa: puede ser un archivo dañado o un intento de engaño.",
        DownloadSignals.Executable => "Es un programa: si lo abres, podrá hacer cambios en tu PC. Es normal si acabas de bajar un instalador que buscabas.",
        DownloadSignals.Script => "Es un archivo de instrucciones: al abrirlo, da órdenes directamente a tu PC. Los archivos del día a día casi nunca son así.",
        DownloadSignals.Unsigned => "No lleva el «sello» que demuestra quién lo hizo. Muchos programas pequeños tampoco lo llevan, pero conviene fijarse.",
        DownloadSignals.ValidSignature => "Buena señal: lleva un sello válido de su fabricante (aunque eso no es una garantía total).",
        DownloadSignals.FromInternet => "Viene de internet.",
        _ => string.Empty,
    };

    public string Origin(DownloadAssessment a)
        => Uri.TryCreate(a.HostUrl, UriKind.Absolute, out var uri) ? $"Descargado de: {uri.Host}" : "No se sabe de qué web viene.";

    public string DefenderRunning => "Windows Defender lo está revisando… (puede tardar unos segundos)";

    public string Defender(DefenderResult r) => r.Outcome switch
    {
        DefenderOutcome.Clean => "Windows Defender lo revisó y no encontró nada malo.",
        DefenderOutcome.ThreatFound => "¡Cuidado! Windows Defender encontró algo peligroso. Lo más seguro es borrarlo.",
        DefenderOutcome.NotAvailable => "Windows Defender no está disponible en este PC (quizá usas otro antivirus). Puedes revisarlo con tu antivirus.",
        _ => "No se pudo terminar la revisión. Si tienes otro antivirus, puede que Defender esté apagado; revísalo con ese antivirus.",
    };

    public string Disclaimer => "Nito-Aseo es un detector preventivo ligero: te avisa de cosas que conviene mirar, pero no sustituye a un antivirus.";

    public string History(DownloadHistoryOutcome o) => o switch
    {
        DownloadHistoryOutcome.Alerted => "Te avisé",
        DownloadHistoryOutcome.AlreadyTrusted => "Ya lo habías marcado como normal: sin aviso",
        DownloadHistoryOutcome.MarkedNormal => "Lo marcaste como normal",
        DownloadHistoryOutcome.SentToRecycleBin => "Enviado a la Papelera",
        DownloadHistoryOutcome.DeleteFailed => "No se pudo borrar (quizá está abierto)",
        DownloadHistoryOutcome.AlreadyGone => "Ya no estaba en Descargas",
        DownloadHistoryOutcome.DecideLater => "Lo dejaste para después",
        _ => string.Empty,
    };

    public string GuideTitle => "¿Qué hace el vigilante de Descargas?";

    public string GuideBody =>
        "Mientras Nito-Aseo esté abierta, echa un vistazo a cada archivo nuevo que llega a tu carpeta Descargas. " +
        "Espera a que termine de bajarse y solo te avisa si es un programa o un archivo de instrucciones, que son los " +
        "que pueden hacer cambios en tu PC. Fotos, PDFs o música no dan avisos. Cuando cierras Nito-Aseo, deja de vigilar. " +
        "Es una ayuda preventiva y ligera: no sustituye a tu antivirus.";

    public string TrustedTitle => "Archivos que marcaste como normales";

    public string TrustedBody => "No volverán a dar aviso mientras sigan siendo exactamente el mismo archivo. Si te equivocaste, pulsa «Quitar» y volverá a avisarte.";

    public string Status(bool running, string? folder) => running
        ? $"Vigilando tu carpeta Descargas ({folder})."
        : "El vigilante está apagado.";
}
