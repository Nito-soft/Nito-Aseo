using System.Collections.Generic;
using NitoAseo.Features.Programs.Classification;
using NitoAseo.Features.Programs.Self;
using NitoAseo.Features.Programs.Signatures;
using NitoAseo.Features.Programs.Uninstall;

namespace NitoAseo.Features.Programs.Texts;

/// <summary>
/// Todos los textos explicativos del módulo Programas. Hay dos implementaciones
/// (Tranquilo y Técnico) con las mismas "preguntas": así es imposible que un modo
/// se olvide de explicar algo que el otro sí explica (no compilaría).
/// </summary>
public interface IProgramTexts
{
    // ── Guía de cada categoría (panel superior) ──
    string GuideTitle(ProgramFilter filter);

    string GuideBody(ProgramFilter filter);

    // ── Fila de la lista ──
    string Reason(ReasonCode code, InstalledProgram program);

    string Signature(SignatureStatus status);

    string Outcome(UninstallResult result);

    // ── Confirmaciones y avisos ──
    /// <param name="names">Programas que se quitarán con su propio desinstalador.</param>
    /// <param name="entryOnlyNames">Huérfanos sin desinstalador: solo se quita su entrada de la lista.</param>
    string ConfirmUninstall(IReadOnlyList<string> names, IReadOnlyList<string> entryOnlyNames, bool anyEssential, bool includesSelf);

    string SelfFolderWarning(SelfFolderProblem problem, string settingsFolder);

    string SelfScheduleFailed(string? error);

    string UninstallAllOk(int removed);

    string UninstallPartial(int removed, int total);

    string ReadFailed(string error);
}
