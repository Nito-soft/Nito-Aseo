namespace NitoAseo.Core.Explanations;

public interface IAppTexts
{
    string AboutTitle { get; }

    string AboutBody { get; }

    string HowToUninstallTitle { get; }

    string HowToUninstallBody { get; }

    string ModeHint { get; }
}

/// <summary>
/// Catálogos como objetos inmutables creados una sola vez (singletons): cambiar de modo
/// es cambiar una referencia. Sin archivos de recursos que cargar ni diccionarios que buscar.
/// </summary>
public static class AppTexts
{
    public static readonly IAppTexts Calm = new CalmAppTexts();

    public static readonly IAppTexts Technical = new TechnicalAppTexts();

    private sealed class CalmAppTexts : IAppTexts
    {
        public string AboutTitle => "¿Qué es Nito-Aseo?";

        public string AboutBody =>
            "Nito-Aseo es una ayudante de limpieza para tu PC. Te enseña qué programas tienes, " +
            "te explica cuáles conviene revisar y te ayuda a quitar lo que sobra. " +
            "Solo trabaja mientras la tienes abierta: cuando la cierras, no se queda nada encendido " +
            "ni gastando batería a escondidas.";

        public string HowToUninstallTitle => "¿Y si ya no la quiero?";

        public string HowToUninstallBody =>
            "Sin problema. Entra en «Programas»: Nito-Aseo aparece la primera, con la etiqueta «ESTA APP». " +
            "Márcala y pulsa «Desinstalar seleccionados». Se cerrará sola y, un momento después, " +
            "borrará sus archivos. No tienes que hacer nada más. " +
            "Si la instalaste con el instalador, también puedes quitarla desde Configuración de Windows › Aplicaciones, como cualquier programa.";

        public string ModeHint => "Modo Tranquilo: explicaciones sencillas, sin tecnicismos.";
    }

    private sealed class TechnicalAppTexts : IAppTexts
    {
        public string AboutTitle => "Nito-Aseo: detalles técnicos";

        public string AboutBody =>
            "Aplicación WPF (.NET) sin servicios, tareas programadas, claves Run ni procesos residentes. " +
            "No hay sondeo: el tema reacciona a WM_SETTINGCHANGE (\"ImmersiveColorSet\") y los módulos " +
            "solo leen datos en Activate() o al pulsar Actualizar. GC de estación de trabajo no concurrente. " +
            "Ajustes en %LOCALAPPDATA%\\Nito-Aseo\\settings.json (System.Text.Json con generador de código).";

        public string HowToUninstallTitle => "Auto-desinstalación";

        public string HowToUninstallBody =>
            "La versión portable no tiene clave en ...\\CurrentVersion\\Uninstall, así que «Programas» muestra una " +
            "entrada sintética con la carpeta del proceso actual. Al desinstalarla se escribe " +
            "%TEMP%\\NitoAseo-desinstalar-<PID>.cmd, se lanza con cmd.exe oculto y la app se cierra. " +
            "El script espera con tasklist a que termine el PID (máx. 60 s, para no chocar con el bloqueo " +
            "del .exe en ejecución), borra solo los archivos propios (NitoAseo.*, Assets\\Fonts\\OFL-ChakraPetch.txt, Legal\\*.txt por nombre), " +
            "quita la carpeta con rmdir SIN /s solo si quedó vacía y no es protegida, borra %LOCALAPPDATA%\\Nito-Aseo " +
            "y %TEMP%\\.net\\NitoAseo (DLL nativas extraídas por el .exe autocontenido) y se borra. " +
            "Nunca hay rmdir /s sobre la carpeta del .exe. Si hay .sln/.csproj en 6 niveles hacia arriba, solo se borran los ajustes. " +
            "Instalada con el instalador (Inno Setup, HKCU\\...\\Uninstall\\Nito-Aseo), se lanza su UninstallString (unins000.exe) y la app se cierra.";

        public string ModeHint => "Modo Técnico: rutas, claves de registro, APIs y códigos de salida.";
    }
}
