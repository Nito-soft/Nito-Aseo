using System.Collections.Generic;

namespace NitoAseo.Features.Help.Texts;

public sealed class TechnicalHelpTexts : IHelpTexts
{
    public static readonly TechnicalHelpTexts Instance = new();

    private TechnicalHelpTexts()
    {
    }

    public string Welcome =>
        "Ayuda de Nito-Aseo (motor local por palabras clave, sin red). Cubre: módulos, modo de explicación, " +
        "tema, tutorial, vigilante de Descargas, lista de confianza y auto-desinstalación.";

    public string ScopeNote => "Ámbito: solo el funcionamiento de Nito-Aseo. Respuestas locales, 0 peticiones de red.";

    public IReadOnlyList<string> Suggestions => HelpTextsShared.Suggestions;

    public string ActionLabel(HelpAction action) => HelpTextsShared.ActionLabel(action);

    public string Answer(HelpTopic topic) => topic switch
    {
        HelpTopic.Greeting =>
            "Hola. Pregunta por cualquier módulo o ajuste de Nito-Aseo (tema, modo, tutorial, Descargas, desinstalación).",

        HelpTopic.Thanks =>
            "De nada. Sigo disponible para dudas sobre la app.",

        HelpTopic.WhatIs =>
            "Nito-Aseo: app WPF (.NET 9) sin servicios, tareas programadas, claves Run ni procesos residentes. " +
            "Lee programas desde las claves Uninstall (HKLM 64/32 bits y HKCU), los clasifica por reglas " +
            "(firma Authenticode, ruta, patrones) y, mientras está abierta, inspecciona Descargas con un FileSystemWatcher.",

        HelpTopic.Sections =>
            "Módulos (barra lateral; solo el visible está activo):\n" +
            "• Inicio: ficha de la app y auto-desinstalación.\n" +
            "• Programas: lectura del registro, clasificación Esenciales/Usuario/Innecesarios/Sospechosos, desinstalación.\n" +
            "• Descargas: FileSystemWatcher + inspección (extensión, doble extensión, firma, MOTW) y alertas.\n" +
            "• Temporales: medición bajo demanda de %TEMP% y %WINDIR%\\Temp, limpieza con omisión de bloqueados.\n" +
            "• Registro: pendiente (PlannedModule, coste cero).\n" +
            "Cabecera: TEMA, EXPLICACIONES, Repetir tutorial y Ayuda (este panel).",

        HelpTopic.Programs =>
            "Programas: lee ...\\CurrentVersion\\Uninstall (HKLM vistas 64 y 32 bits + HKCU) solo en Activate() o con " +
            "«Actualizar». Verifica firma con WinVerifyTrust (sin revocación online). Reglas: riesgo ≥3 → Sospechoso; " +
            "luego Esencial (sistema/drivers/runtimes); luego Innecesario (huérfanos, bloatware); resto Usuario.",

        HelpTopic.UninstallProgram =>
            "Marca filas y pulsa «Desinstalar seleccionados». MSI → msiexec /X{GUID}; resto → UninstallString con " +
            "UseShellExecute (UAC). Códigos interpretados: 0, 1602/1223 (cancelado), 3010/1641 (reinicio), " +
            "1618 (otra instalación en curso), 1605 (ya no existe). Tras salir se relee la clave para confirmar.",

        HelpTopic.UninstallSelf =>
            "Programas → fila «ESTA APP» → «Desinstalar seleccionados». Se genera %TEMP%\\NitoAseo-desinstalar-<PID>.cmd, " +
            "la app se cierra, el script espera al PID, borra solo NitoAseo.* y Assets propios (la carpeta solo si queda vacía) " +
            "y %LOCALAPPDATA%\\Nito-Aseo. Salvaguardas: debe existir NitoAseo.exe y no haber .sln/.csproj en 6 niveles " +
            "(si los hay, solo se borran los ajustes).",

        HelpTopic.Downloads =>
            "Vigilante: FileSystemWatcher sobre la carpeta Descargas (SHGetKnownFolderPath), solo nivel superior, " +
            "ignora .crdownload/.part/.tmp. Un archivo se inspecciona al estar estable (2 s sin cambios, mismo tamaño, " +
            "abrible con FileShare.Read). Señales: ejecutable/script, doble extensión, RLO, firma, Zone.Identifier. " +
            "Se desactiva con la casilla del módulo Descargas.",

        HelpTopic.SlowPc =>
            "Alcance de la app ante lentitud: liberar disco en Temporales (%TEMP%, %WINDIR%\\Temp) y quitar software " +
            "innecesario en Programas (entradas Uninstall clasificadas como Innecesario/Sospechoso). No diagnostica CPU, RAM, " +
            "drivers ni arranque; para eso, Administrador de tareas → Rendimiento / Aplicaciones de arranque.",

        HelpTopic.TempFiles =>
            "Temporales: enumera %TEMP% y %WINDIR%\\Temp en un hilo del pool (sin seguir reparse points). " +
            "Limpieza rápida = todo lo accesible con LastWriteTime > 24 h; selección = entradas marcadas. " +
            "IOException/UnauthorizedAccessException → omitido. Liberado = suma de bytes realmente eliminados. " +
            "%WINDIR%\\Temp requiere elevación (la app corre asInvoker).",

        HelpTopic.MarkNormal =>
            "«Es normal para mí» guarda el SHA-256 del archivo en %LOCALAPPDATA%\\Nito-Aseo\\trusted-downloads.json. " +
            "Coincidencia por hash: si el contenido cambia, vuelve a avisar. Revertir: módulo Descargas → lista de " +
            "archivos marcados → «Quitar».",

        HelpTopic.QuickScan =>
            "«Análisis rápido» ejecuta MpCmdRun.exe -Scan -ScanType 3 -File <ruta> -DisableRemediation. " +
            "Salida 0 = limpio, 2 = amenaza. Si Defender está desactivado por otro antivirus, se informa del código " +
            "sin tratarlo como amenaza.",

        HelpTopic.Antivirus =>
            "No es un antivirus: no hay firmas de malware, ni protección en tiempo real fuera de la sesión, ni cuarentena. " +
            "Es una capa preventiva de heurísticas simples + Defender bajo demanda. Mantén tu antivirus activo.",

        HelpTopic.ExplanationMode =>
            "Cabecera → EXPLICACIONES → Tranquilo/Técnico. ExplanationService emite ModeChanged y cada vista vuelve a " +
            "pedir sus textos (sin recargar datos). Se persiste en settings.json (ExplanationMode). Este chat también se re-renderiza.",

        HelpTopic.Theme =>
            "Cabecera → TEMA → Auto/Claro/Oscuro. Se intercambia el diccionario de colores (DynamicResource). " +
            "Auto lee AppsUseLightTheme y reacciona a WM_SETTINGCHANGE \"ImmersiveColorSet\" (sin sondeo). " +
            "Persistido en settings.json (Theme).",

        HelpTopic.TextSize =>
            "Barra de estado → TEXTO (o Inicio) → Normal (lectura 15 px) / Grande (+20 %). Se intercambia " +
            "Themes/Sizes.*.xaml (MergedDictionaries[1], DynamicResource): sin ScaleTransform, bordes de 1 px intactos. " +
            "La ventana se ajusta a SystemParameters.WorkArea. Persistido en settings.json (InterfaceSize). " +
            "Fuentes: Segoe UI (lectura), Chakra Petch OFL (títulos/etiquetas), Consolas (cifras).",

        HelpTopic.Tutorial =>
            "«Repetir tutorial» (cabecera) reabre la superposición. Se cierra con Saltar o Esc; " +
            "TutorialCompleted en settings.json evita que se abra solo en el siguiente arranque.",

        HelpTopic.Resources =>
            "Sin procesos residentes ni temporizadores fijos. GC de estación de trabajo no concurrente, TieredPGO, " +
            "ReadyToRun en Release. Este chat: búsqueda por raíces sobre unas decenas de reglas en memoria " +
            "(microsegundos), historial limitado a 60 mensajes, panel colapsado cuando no se usa.",

        HelpTopic.Privacy =>
            "Sin telemetría ni peticiones de red. Datos locales: %LOCALAPPDATA%\\Nito-Aseo\\settings.json y " +
            "trusted-downloads.json. El historial del chat vive solo en memoria y se pierde al cerrar.",

        HelpTopic.Registry =>
            "Módulo Registro: aún es un PlannedModule (sin lógica). Activate()/Deactivate() vacíos, coste cero.",

        HelpTopic.OutOfScope =>
            "Fuera de ámbito: este asistente solo cubre el funcionamiento de Nito-Aseo y no diagnostica hardware, " +
            "Windows ni otros temas. Para eso, consulta a alguien de confianza o a una inteligencia artificial de confianza. " +
            "Si tienes dudas sobre la app, pregunta sin problema.",

        _ =>
            "Sin coincidencias. Ámbito limitado a Nito-Aseo. Ejemplos: «modo técnico», «tema oscuro», «repetir tutorial», " +
            "«marcar archivo como normal», «desinstalar Nito-Aseo». Para otros temas, consulta a alguien de confianza " +
            "o a una inteligencia artificial de confianza.",
    };
}
