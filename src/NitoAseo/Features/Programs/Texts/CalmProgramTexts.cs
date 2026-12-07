using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NitoAseo.Features.Programs.Classification;
using NitoAseo.Features.Programs.Self;
using NitoAseo.Features.Programs.Signatures;
using NitoAseo.Features.Programs.Uninstall;

namespace NitoAseo.Features.Programs.Texts;

/// <summary>Modo Tranquilo: lenguaje cotidiano, analogías de casa, sin alarmar.</summary>
public sealed class CalmProgramTexts : IProgramTexts
{
    public static readonly CalmProgramTexts Instance = new();

    private CalmProgramTexts()
    {
    }

    public string GuideTitle(ProgramFilter filter) => filter switch
    {
        ProgramFilter.Suspicious => "¿Por qué algo es «sospechoso»?",
        ProgramFilter.Essential => "¿Por qué no conviene borrar los esenciales?",
        ProgramFilter.User => "Tus programas: ¿conservar o quitar?",
        ProgramFilter.Junk => "¿Qué es lo «innecesario»?",
        _ => "¿Cómo leer esta lista?",
    };

    public string GuideBody(ProgramFilter filter) => filter switch
    {
        ProgramFilter.Suspicious =>
            "Es como un paquete que llega sin remitente o con el precinto roto: quizá no pase nada, pero conviene " +
            "mirarlo antes de abrirlo. Aquí aparecen programas que no dicen quién los hizo, que están guardados en " +
            "sitios raros (como la carpeta de descargas) o que se parecen a programas que llenan el PC de anuncios " +
            "o cambian tu navegador sin pedir permiso. Si no recuerdas haberlo instalado, lo más seguro es quitarlo. " +
            "Si lo conoces y confías en él, puedes dejarlo tranquilamente.",
        ProgramFilter.Essential =>
            "Son como las tuberías y los cables de una casa: no se ven, pero si los quitas algo deja de funcionar. " +
            "Aquí están los controladores (lo que hace que funcionen el sonido, la pantalla o el wifi) y piezas que " +
            "otros programas necesitan para abrirse. Que haya varias parecidas es normal: cada programa usa la suya. " +
            "Ocupan poco y casi nunca dan problemas, así que lo mejor es dejarlos donde están.",
        ProgramFilter.User =>
            "Son las apps que tú (o alguien que usa este PC) instalaste: navegadores, juegos, editores... " +
            "Para decidir, hazte dos preguntas: ¿lo he usado en los últimos meses? ¿Lo echaría de menos mañana? " +
            "Si las dos respuestas son «no», puedes quitarlo y ganar espacio; siempre podrás volver a instalarlo. " +
            "Si dudas, déjalo: un programa que no usas no hace daño.",
        ProgramFilter.Junk =>
            "Son restos y extras: versiones de prueba que venían con el PC, o «etiquetas» de programas que ya se " +
            "fueron pero dejaron su nombre en la lista. Quitarlos es como vaciar un cajón de cosas que nunca usas.",
        _ =>
            "Imagina tu PC como una casa. Aquí ves todo lo que hay dentro, ordenado en cuatro cajas: lo que conviene " +
            "revisar (rojo), lo que sobra (amarillo), tus cosas (verde) y lo que sostiene la casa (azul). " +
            "Toca cada caja de arriba para ver qué significa. Nada se borra sin que tú lo confirmes.",
    };

    public string Reason(ReasonCode code, InstalledProgram program) => code switch
    {
        ReasonCode.SelfApp => "Esta es Nito-Aseo, la app que estás usando. Si ya no la quieres, márcala y desinstálala: se cerrará y se borrará sola.",
        ReasonCode.InvalidSignature => "Su «sello de fábrica» está roto: alguien pudo haber cambiado el archivo después de crearlo.",
        ReasonCode.Unsigned => "No lleva el «sello» que demuestra quién lo hizo. Muchos programas pequeños y gratuitos tampoco lo llevan.",
        ReasonCode.OddPath => "Está guardado en un sitio raro, como la carpeta de descargas o de archivos temporales, donde no suelen vivir los programas.",
        ReasonCode.NoPublisher => "No dice quién lo hizo.",
        ReasonCode.UnwantedPattern => "Su nombre se parece al de programas que suelen llenar el PC de anuncios o cambiar tu navegador.",
        ReasonCode.EssentialComponent => "Es una pieza que Windows, tu equipo u otros programas necesitan. Mejor no tocarla.",
        ReasonCode.Orphan => "El programa ya no está, pero su nombre se quedó en la lista. Es un resto sin importancia.",
        ReasonCode.Bloat => "Suele venir de fábrica o ser una versión de prueba. Normalmente se puede quitar sin problema.",
        ReasonCode.OldInstall => $"Lo instalaste hace más de {YearsSince(program.InstallDate)} años. ¿Lo sigues usando?",
        _ => string.Empty,
    };

    public string Signature(SignatureStatus status) => status switch
    {
        SignatureStatus.Valid => "Sello verificado",
        SignatureStatus.Unsigned => "Sin sello",
        SignatureStatus.Invalid => "Sello roto",
        _ => string.Empty,
    };

    public string Outcome(UninstallResult result) => result.Outcome switch
    {
        UninstallOutcome.Removed => "Listo, desinstalado.",
        UninstallOutcome.AlreadyGone => "Ya no estaba instalado.",
        UninstallOutcome.RebootRequired => "Desinstalado. Termina de limpiarse la próxima vez que reinicies el PC.",
        UninstallOutcome.StillPresent => "Se abrió su desinstalador. Cuando termines con él, pulsa Actualizar.",
        UninstallOutcome.Launched => "Se abrió su desinstalador.",
        UninstallOutcome.Cancelled => "Lo cancelaste. No se cambió nada.",
        UninstallOutcome.UacCancelled => "No diste permiso de administrador, así que no se cambió nada.",
        UninstallOutcome.Orphan => "Su desinstalador ya no existe: solo queda el nombre en la lista.",
        UninstallOutcome.OrphanCleaned => "Ya no estaba instalado; solo quedaba su nombre. Lo quité de la lista (guardé una copia por si acaso).",
        UninstallOutcome.OrphanCleanFailed => "Solo quedaba su nombre, pero Windows no dejó quitarlo de la lista. No se cambió nada.",
        UninstallOutcome.NoUninstaller => "Este programa no trae forma de quitarse desde aquí y sus archivos siguen en el PC. Prueba desde Configuración de Windows › Aplicaciones.",
        UninstallOutcome.AnotherInstallRunning => "Hay otra instalación en marcha. Espera a que acabe y vuelve a intentarlo.",
        UninstallOutcome.LaunchFailed => "No se pudo abrir su desinstalador. Prueba desde Configuración de Windows › Aplicaciones.",
        UninstallOutcome.FailedExitCode => "Su desinstalador terminó con un problema y el programa sigue ahí. Puedes intentarlo otra vez.",
        _ => string.Empty,
    };

    public string ConfirmUninstall(IReadOnlyList<string> names, IReadOnlyList<string> entryOnlyNames, bool anyEssential, bool includesSelf)
    {
        var sb = new StringBuilder();
        if (names.Count > 0)
        {
            sb.AppendLine($"Vas a quitar {names.Count} programa(s):");
            AppendNames(sb, names);
            sb.AppendLine();
            sb.AppendLine("Para cada uno se abrirá su propio desinstalador. Solo tienes que seguir sus pasos.");
        }

        if (entryOnlyNames.Count > 0)
        {
            if (names.Count > 0)
                sb.AppendLine();
            sb.AppendLine(entryOnlyNames.Count == 1
                ? "Este ya no está en tu PC, solo quedó su nombre en la lista:"
                : $"Estos {entryOnlyNames.Count} ya no están en tu PC, solo quedó su nombre en la lista:");
            AppendNames(sb, entryOnlyNames);
            sb.AppendLine();
            sb.AppendLine((entryOnlyNames.Count == 1
                              ? "No tiene desinstalador, así que solo quitaré su nombre de la lista. "
                              : "No tienen desinstalador, así que solo quitaré sus nombres de la lista. ") +
                          "Antes guardo una copia por si acaso. Si Windows te pide permiso de administrador, es para esto.");
        }

        if (anyEssential)
        {
            sb.AppendLine();
            sb.AppendLine("Ojo: algunos son piezas esenciales. Si los quitas, puede que el sonido, la pantalla u otros programas dejen de funcionar bien.");
        }

        if (includesSelf)
        {
            sb.AppendLine();
            sb.AppendLine("Nito-Aseo irá la última: se cerrará y se borrará sola.");
        }

        sb.AppendLine();
        sb.Append("¿Seguimos?");
        return sb.ToString();
    }

    public string SelfFolderWarning(SelfFolderProblem problem, string settingsFolder)
    {
        string why = problem switch
        {
            SelfFolderProblem.SourceCodeNearby => "Esta copia de Nito-Aseo está junto a su código fuente, así que no voy a borrar esos archivos.",
            SelfFolderProblem.ProtectedFolder => "Nito-Aseo está en una carpeta importante de tu PC, así que no voy a tocar esa carpeta.",
            SelfFolderProblem.NotOurFolder => "No estoy segura de que la carpeta sea solo de Nito-Aseo, así que no la voy a borrar.",
            _ => "No pude comprobar la carpeta con seguridad, así que no la voy a borrar.",
        };

        return $"{why}\n\nSolo borraré tus ajustes y me cerraré. ¿Seguimos?";
    }

    public string SelfScheduleFailed(string? error) => "No pude prepararme para desinstalarme. Inténtalo de nuevo en un momento.";

    public string UninstallAllOk(int removed) => removed == 1 ? "¡Hecho! Programa quitado." : $"¡Hecho! Se quitaron {removed} programas.";

    public string UninstallPartial(int removed, int total) => removed > 0
        ? $"Se quitaron {removed} de {total}. Estos necesitan que les eches un vistazo:"
        : "No se quitó nada. Te cuento qué pasó:";

    public string ReadFailed(string error) => "No pude leer la lista de programas. Prueba a pulsar Actualizar.";

    private static void AppendNames(StringBuilder sb, IReadOnlyList<string> names)
    {
        foreach (var name in names.Take(10))
            sb.AppendLine($"  • {name}");
        if (names.Count > 10)
            sb.AppendLine($"  … y {names.Count - 10} más");
    }

    private static int YearsSince(DateOnly? date)
        => date is { } d ? Math.Max(1, (DateOnly.FromDateTime(DateTime.Today).DayNumber - d.DayNumber) / 365) : 2;
}
