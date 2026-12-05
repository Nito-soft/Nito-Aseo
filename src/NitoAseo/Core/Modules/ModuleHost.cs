using System;
using System.Collections.Generic;

namespace NitoAseo.Core.Modules;

/// <summary>Registro central de módulos. Se encarga de liberarlos todos al cerrar.</summary>
public sealed class ModuleHost : IDisposable
{
    private readonly List<IAppModule> _modules = new();

    public IReadOnlyList<IAppModule> Modules => _modules;

    public void Register(IAppModule module) => _modules.Add(module);

    /// <summary>Sustituye un módulo (p. ej. el PlannedModule "registry" por el real en el Paso 2).</summary>
    public void Replace(string id, IAppModule module)
    {
        int index = _modules.FindIndex(m => m.Id == id);
        if (index < 0)
        {
            _modules.Add(module);
            return;
        }

        _modules[index].Dispose();
        _modules[index] = module;
    }

    public void Dispose()
    {
        foreach (var module in _modules)
        {
            module.Deactivate();
            module.Dispose();
        }

        _modules.Clear();
    }
}
