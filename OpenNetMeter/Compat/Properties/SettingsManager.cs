using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Properties;

internal static class SettingsManager
{
    private static readonly string filePath;
    private static readonly object sync = new();
    public static AppSettings Current { get; } = new();

    // Saves requested from the UI thread (see SaveInBackground): serialised, and a burst collapses into one more write.
    private static readonly LatestWinsRunner backgroundSave = new(() =>
    {
        try
        {
            Save();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Error saving settings in the background", ex);
        }
    });

    static SettingsManager()
    {
        filePath = Path.Combine(Global.GetFilePath(), "settings.json");
        Load();
    }

    public static void Load()
    {
        lock (sync)
        {
            if (!File.Exists(filePath))
                return;

            try
            {
                var json = File.ReadAllText(filePath);
                var root = JsonNode.Parse(json) as JsonObject;
                if (root == null)
                    return;

                Current.DarkMode = GetBool(root, nameof(AppSettings.DarkMode), Current.DarkMode);
                Current.Language = GetString(root, nameof(AppSettings.Language), Current.Language);
                Current.StartWithWin = GetBool(root, nameof(AppSettings.StartWithWin), Current.StartWithWin);
                Current.MinimizeOnStart = GetBool(root, nameof(AppSettings.MinimizeOnStart), Current.MinimizeOnStart);
                Current.WinPosX = GetInt(root, nameof(AppSettings.WinPosX), Current.WinPosX);
                Current.WinPosY = GetInt(root, nameof(AppSettings.WinPosY), Current.WinPosY);
                Current.WinWidth = GetInt(root, nameof(AppSettings.WinWidth), Current.WinWidth);
                Current.WinHeight = GetInt(root, nameof(AppSettings.WinHeight), Current.WinHeight);
                Current.MainWindowPositionInitialized = GetBool(root, nameof(AppSettings.MainWindowPositionInitialized), Current.MainWindowPositionInitialized);
                Current.MiniWidgetVisibility = GetBool(root, nameof(AppSettings.MiniWidgetVisibility), Current.MiniWidgetVisibility);
                // Missing means the file was written before the widget could go in the taskbar: keep it floating.
                Current.MiniWidgetPlacement = ViewModels.MiniWidgetPlacement.Normalize(
                    GetInt(root, nameof(AppSettings.MiniWidgetPlacement), ViewModels.MiniWidgetPlacement.Floating));
                Current.MiniWidgetTaskbarOffset = GetInt(root, nameof(AppSettings.MiniWidgetTaskbarOffset), Current.MiniWidgetTaskbarOffset);
                Current.MiniWidgetTaskbarTotals = GetBool(root, nameof(AppSettings.MiniWidgetTaskbarTotals), Current.MiniWidgetTaskbarTotals);
                Current.MiniWidgetHideInFullScreen = GetBool(root, nameof(AppSettings.MiniWidgetHideInFullScreen), Current.MiniWidgetHideInFullScreen);
                Current.MiniWidgetPinned = GetBool(root, nameof(AppSettings.MiniWidgetPinned), Current.MiniWidgetPinned);
                Current.MiniWidgetPosX = GetInt(root, nameof(AppSettings.MiniWidgetPosX), Current.MiniWidgetPosX);
                Current.MiniWidgetPosY = GetInt(root, nameof(AppSettings.MiniWidgetPosY), Current.MiniWidgetPosY);
                Current.MiniWidgetPositionInitialized = GetBool(root, nameof(AppSettings.MiniWidgetPositionInitialized), Current.MiniWidgetPositionInitialized);
                Current.MiniWidgetTransparentSlider = GetInt(root, nameof(AppSettings.MiniWidgetTransparentSlider), Current.MiniWidgetTransparentSlider);
                Current.MiniWidgetTotalMode = GetInt(root, nameof(AppSettings.MiniWidgetTotalMode), Current.MiniWidgetTotalMode);
                Current.MiniWidgetUsageFromDate = GetString(root, nameof(AppSettings.MiniWidgetUsageFromDate), Current.MiniWidgetUsageFromDate);
                Current.NetworkType = GetInt(root, nameof(AppSettings.NetworkType), Current.NetworkType);
                Current.NetworkSpeedFormat = GetInt(root, nameof(AppSettings.NetworkSpeedFormat), Current.NetworkSpeedFormat);
                Current.NetworkSpeedMagnitude = GetInt(root, nameof(AppSettings.NetworkSpeedMagnitude), Current.NetworkSpeedMagnitude);
                Current.NetworkAdapterId = GetString(root, nameof(AppSettings.NetworkAdapterId), Current.NetworkAdapterId);
                Current.NetworkAdapterName = GetString(root, nameof(AppSettings.NetworkAdapterName), Current.NetworkAdapterName);
                Current.HistoryRetentionDays = Models.HistoryRetention.Normalize(
                    GetInt(root, nameof(AppSettings.HistoryRetentionDays), Current.HistoryRetentionDays));
                Current.UsageLimitEnabled = GetBool(root, nameof(AppSettings.UsageLimitEnabled), Current.UsageLimitEnabled);
                Current.UsageLimitProfile = GetString(root, nameof(AppSettings.UsageLimitProfile), Current.UsageLimitProfile);
                Current.UsageLimitAmount = GetDouble(root, nameof(AppSettings.UsageLimitAmount), Current.UsageLimitAmount);
                Current.UsageLimitUnit = GetInt(root, nameof(AppSettings.UsageLimitUnit), Current.UsageLimitUnit);
                Current.UsageLimitDecimalUnits = GetBool(root, nameof(AppSettings.UsageLimitDecimalUnits), Current.UsageLimitDecimalUnits);
                Current.UsageLimitPeriod = GetInt(root, nameof(AppSettings.UsageLimitPeriod), Current.UsageLimitPeriod);
                Current.UsageLimitResetDay = GetInt(root, nameof(AppSettings.UsageLimitResetDay), Current.UsageLimitResetDay);
                Current.UsageLimitWarningEnabled = GetBool(root, nameof(AppSettings.UsageLimitWarningEnabled), Current.UsageLimitWarningEnabled);
                Current.UsageLimitWarningPercent = GetInt(root, nameof(AppSettings.UsageLimitWarningPercent), Current.UsageLimitWarningPercent);
                Current.UsageLimitAlertedKey = GetString(root, nameof(AppSettings.UsageLimitAlertedKey), Current.UsageLimitAlertedKey);
                Current.UsageLimitAlertedLevel = GetInt(root, nameof(AppSettings.UsageLimitAlertedLevel), Current.UsageLimitAlertedLevel);
                Current.StoreUpdateNotifiedVersion = GetString(root, nameof(AppSettings.StoreUpdateNotifiedVersion), Current.StoreUpdateNotifiedVersion);
                Current.StoreUpdateAttemptedVersion = GetString(root, nameof(AppSettings.StoreUpdateAttemptedVersion), Current.StoreUpdateAttemptedVersion);
            }
            catch (Exception ex)
            {
                EventLogger.Error("Error loading settings", ex);
            }
        }
    }

    public static void Save() => Save(filePath);

    /// <summary>
    /// Writes <see cref="Current"/> without making the caller wait for the file: the values are read when the write
    /// runs (on a background task), so a burst of calls ends with the newest values on disk. Saves never overlap with
    /// each other or with <see cref="Save()"/> (all take <c>sync</c>).
    /// </summary>
    public static void SaveInBackground() => backgroundSave.Request();

    /// <summary>The write behind <see cref="Save()"/>, with the path injectable so tests never touch the real file.</summary>
    internal static void Save(string path)
    {
        lock (sync)
        {
            JsonObject root;
            if (File.Exists(path))
            {
                try
                {
                    root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? [];
                }
                catch (Exception ex)
                {
                    EventLogger.Error("Error parsing existing settings file before save; creating new settings root", ex);
                    root = [];
                }
            }
            else
            {
                root = [];
            }

            root[nameof(AppSettings.DarkMode)] = Current.DarkMode;
            root[nameof(AppSettings.Language)] = Current.Language;
            root[nameof(AppSettings.StartWithWin)] = Current.StartWithWin;
            root[nameof(AppSettings.MinimizeOnStart)] = Current.MinimizeOnStart;
            root[nameof(AppSettings.WinPosX)] = Current.WinPosX;
            root[nameof(AppSettings.WinPosY)] = Current.WinPosY;
            root[nameof(AppSettings.WinWidth)] = Current.WinWidth;
            root[nameof(AppSettings.WinHeight)] = Current.WinHeight;
            root[nameof(AppSettings.MainWindowPositionInitialized)] = Current.MainWindowPositionInitialized;
            root[nameof(AppSettings.MiniWidgetVisibility)] = Current.MiniWidgetVisibility;
            root[nameof(AppSettings.MiniWidgetPlacement)] = Current.MiniWidgetPlacement;
            root[nameof(AppSettings.MiniWidgetTaskbarOffset)] = Current.MiniWidgetTaskbarOffset;
            root[nameof(AppSettings.MiniWidgetTaskbarTotals)] = Current.MiniWidgetTaskbarTotals;
            root[nameof(AppSettings.MiniWidgetHideInFullScreen)] = Current.MiniWidgetHideInFullScreen;
            root[nameof(AppSettings.MiniWidgetPinned)] = Current.MiniWidgetPinned;
            root[nameof(AppSettings.MiniWidgetPosX)] = Current.MiniWidgetPosX;
            root[nameof(AppSettings.MiniWidgetPosY)] = Current.MiniWidgetPosY;
            root[nameof(AppSettings.MiniWidgetPositionInitialized)] = Current.MiniWidgetPositionInitialized;
            root[nameof(AppSettings.MiniWidgetTransparentSlider)] = Current.MiniWidgetTransparentSlider;
            root[nameof(AppSettings.MiniWidgetTotalMode)] = Current.MiniWidgetTotalMode;
            root[nameof(AppSettings.MiniWidgetUsageFromDate)] = Current.MiniWidgetUsageFromDate;
            root[nameof(AppSettings.NetworkType)] = Current.NetworkType;
            root[nameof(AppSettings.NetworkSpeedFormat)] = Current.NetworkSpeedFormat;
            root[nameof(AppSettings.NetworkSpeedMagnitude)] = Current.NetworkSpeedMagnitude;
            root[nameof(AppSettings.NetworkAdapterId)] = Current.NetworkAdapterId;
            root[nameof(AppSettings.NetworkAdapterName)] = Current.NetworkAdapterName;
            root[nameof(AppSettings.HistoryRetentionDays)] = Current.HistoryRetentionDays;
            root[nameof(AppSettings.UsageLimitEnabled)] = Current.UsageLimitEnabled;
            root[nameof(AppSettings.UsageLimitProfile)] = Current.UsageLimitProfile;
            root[nameof(AppSettings.UsageLimitAmount)] = Current.UsageLimitAmount;
            root[nameof(AppSettings.UsageLimitUnit)] = Current.UsageLimitUnit;
            root[nameof(AppSettings.UsageLimitDecimalUnits)] = Current.UsageLimitDecimalUnits;
            root[nameof(AppSettings.UsageLimitPeriod)] = Current.UsageLimitPeriod;
            root[nameof(AppSettings.UsageLimitResetDay)] = Current.UsageLimitResetDay;
            root[nameof(AppSettings.UsageLimitWarningEnabled)] = Current.UsageLimitWarningEnabled;
            root[nameof(AppSettings.UsageLimitWarningPercent)] = Current.UsageLimitWarningPercent;
            root[nameof(AppSettings.UsageLimitAlertedKey)] = Current.UsageLimitAlertedKey;
            root[nameof(AppSettings.UsageLimitAlertedLevel)] = Current.UsageLimitAlertedLevel;
            root[nameof(AppSettings.StoreUpdateNotifiedVersion)] = Current.StoreUpdateNotifiedVersion;
            root[nameof(AppSettings.StoreUpdateAttemptedVersion)] = Current.StoreUpdateAttemptedVersion;

            var json = root.ToJsonString(new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(path, json);
        }
    }

    private static bool GetBool(JsonObject root, string key, bool fallback)
    {
        if (!root.TryGetPropertyValue(key, out var node) || node == null)
            return fallback;

        try
        {
            return node.GetValue<bool>();
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Error reading bool setting '{key}'", ex);
            return fallback;
        }
    }

    private static int GetInt(JsonObject root, string key, int fallback)
    {
        if (!root.TryGetPropertyValue(key, out var node) || node == null)
            return fallback;

        try
        {
            return node.GetValue<int>();
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Error reading int setting '{key}'", ex);
            return fallback;
        }
    }

    private static double GetDouble(JsonObject root, string key, double fallback)
    {
        if (!root.TryGetPropertyValue(key, out var node) || node == null)
            return fallback;

        try
        {
            return node.GetValue<double>();
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Error reading number setting '{key}'", ex);
            return fallback;
        }
    }

    private static string GetString(JsonObject root, string key, string fallback)
    {
        if (!root.TryGetPropertyValue(key, out var node) || node == null)
            return fallback;

        try
        {
            return node.GetValue<string>() ?? fallback;
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Error reading string setting '{key}'", ex);
            return fallback;
        }
    }
}
