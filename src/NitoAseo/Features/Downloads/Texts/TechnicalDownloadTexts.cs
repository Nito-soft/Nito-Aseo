namespace NitoAseo.Features.Downloads.Texts;

/// <summary>Modo Técnico: extensiones, intérpretes, Authenticode, Mark of the Web, códigos de MpCmdRun.</summary>
public sealed class TechnicalDownloadTexts : IDownloadTexts
{
    public static readonly TechnicalDownloadTexts Instance = new();

    private TechnicalDownloadTexts()
    {
    }

    public string AlertHeader(bool highRisk) => highRisk ? "ALERTA PREVENTIVA · RIESGO ALTO" : "ALERTA PREVENTIVA · DESCARGAS";

    public string Question => "¿Reconoces el origen y el propósito de este archivo?";

    public string Signal(DownloadSignals signal, DownloadAssessment a) => signal switch
    {
        DownloadSignals.DoubleExtension => $"Doble extensión en «{a.FileName}». Explorer oculta las extensiones conocidas por defecto, así que el sufijo {a.Extension} no se ve.",
        DownloadSignals.RightToLeftOverride => "Nombre con U+202E (RIGHT-TO-LEFT OVERRIDE): invierte la visualización del sufijo para falsear la extensión.",
        DownloadSignals.InvalidSignature => "WinVerifyTrust ≠ 0: firma Authenticode presente pero inválida (hash del PE alterado o cadena no confiable).",
        DownloadSignals.FakeExecutable => $"Extensión {a.Extension} sin cabecera PE: los 2 primeros bytes no son «MZ». No es un ejecutable de Windows real (archivo corrupto o extensión falseada).",
        DownloadSignals.Executable => $"Extensión {a.Extension}: binario ejecutable (PE/MSI). Se ejecuta con el token del usuario y puede crear persistencia (Run keys, tareas, servicios si se eleva).",
        DownloadSignals.Script => $"Extensión {a.Extension}: interpretado por {Interpreter(a.Extension)}. Ejecución directa de comandos; vector habitual de droppers.",
        DownloadSignals.Unsigned => "Sin firma Authenticode (TRUST_E_NOSIGNATURE).",
        DownloadSignals.ValidSignature => "Authenticode válido (WinVerifyTrust = 0; revocación no comprobada).",
        DownloadSignals.FromInternet => $"Mark of the Web: Zone.Identifier con ZoneId={a.ZoneId} (3 = Internet). SmartScreen y Office lo usan para aplicar restricciones.",
        _ => string.Empty,
    };

    public string Origin(DownloadAssessment a)
        => $"SHA-256 {a.Sha256[..16]}… · {a.SizeBytes:N0} bytes" + (a.HostUrl is null ? " · sin HostUrl en Zone.Identifier" : $" · HostUrl={a.HostUrl}");

    public string DefenderRunning => "MpCmdRun.exe -Scan -ScanType 3 -File … -DisableRemediation en curso…";

    public string Defender(DefenderResult r) => r.Outcome switch
    {
        DefenderOutcome.Clean => "MpCmdRun exit 0: sin amenazas detectadas por las firmas actuales.",
        DefenderOutcome.ThreatFound => "MpCmdRun exit 2: amenaza detectada. Remediación desactivada: el archivo sigue en disco hasta que decidas.",
        DefenderOutcome.NotAvailable => "MpCmdRun.exe no encontrado (ni en %ProgramData%\\Microsoft\\Windows Defender\\Platform ni en %ProgramFiles%\\Windows Defender).",
        _ => $"MpCmdRun falló (exit {r.ExitCode?.ToString() ?? "timeout"}). Con un AV de terceros activo, Defender queda deshabilitado o en modo pasivo (p. ej. 0x800106BA).",
    };

    public string Disclaimer => "Detector heurístico preventivo (extensión, Authenticode, MOTW). No emula, no analiza comportamiento ni usa firmas de malware: no sustituye a un antivirus con protección en tiempo real.";

    public string History(DownloadHistoryOutcome o) => o switch
    {
        DownloadHistoryOutcome.Alerted => "Alerta mostrada",
        DownloadHistoryOutcome.AlreadyTrusted => "SHA-256 en lista de confianza: alerta suprimida",
        DownloadHistoryOutcome.MarkedNormal => "SHA-256 añadido a trusted-downloads.json",
        DownloadHistoryOutcome.SentToRecycleBin => "FileSystem.DeleteFile → Papelera (recuperable)",
        DownloadHistoryOutcome.DeleteFailed => "Error de E/S al enviar a la Papelera (¿handle abierto?)",
        DownloadHistoryOutcome.AlreadyGone => "El archivo ya no existe en disco",
        DownloadHistoryOutcome.DecideLater => "Alerta descartada sin decisión",
        _ => string.Empty,
    };

    public string GuideTitle => "Vigilante de Descargas: funcionamiento";

    public string GuideBody =>
        "FileSystemWatcher (ReadDirectoryChangesW) sobre FOLDERID_Downloads, sin subcarpetas, solo mientras el proceso está vivo. " +
        "Ignora temporales de navegador (.crdownload, .part, .tmp…) y espera estabilidad: 2 s sin eventos, tamaño constante " +
        "entre dos comprobaciones y apertura con FileShare.Read sin IOException. El temporizador de estabilización solo existe " +
        "mientras hay archivos pendientes: cero CPU en reposo. Solo se evalúan extensiones ejecutables/script o nombres con doble " +
        "extensión/U+202E: SHA-256, WinVerifyTrust y Zone.Identifier. Análisis con Defender solo a petición.";

    public string TrustedTitle => "Lista de confianza (SHA-256)";

    public string TrustedBody => "Guardada en %LOCALAPPDATA%\\Nito-Aseo\\trusted-downloads.json. La clave es el hash: un solo byte distinto genera otro SHA-256 y vuelve a alertar. «Quitar» elimina la entrada.";

    public string Status(bool running, string? folder) => running
        ? $"FileSystemWatcher activo en {folder} (IncludeSubdirectories = false)."
        : "FileSystemWatcher detenido.";

    private static string Interpreter(string extension) => extension switch
    {
        ".bat" or ".cmd" => "cmd.exe",
        ".ps1" or ".psm1" => "powershell.exe",
        ".vbs" or ".vbe" or ".js" or ".jse" or ".wsf" or ".wsh" => "wscript.exe / cscript.exe (Windows Script Host)",
        ".hta" => "mshta.exe",
        ".reg" => "regedit.exe (importa claves al registro)",
        ".lnk" => "Explorer (acceso directo: puede lanzar cualquier comando con argumentos)",
        ".jar" => "javaw.exe",
        _ => "el intérprete asociado",
    };
}
