using System.Collections.Generic;
using System.Threading;

namespace NitoAseo.Features.Programs;

public interface IInstalledProgramsReader
{
    /// <summary>Lectura puntual. Se llama al abrir el módulo o al pulsar Actualizar.</summary>
    IReadOnlyList<InstalledProgram> ReadAll(CancellationToken cancellationToken);

    /// <summary>¿Sigue registrado? Se usa para confirmar una desinstalación.</summary>
    bool StillExists(InstalledProgram program);
}
