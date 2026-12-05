using System.Threading;
using System.Threading.Tasks;

namespace NitoAseo.Features.Programs.Uninstall;

public interface IProgramUninstaller
{
    /// <summary>Abre el desinstalador oficial del programa y espera a que termine.</summary>
    Task<UninstallResult> UninstallAsync(InstalledProgram program, CancellationToken cancellationToken);

    /// <summary>Solo lo abre, sin esperar (se usa para la propia Nito-Aseo si tiene instalador).</summary>
    UninstallResult LaunchOnly(InstalledProgram program);
}
