namespace NitoAseo.Features.Help;

/// <summary>Cada cosa que el chat sabe explicar. El texto depende del modo (Tranquilo / Técnico).</summary>
public enum HelpTopic
{
    Greeting,
    Thanks,
    WhatIs,
    Sections,
    UninstallSelf,
    UninstallProgram,
    Programs,
    MarkNormal,
    QuickScan,
    Downloads,
    TempFiles,
    SlowPc,
    Antivirus,
    ExplanationMode,
    Theme,
    TextSize,
    Tutorial,
    Resources,
    Privacy,
    Registry,

    /// <summary>Habla de algo ajeno a la app (hardware, Windows, otros temas).</summary>
    OutOfScope,

    /// <summary>No se reconoció nada.</summary>
    NotUnderstood,
}

/// <summary>Botón opcional bajo una respuesta, para ir directamente al sitio.</summary>
public enum HelpAction
{
    None,
    OpenHome,
    OpenPrograms,
    OpenDownloads,
    OpenTemp,
    StartTutorial,
}

public sealed record HelpReply(HelpTopic Topic, HelpAction Action);
