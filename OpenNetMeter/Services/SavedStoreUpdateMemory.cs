using OpenNetMeter.Properties;

namespace OpenNetMeter.Services;

/// <summary>Kept in the settings file, and written at once: an update ends the process without warning.</summary>
internal sealed class SavedStoreUpdateMemory : IStoreUpdateMemory
{
    public string NotifiedVersion
    {
        get => SettingsManager.Current.StoreUpdateNotifiedVersion ?? string.Empty;
        set
        {
            SettingsManager.Current.StoreUpdateNotifiedVersion = value;
            SettingsManager.Save();
        }
    }

    public string AttemptedVersion
    {
        get => SettingsManager.Current.StoreUpdateAttemptedVersion ?? string.Empty;
        set
        {
            SettingsManager.Current.StoreUpdateAttemptedVersion = value;
            SettingsManager.Save();
        }
    }
}
