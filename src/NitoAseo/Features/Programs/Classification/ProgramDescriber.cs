namespace NitoAseo.Features.Programs.Classification;

/// <summary>Da una descripción corta de "qué es" a partir del nombre. Sin conexión a internet.</summary>
internal static class ProgramDescriber
{
    private static readonly (string[] Keywords, string Description)[] Rules =
    {
        (new[] { "chrome", "firefox", "opera", "brave", "vivaldi", "edge" }, "Navegador web"),
        (new[] { "steam", "epic games", "gog galaxy", "ubisoft", "ea app", "battle.net", "riot", "rockstar" }, "Lanzador de juegos"),
        (new[] { "visual studio", "vs code", "git version", "github", "python", "node.js", "jdk", "java", "android studio", "unity hub", "unity 20", "arduino", "intellij", "pycharm" }, "Herramienta de desarrollo"),
        (new[] { "discord", "zoom", "teams", "whatsapp", "telegram", "skype", "slack" }, "Comunicación"),
        (new[] { "vlc", "spotify", "obs", "davinci", "audacity", "codec", "media player", "itunes", "gimp", "krita", "blender" }, "Multimedia y creación"),
        (new[] { "office", "microsoft word", "excel", "powerpoint", "libreoffice", "wps", "acrobat", "pdf" }, "Ofimática y documentos"),
        (new[] { "7-zip", "winrar", "peazip", "bandizip" }, "Compresión de archivos"),
        (new[] { "antivirus", "defender", "malwarebytes", "kaspersky", "avast", "avg", "eset", "bitdefender", "norton" }, "Seguridad"),
        (new[] { "onedrive", "dropbox", "google drive", "icloud", "megasync" }, "Almacenamiento en la nube"),
        (new[] { "vpn" }, "VPN / red privada"),
    };

    public static string Describe(InstalledProgram program, ProgramCategory category)
    {
        if (category == ProgramCategory.Essential)
            return "Controlador o componente del sistema";

        foreach (var (keywords, description) in Rules)
        {
            if (KnownPatterns.ContainsAny(program.DisplayName, keywords))
                return description;
        }

        return "Aplicación";
    }
}
