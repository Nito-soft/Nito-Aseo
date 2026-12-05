using System;

namespace NitoAseo.Core.Modules;

/// <summary>
/// Punto de extensión: cada herramienta (Registro, Descargas, ...) es un módulo.
/// Regla de bajo consumo: un módulo NO reserva recursos en el constructor;
/// solo en Activate() y los libera en Deactivate()/Dispose().
/// </summary>
public interface IAppModule : IDisposable
{
    string Id { get; }

    string Title { get; }

    string Description { get; }

    /// <summary>False mientras el módulo esté pendiente de implementar.</summary>
    bool IsAvailable { get; }

    bool IsActive { get; }

    void Activate();

    void Deactivate();
}
