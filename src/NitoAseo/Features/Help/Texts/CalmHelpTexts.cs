using System.Collections.Generic;

namespace NitoAseo.Features.Help.Texts;

public sealed class CalmHelpTexts : IHelpTexts
{
    public static readonly CalmHelpTexts Instance = new();

    private CalmHelpTexts()
    {
    }

    public string Welcome =>
        "¡Hola! Soy la ayuda de Nito-Aseo. Pregúntame cómo funciona cualquier parte de la app: " +
        "las secciones, el modo Tranquilo o Técnico, el tema claro u oscuro, el tutorial, " +
        "las alertas de Descargas o cómo desinstalarme. Puedes escribir o tocar una de las preguntas de abajo.";

    public string ScopeNote => "Solo resuelvo dudas sobre Nito-Aseo. Todo se responde aquí, sin internet.";

    public IReadOnlyList<string> Suggestions => HelpTextsShared.Suggestions;

    public string ActionLabel(HelpAction action) => HelpTextsShared.ActionLabel(action);

    public string Answer(HelpTopic topic) => topic switch
    {
        HelpTopic.Greeting =>
            "¡Hola! ¿Qué quieres saber de Nito-Aseo? Por ejemplo: cómo cambiar el tema, cómo repetir el tutorial " +
            "o qué hacer cuando aparece un aviso de Descargas.",

        HelpTopic.Thanks =>
            "¡De nada! Si te surge otra duda sobre la app, aquí estoy.",

        HelpTopic.WhatIs =>
            "Nito-Aseo es una ayudante de limpieza para tu PC. Te enseña qué programas tienes y cuáles conviene revisar, " +
            "te ayuda a quitar lo que sobra y, mientras está abierta, mira los archivos nuevos de tu carpeta Descargas. " +
            "Cuando la cierras no se queda nada funcionando a escondidas.",

        HelpTopic.Sections =>
            "A la izquierda están las secciones:\n" +
            "• Inicio: qué es Nito-Aseo y cómo quitarla si ya no la quieres.\n" +
            "• Programas: lista lo que tienes instalado, lo ordena en grupos (esenciales, tuyos, innecesarios, sospechosos) " +
            "y te deja desinstalar.\n" +
            "• Descargas: avisa cuando llega un archivo que conviene mirar dos veces.\n" +
            "• Temporales: mide cuánto ocupan los archivos temporales y libera espacio cuando tú lo pides.\n" +
            "• Registro: llegará más adelante.\n" +
            "Arriba tienes el tema, el modo de explicación, «Repetir tutorial» y este botón de Ayuda.",

        HelpTopic.Programs =>
            "En «Programas» ves todo lo instalado, separado en grupos: Esenciales (mejor no tocarlos), " +
            "Tus programas, Innecesarios (restos o cosas que vienen de serie) y Sospechosos (cosas que conviene revisar). " +
            "Puedes buscar por nombre y pulsar «Actualizar» para volver a leer la lista. " +
            "Si tocas el botón de la guía, te explica cada grupo con calma.",

        HelpTopic.UninstallProgram =>
            "Para quitar un programa: entra en «Programas», marca la casilla de lo que quieras quitar y pulsa " +
            "«Desinstalar seleccionados». Nito-Aseo te pedirá confirmación y luego abrirá el desinstalador de ese programa. " +
            "Si Windows pregunta si permites cambios, responde que sí. Si algo sale mal, te lo explica con palabras sencillas.",

        HelpTopic.UninstallSelf =>
            "Sin problema. Entra en «Programas»: Nito-Aseo aparece la primera, con la etiqueta «ESTA APP». " +
            "Márcala y pulsa «Desinstalar seleccionados». La app se cerrará sola y, un momento después, borrará sus archivos " +
            "y sus ajustes. No tienes que hacer nada más.",

        HelpTopic.Downloads =>
            "Mientras Nito-Aseo está abierta, mira tu carpeta Descargas. Cuando termina de bajar un archivo que puede " +
            "instalar o ejecutar cosas (por ejemplo un .exe), aparece una tarjeta preguntando qué es. Puedes elegir " +
            "«Es normal para mí», «Borrar» (va a la Papelera), «Análisis rápido» o «Decidir luego». " +
            "Si quieres que no vigile, quita la casilla en la sección Descargas.",

        HelpTopic.SlowPc =>
            "Nito-Aseo no arregla todo, pero puede ayudar con dos cosas: en «Temporales» puedes liberar espacio con la " +
            "«Limpieza rápida segura», y en «Programas» puedes quitar lo que ya no usas (sobre todo lo marcado en amarillo). " +
            "Si después sigue muy lenta, conviene que la revise alguien de confianza.",

        HelpTopic.TempFiles =>
            "Los temporales son archivos de borrador que dejan los programas. En la sección «Temporales» pulsa " +
            "«Analizar temporales» para ver cuánto ocupan. Luego elige «Limpieza rápida segura» (borra lo que tenga más " +
            "de un día) o marca lo que quieras y pulsa «Limpiar seleccionados». No toca tus fotos, documentos ni programas, " +
            "y lo que esté en uso lo salta solo. Al final te dice cuánto espacio liberaste.",

        HelpTopic.MarkNormal =>
            "Cuando aparezca la tarjeta de un archivo que conoces, pulsa «Es normal para mí». Nito-Aseo lo recordará " +
            "y no volverá a avisarte por ese mismo archivo. ¿Te equivocaste? En la sección Descargas está la lista " +
            "«Archivos que marcaste como normales»: pulsa «Quitar» y volverá a avisarte.",

        HelpTopic.QuickScan =>
            "«Análisis rápido» le pide al antivirus de Windows (Microsoft Defender) que mire solo ese archivo. " +
            "Tarda unos segundos. Si tienes otro antivirus y Defender está apagado, Nito-Aseo te lo dirá con calma; " +
            "en ese caso puedes analizar el archivo con tu propio antivirus.",

        HelpTopic.Antivirus =>
            "Nito-Aseo no es un antivirus y no lo reemplaza. Solo te avisa de archivos que conviene mirar dos veces " +
            "y te ayuda a decidir. Para proteger tu PC, mantén tu antivirus encendido y al día.",

        HelpTopic.ExplanationMode =>
            "Arriba, en «EXPLICACIONES», tienes dos botones: «Tranquilo» (palabras sencillas, como ahora) y «Técnico» " +
            "(rutas, códigos y detalles). Pulsa el que prefieras: los textos cambian al momento, también los de este chat, " +
            "y la app lo recuerda para la próxima vez.",

        HelpTopic.Theme =>
            "Arriba, en «TEMA», elige «Claro», «Oscuro» o «Auto». Auto copia lo que tengas puesto en Windows " +
            "y cambia solo si Windows cambia. El cambio es instantáneo y se guarda.",

        HelpTopic.TextSize =>
            "La letra de Nito-Aseo ya viene grande y clara. Si quieres aún más, abajo a la derecha, junto a «TEXTO», " +
            "pulsa «Grande» (también está en «Inicio»). Para volver, pulsa «Normal». Cambia al momento y se guarda.",

        HelpTopic.Tutorial =>
            "Pulsa «Repetir tutorial», arriba a la derecha. La guía vuelve a enseñarte cada parte de la ventana; " +
            "puedes cerrarla cuando quieras con «Saltar» o la tecla Esc. También puedes usar el botón de aquí abajo.",

        HelpTopic.Resources =>
            "Nito-Aseo es ligera: no deja nada funcionando cuando la cierras, no se abre sola con Windows " +
            "y solo lee la lista de programas cuando entras en esa sección. Este chat tampoco usa internet: " +
            "todas las respuestas están guardadas dentro de la app.",

        HelpTopic.Privacy =>
            "Tus datos se quedan en tu PC. Nito-Aseo no envía nada a internet: los ajustes y la lista de archivos " +
            "que marcaste como normales se guardan en una carpeta tuya, y este chat responde sin conectarse a nada.",

        HelpTopic.Registry =>
            "La sección «Registro» todavía no está lista: por eso pone «PRÓXIMAMENTE». Por ahora no hace nada.",

        HelpTopic.OutOfScope =>
            "Gracias por contármelo. Yo solo resuelvo dudas sobre cómo funciona Nito-Aseo, así que con eso no puedo " +
            "ayudarte bien. Para problemas del PC, del hardware o de otros temas, te recomiendo pedir ayuda a alguien " +
            "de confianza o consultar una inteligencia artificial de confianza. Si tienes alguna duda sobre la app, " +
            "pregúntame cuando quieras.",

        _ =>
            "Perdona, no te he entendido. Solo sé responder sobre Nito-Aseo. Prueba con algo como " +
            "«¿cómo pongo el tema oscuro?» o «¿cómo desinstalo Nito-Aseo?», o toca una de las preguntas de abajo. " +
            "Si tu duda no es sobre la app, lo mejor es preguntar a alguien de confianza o a una inteligencia artificial de confianza.",
    };
}
