using System.Collections.Generic;
using System.Threading;

namespace NitoAseo.Features.Registry;

// CONTRATO para el Paso 2. Aún sin implementación.
//
// Diseño pensado para bajo consumo:
//  - Escaneo bajo demanda (solo cuando el usuario pulsa "Analizar"), nunca en segundo plano.
//  - IAsyncEnumerable: los resultados se muestran según aparecen, sin cargar todo en memoria.
//  - CancellationToken: el usuario puede parar el análisis en cualquier momento.

public interface IRegistryScanner
{
    IAsyncEnumerable<RegistryFinding> ScanAsync(RegistryScanOptions options, CancellationToken cancellationToken = default);
}

public sealed record RegistryScanOptions(
    bool IncludeUninstallEntries = true,
    bool IncludeStartupEntries = true,
    bool IncludeFileAssociations = false);

public enum RegistryFindingKind
{
    OrphanUninstallEntry,
    BrokenStartupEntry,
    InvalidFileAssociation,
    Other,
}

public sealed record RegistryFinding(
    string KeyPath,
    string? ValueName,
    RegistryFindingKind Kind,
    string Detail);
