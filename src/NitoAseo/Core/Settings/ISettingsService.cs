namespace NitoAseo.Core.Settings;

public interface ISettingsService
{
    AppSettings Current { get; }

    void Load();

    void Save();
}
