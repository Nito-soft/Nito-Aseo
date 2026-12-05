namespace NitoAseo.Core.Modules;

/// <summary>
/// Módulo "de relleno": ocupa su sitio en la interfaz hasta que llegue la implementación real.
/// No hace nada y no consume nada.
/// </summary>
public sealed class PlannedModule : IAppModule
{
    public PlannedModule(string id, string title, string description, bool isAvailable = false)
    {
        Id = id;
        Title = title;
        Description = description;
        IsAvailable = isAvailable;
    }

    public string Id { get; }

    public string Title { get; }

    public override string ToString() => Title;

    public string Description { get; }

    public bool IsAvailable { get; }

    public bool IsActive => false;

    public void Activate()
    {
    }

    public void Deactivate()
    {
    }

    public void Dispose()
    {
    }
}
