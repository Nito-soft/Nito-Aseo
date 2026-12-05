using System.Collections.Generic;

namespace NitoAseo.Features.Programs.Classification;

public enum ProgramCategory
{
    /// <summary>Drivers, runtimes y componentes críticos: mejor no tocarlos.</summary>
    Essential,

    /// <summary>Instalado por la persona.</summary>
    User,

    /// <summary>Preinstalado, de prueba o sobrante.</summary>
    Junk,

    /// <summary>Con señales de riesgo.</summary>
    Suspicious,
}

/// <summary>
/// Motivos como CÓDIGOS, no como frases. El texto se genera al mostrarlo según el modo
/// (Tranquilo / Técnico), así cambiar de modo no obliga a reclasificar ni a releer nada.
/// </summary>
public enum ReasonCode
{
    SelfApp,
    InvalidSignature,
    Unsigned,
    OddPath,
    NoPublisher,
    UnwantedPattern,
    EssentialComponent,
    Orphan,
    Bloat,
    OldInstall,
}

public sealed record ClassificationResult(ProgramCategory Category, IReadOnlyList<ReasonCode> Reasons, string Description);

public static class ProgramCategoryText
{
    public static string Label(ProgramCategory category) => category switch
    {
        ProgramCategory.Essential => "ESENCIAL",
        ProgramCategory.User => "USUARIO",
        ProgramCategory.Junk => "INNECESARIO",
        ProgramCategory.Suspicious => "SOSPECHOSO",
        _ => string.Empty,
    };

    /// <summary>Orden en la lista: primero lo que más conviene revisar.</summary>
    public static int SortOrder(ProgramCategory category) => category switch
    {
        ProgramCategory.Suspicious => 0,
        ProgramCategory.Junk => 1,
        ProgramCategory.User => 2,
        _ => 3,
    };
}
