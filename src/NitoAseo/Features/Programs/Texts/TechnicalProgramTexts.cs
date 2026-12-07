using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NitoAseo.Features.Programs.Classification;
using NitoAseo.Features.Programs.Self;
using NitoAseo.Features.Programs.Signatures;
using NitoAseo.Features.Programs.Uninstall;

namespace NitoAseo.Features.Programs.Texts;

/// <summary>Modo Técnico: rutas, claves de registro, APIs y códigos de salida concretos.</summary>
public sealed class TechnicalProgramTexts : IProgramTexts
{
    public static readonly TechnicalProgramTexts Instance = new();

    private TechnicalProgramTexts()
    {
    }

    public string GuideTitle(ProgramFilter filter) => filter switch
    {
        ProgramFilter.Suspicious => "Sospechosos: puntuación de riesgo ≥ 3",
        ProgramFilter.Essential => "Esenciales: runtimes compartidos y controladores",
        ProgramFilter.User => "Usuario: software sin señales de riesgo ni dependencias del sistema",
        ProgramFilter.Junk => "Innecesarios: entradas huérfanas y software OEM/trial",
        _ => "Origen de los datos y método de clasificación",
    };

    public string GuideBody(ProgramFilter filter) => filter switch
    {
        ProgramFilter.Suspicious =>
            "Reglas: firma Authenticode inválida (+3: hash del PE alterado o cadena no confiable, típico de binarios " +
            "parcheados o reempaquetados); ejecutable en %TEMP%, \\Downloads\\ o $Recycle.Bin (+3: los instaladores " +
            "legítimos usan %ProgramFiles% o %LOCALAPPDATA%\\Programs); coincidencia con patrones de PUP/adware " +
            "(+3: toolbars, BHO, secuestradores de búsqueda); sin firma (+1); Publisher vacío (+1). " +
            "Riesgo real: persistencia (HKCU\\...\\Run, tareas programadas, servicios), inyección en navegadores, " +
            "proxies o certificados raíz instalados, telemetría y descarga de payloads adicionales. " +
            "Es heurística: comprueba el hash del ejecutable en un servicio de reputación antes de decidir.",
        ProgramFilter.Essential =>
            "Runtimes compartidos (VC++ Redistributable, .NET, WebView2, DirectX) y paquetes de controladores de " +
            "fabricantes de hardware. Las DLL de los runtimes (vcruntime140.dll, msvcp140.dll, etc.) las cargan otros " +
            "procesos desde System32/SysWOW64 o WinSxS: quitarlas produce errores de carga (0xc000007b, «falta DLL»). " +
            "Los controladores registran servicios de kernel y paquetes INF en el Driver Store; desinstalar la " +
            "utilidad puede retirar el paquete y dejar el dispositivo con el controlador genérico de Microsoft. " +
            "Las versiones VC++ 2008-2022 x86/x64 coexisten por diseño: no son duplicados.",
        ProgramFilter.User =>
            "Entradas que no activan reglas de riesgo, de componente esencial ni de huérfano/OEM. Para decidir: " +
            "InstallDate (yyyyMMdd) y EstimatedSize (KB) del registro. El último uso real está en Prefetch " +
            "(C:\\Windows\\Prefetch, requiere administrador) o en UserAssist (ROT13); Nito-Aseo no los lee para no pedir " +
            "privilegios. Desinstalar ejecuta el UninstallString del fabricante (o msiexec /X{ProductCode} si " +
            "WindowsInstaller=1), que debería eliminar archivos, claves y servicios propios; los datos en %APPDATA% " +
            "suelen quedarse.",
        ProgramFilter.Junk =>
            "Huérfanas: InstallLocation o el ejecutable del UninstallString ya no existen en disco; solo queda la " +
            "subclave en ...\\CurrentVersion\\Uninstall (no ocupa espacio; su limpieza corresponde al módulo Registro). " +
            "OEM/trial: coincidencia con KnownPatterns.BloatKeywords (ajustable en Classification/KnownPatterns.cs).",
        _ =>
            "Fuentes: HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall (RegistryView 64 y 32 bits) y " +
            "HKCU\\...\\Uninstall. Se excluyen SystemComponent=1, ParentKeyName y ReleaseType Update/Hotfix " +
            "(mismo criterio que appwiz.cpl). Lectura en un hilo del pool solo al activar el módulo o al pulsar " +
            "Actualizar. Firmas con WinVerifyTrust (WINTRUST_ACTION_GENERIC_VERIFY_V2, WTD_REVOKE_NONE, " +
            "WTD_CACHE_ONLY_URL_RETRIEVAL): sin acceso a red; binarios > 200 MB se omiten. Cada fila lista las " +
            "reglas que se activaron.",
    };

    public string Reason(ReasonCode code, InstalledProgram program) => code switch
    {
        ReasonCode.SelfApp => $"Entrada sintética del proceso actual ({Environment.ProcessPath}). Auto-desinstalación mediante script diferido en %TEMP%.",
        ReasonCode.InvalidSignature => $"WinVerifyTrust ≠ 0: firma presente pero no válida en {program.MainExecutable}.",
        ReasonCode.Unsigned => $"Sin firma Authenticode embebida (TRUST_E_NOSIGNATURE) en {program.MainExecutable}.",
        ReasonCode.OddPath => $"Ruta atípica: {program.MainExecutable ?? program.InstallLocation}.",
        ReasonCode.NoPublisher => $"Valor Publisher vacío en {HiveName(program)}\\...\\Uninstall\\{program.KeyName}.",
        ReasonCode.UnwantedPattern => "Coincidencia con KnownPatterns.UnwantedKeywords (familias PUP/adware).",
        ReasonCode.EssentialComponent => "Runtime compartido o paquete de controlador: otros procesos o dispositivos dependen de él.",
        ReasonCode.Orphan => $"Huérfano: no existe {program.InstallLocation ?? program.UninstallString}.",
        ReasonCode.Bloat => "Coincidencia con KnownPatterns.BloatKeywords (software OEM o de prueba).",
        ReasonCode.OldInstall => $"InstallDate = {program.InstallDate:yyyy-MM-dd}.",
        _ => string.Empty,
    };

    public string Signature(SignatureStatus status) => status switch
    {
        SignatureStatus.Valid => "Authenticode OK",
        SignatureStatus.Unsigned => "Sin Authenticode",
        SignatureStatus.Invalid => "Authenticode inválido",
        _ => string.Empty,
    };

    public string Outcome(UninstallResult r) => r.Outcome switch
    {
        UninstallOutcome.Removed => $"Desinstalado: la subclave Uninstall ya no existe (exit {Code(r)}).",
        UninstallOutcome.AlreadyGone => "msiexec 1605 (ERROR_UNKNOWN_PRODUCT): el producto ya no estaba registrado.",
        UninstallOutcome.RebootRequired => $"Exit {Code(r)} (ERROR_SUCCESS_REBOOT_REQUIRED/INITIATED): operaciones pendientes en PendingFileRenameOperations.",
        UninstallOutcome.StillPresent => $"Proceso terminado (exit {Code(r)}) pero la subclave sigue presente; habitual en Inno Setup/NSIS, que se relanzan desde %TEMP%. Pulsa Actualizar al terminar.",
        UninstallOutcome.Launched => "Desinstalador lanzado sin esperar (ShellExecute).",
        UninstallOutcome.Cancelled => "msiexec 1602 (ERROR_INSTALL_USEREXIT): cancelado en el desinstalador.",
        UninstallOutcome.UacCancelled => "Win32 1223 (ERROR_CANCELLED): elevación UAC denegada.",
        UninstallOutcome.Orphan => $"Desinstalador inexistente en disco ({r.Detail}). Entrada huérfana.",
        UninstallOutcome.OrphanCleaned => $"Entrada huérfana eliminada (subclave Uninstall borrada). Respaldo .reg: {r.Detail}",
        UninstallOutcome.OrphanCleanFailed => $"No se pudo eliminar la entrada huérfana (exit {Code(r)}): {r.Detail}. Sin cambios.",
        UninstallOutcome.NoUninstaller => "Sin UninstallString ni ProductCode MSI utilizable, y la entrada no es huérfana (InstallLocation existe). Sin cambios.",
        UninstallOutcome.AnotherInstallRunning => "msiexec 1618 (ERROR_INSTALL_ALREADY_RUNNING): mutex _MSIExecute ocupado por otra instalación.",
        UninstallOutcome.LaunchFailed => $"Process.Start falló (Win32 {Code(r)}): {r.Detail}",
        UninstallOutcome.FailedExitCode => $"Exit {Code(r)} y la subclave sigue presente.",
        _ => string.Empty,
    };

    public string ConfirmUninstall(IReadOnlyList<string> names, IReadOnlyList<string> entryOnlyNames, bool anyEssential, bool includesSelf)
    {
        var sb = new StringBuilder();
        if (names.Count > 0)
        {
            sb.AppendLine($"{names.Count} entrada(s) seleccionada(s):");
            foreach (var name in names.Take(10))
                sb.AppendLine($"  • {name}");
            if (names.Count > 10)
                sb.AppendLine($"  … y {names.Count - 10} más");
            sb.AppendLine();
            sb.AppendLine("Ejecución secuencial del UninstallString de cada entrada (msiexec /X{ProductCode} para MSI) con ShellExecute, " +
                          "para permitir la elevación UAC. Se espera al proceso y se verifica la subclave en el registro.");
        }

        if (entryOnlyNames.Count > 0)
        {
            if (names.Count > 0)
                sb.AppendLine();
            sb.AppendLine($"{entryOnlyNames.Count} entrada(s) huérfana(s) sin desinstalador utilizable (InstallLocation o ejecutable inexistente):");
            foreach (var name in entryOnlyNames.Take(10))
                sb.AppendLine($"  • {name}");
            if (entryOnlyNames.Count > 10)
                sb.AppendLine($"  … y {entryOnlyNames.Count - 10} más");
            sb.AppendLine();
            sb.AppendLine(@"reg export de la subclave a %LOCALAPPDATA%\Nito-Aseo\respaldos-registro y borrado solo de esa subclave " +
                          "bajo ...\\CurrentVersion\\Uninstall (HKLM: reg delete elevado con UAC). Si el export falla, no se borra.");
        }

        if (anyEssential)
        {
            sb.AppendLine();
            sb.AppendLine("ADVERTENCIA: incluye runtimes o controladores. Otros binarios dependen de sus DLL o servicios.");
        }

        if (includesSelf)
        {
            sb.AppendLine();
            sb.AppendLine("Nito-Aseo se procesará al final (script diferido en %TEMP%) y el proceso terminará.");
        }

        sb.AppendLine();
        sb.Append("¿Continuar?");
        return sb.ToString();
    }

    public string SelfFolderWarning(SelfFolderProblem problem, string settingsFolder)
    {
        string why = problem switch
        {
            SelfFolderProblem.SourceCodeNearby => "Se detectó .sln/.csproj en la carpeta de la app o hasta 6 niveles por encima (ejecución desde el proyecto).",
            SelfFolderProblem.ProtectedFolder => "AppContext.BaseDirectory coincide con una carpeta protegida (raíz, perfil, Descargas, Program Files, Windows...).",
            SelfFolderProblem.NotOurFolder => "La carpeta no contiene NitoAseo.exe ni NitoAseo.dll.",
            _ => "Excepción de E/S al validar la carpeta.",
        };

        return $"{why}\n\nEl script solo ejecutará rmdir /s /q sobre {settingsFolder} (ajustes). ¿Continuar?";
    }

    public string SelfScheduleFailed(string? error) => $"No se pudo escribir o lanzar el script en %TEMP%: {error}";

    public string UninstallAllOk(int removed) => $"{removed} desinstalación(es) confirmada(s) en el registro.";

    public string UninstallPartial(int removed, int total) => $"{removed}/{total} confirmadas. Detalle:";

    public string ReadFailed(string error) => $"Error al enumerar las claves Uninstall: {error}";

    private static string Code(UninstallResult r) => r.ExitCode?.ToString() ?? "desconocido";

    private static string HiveName(InstalledProgram p) => p.Scope == InstallScope.User ? "HKCU" : "HKLM";
}
