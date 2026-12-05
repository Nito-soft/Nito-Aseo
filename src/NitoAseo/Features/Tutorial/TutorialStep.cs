using System.Collections.Generic;

namespace NitoAseo.Features.Tutorial;

/// <param name="AnchorKey">
/// Elemento a resaltar (propiedad adjunta TutorialAnchor.Key en la vista).
/// Null = paso sin resaltado, tarjeta centrada.
/// </param>
/// <param name="ModuleId">
/// Módulo que hay que mostrar para este paso (p. ej. "programs"), o null para dejar la ventana como estaba.
/// Así el tutorial puede enseñar partes que solo existen dentro de un módulo.
/// </param>
public sealed record TutorialStep(string? AnchorKey, string Title, string Body, string? ModuleId = null);

public static class TutorialSteps
{
    public static IReadOnlyList<TutorialStep> Default { get; } = new[]
    {
        new TutorialStep(null,
            "Bienvenido a Nito-Aseo",
            "Una herramienta de limpieza ligera: no deja procesos corriendo en segundo plano. Esta guía dura menos de un minuto."),
        new TutorialStep("nav",
            "Módulos",
            "Aquí están las herramientas. «Programas» lee lo instalado y te deja desinstalar; «Descargas» vigila los archivos nuevos mientras la app está abierta; «Temporales» libera espacio cuando tú lo pides. Registro llegará después."),
        new TutorialStep("content",
            "Panel de trabajo",
            "Muestra los detalles y las acciones del módulo que elijas a la izquierda."),

        // ── Cómo desinstalar un programa (abre «Programas» solo, sin que el usuario tenga que buscarlo) ──
        new TutorialStep("programs-filters",
            "Programas: ¿qué significa cada color?",
            "Te he abierto «Programas». Cada programa lleva una barrita de color:\n" +
            "• Verde (Usuario): tus programas. Están bien; quita solo los que ya no uses.\n" +
            "• Azul (Esenciales): Windows o tu PC los necesitan. Mejor no tocarlos.\n" +
            "• Amarillo (Innecesarios): restos o cosas que vinieron de serie. Normalmente se pueden quitar.\n" +
            "• Rojo (Sospechosos): conviene revisarlos con calma.\n" +
            "Pulsa uno de estos botones para ver solo ese grupo.",
            ModuleId: "programs"),
        new TutorialStep("programs-list",
            "Paso 1: marca lo que quieras quitar",
            "En esta lista, cada programa tiene una casilla a la izquierda. Márcala en los que quieras desinstalar; " +
            "puedes marcar varios a la vez. ¿Te equivocaste? Desmárcala o pulsa «Quitar selección».",
            ModuleId: "programs"),
        new TutorialStep("programs-uninstall",
            "Paso 2: pulsa «Desinstalar seleccionados»",
            "Este botón se enciende cuando marcas algo y muestra cuántos llevas. Púlsalo y confirma. " +
            "Si Windows pregunta si permites cambios, responde que sí. Al terminar verás un aviso con el resultado.",
            ModuleId: "programs"),
        new TutorialStep("programs-list",
            "¿Y si quiero quitar Nito-Aseo?",
            "Se hace igual: Nito-Aseo aparece la primera de la lista con la etiqueta «ESTA APP». " +
            "Márcala y pulsa «Desinstalar seleccionados». Se cierra sola y borra sus archivos.",
            ModuleId: "programs"),
        new TutorialStep("size",
            "Tamaño de la letra",
            "La letra ya viene grande y clara. Si quieres aún más, elige «Grande» aquí o abajo a la derecha, " +
            "en la barra de estado («TEXTO»). Se guarda solo y puedes volver a «Normal» cuando quieras.",
            ModuleId: "home"),
        new TutorialStep("theme",
            "Tema",
            "Auto sigue el tema de Windows al instante. También puedes fijar Claro u Oscuro."),
        new TutorialStep("explain",
            "Modo de explicación",
            "Tranquilo usa palabras sencillas y ejemplos de la vida diaria. Técnico muestra rutas, claves del registro y códigos. Puedes cambiar cuando quieras: los textos se actualizan al momento."),
        new TutorialStep("help",
            "Ayuda",
            "¿Dudas sobre la app? Pulsa «Ayuda» y pregunta con tus palabras: cómo cambiar el tema, el modo, desinstalar… Responde al momento y sin internet."),
        new TutorialStep("replay",
            "¿Quieres verlo otra vez?",
            "Pulsa «Repetir tutorial» cuando quieras. Puedes cerrar esta guía con Saltar o con la tecla Esc."),
    };
}
