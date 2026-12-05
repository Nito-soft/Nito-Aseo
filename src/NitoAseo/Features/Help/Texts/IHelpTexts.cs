using System.Collections.Generic;

namespace NitoAseo.Features.Help.Texts;

/// <summary>Textos del mini-chat de ayuda. Una implementación por modo (Tranquilo / Técnico).</summary>
public interface IHelpTexts
{
    string Welcome { get; }

    /// <summary>Recordatorio fijo bajo la cabecera: de qué habla y de qué no.</summary>
    string ScopeNote { get; }

    string Answer(HelpTopic topic);

    string ActionLabel(HelpAction action);

    /// <summary>Preguntas de ejemplo (botones rápidos).</summary>
    IReadOnlyList<string> Suggestions { get; }
}

/// <summary>Partes comunes a los dos modos.</summary>
internal static class HelpTextsShared
{
    public static readonly IReadOnlyList<string> Suggestions = new[]
    {
        "¿Qué hace cada sección?",
        "¿Cómo cambio a modo Técnico?",
        "¿Cómo pongo el tema oscuro?",
        "¿Cómo repito el tutorial?",
        "¿Cómo marco un archivo como normal?",
        "¿Cómo desinstalo Nito-Aseo?",
    };

    public static string ActionLabel(HelpAction action) => action switch
    {
        HelpAction.OpenHome => "Ir a Inicio",
        HelpAction.OpenPrograms => "Abrir Programas",
        HelpAction.OpenDownloads => "Abrir Descargas",
        HelpAction.OpenTemp => "Abrir Temporales",
        HelpAction.StartTutorial => "Empezar tutorial",
        _ => string.Empty,
    };
}
