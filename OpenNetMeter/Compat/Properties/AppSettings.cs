namespace OpenNetMeter.Properties;

public class AppSettings
{
    public bool DarkMode { get; set; }
    // Culture name of one of Localizer.Languages (e.g. "de"); empty = the Windows display language.
    public string Language { get; set; } = string.Empty;
    public bool StartWithWin { get; set; }
    public bool MinimizeOnStart { get; set; } = true;
    public int WinPosX { get; set; }
    public int WinPosY { get; set; }
    public int WinWidth { get; set; } = 900;
    public int WinHeight { get; set; } = 600;
    public bool MainWindowPositionInitialized { get; set; }
    public bool MiniWidgetVisibility { get; set; } = true;
    // ViewModels.MiniWidgetPlacement: in the taskbar (new installs) or floating. A settings file from before the
    // taskbar widget existed keeps the floating widget its user knows (see SettingsManager.Load).
    public int MiniWidgetPlacement { get; set; } = ViewModels.MiniWidgetPlacement.Taskbar;
    // How far the taskbar widget sits from the notification area, in device-independent pixels, after the user
    // dragged it; MiniWidgetPlacement.AutomaticOffset until then.
    public int MiniWidgetTaskbarOffset { get; set; } = ViewModels.MiniWidgetPlacement.AutomaticOffset;
    // Whether the taskbar widget shows the totals next to the speeds.
    public bool MiniWidgetTaskbarTotals { get; set; } = true;
    // Hide the floating widget while a full-screen app covers its monitor. (The taskbar widget always goes with the taskbar.)
    public bool MiniWidgetHideInFullScreen { get; set; } = true;
    public bool MiniWidgetPinned { get; set; }
    public int MiniWidgetPosX { get; set; }
    public int MiniWidgetPosY { get; set; }
    public bool MiniWidgetPositionInitialized { get; set; }
    public int MiniWidgetTransparentSlider { get; set; } = 0;
    // What the widget's total shows: 0 = current session, 1 = usage since MiniWidgetUsageFromDate.
    public int MiniWidgetTotalMode { get; set; } = 0;
    // yyyy-MM-dd; empty = follow today (rolls over at midnight). Independent of the Summary page's date.
    public string MiniWidgetUsageFromDate { get; set; } = string.Empty;

    public int NetworkType { get; set; } = 2;
    public int NetworkSpeedFormat { get; set; } = 0;
    public int NetworkSpeedMagnitude { get; set; } = 0;

    // Pinned network adapter Id; empty = automatic (the adapter Windows routes internet traffic through).
    public string NetworkAdapterId { get; set; } = string.Empty;
    // Last known display name of the pinned adapter, used to label it while it is disconnected.
    public string NetworkAdapterName { get; set; } = string.Empty;

    public int HistoryRetentionDays { get; set; } = Models.HistoryRetention.DefaultDays;

    // Usage limit (see Models.UsageLimit). Profile is an adapter name as stored in the database; empty = none chosen yet.
    public bool UsageLimitEnabled { get; set; }
    public string UsageLimitProfile { get; set; } = string.Empty;
    public double UsageLimitAmount { get; set; } = 50;
    public int UsageLimitUnit { get; set; } = Models.UsageLimit.UnitGigabytes;
    public bool UsageLimitDecimalUnits { get; set; }
    public int UsageLimitPeriod { get; set; } = Models.UsageLimit.PeriodMonthly;
    public int UsageLimitResetDay { get; set; } = 1;
    public bool UsageLimitWarningEnabled { get; set; } = true;
    public int UsageLimitWarningPercent { get; set; } = 80;
    // The highest alert already shown (Models.UsageLimitLevel) and the period and network it was shown for.
    public string UsageLimitAlertedKey { get; set; } = string.Empty;
    public int UsageLimitAlertedLevel { get; set; }

    // Store build (see Services.StoreUpdateService): the update the user was last told about, so each is announced
    // once, and the one last installed without asking, so one that didn't take isn't tried again and again.
    public string StoreUpdateNotifiedVersion { get; set; } = string.Empty;
    public string StoreUpdateAttemptedVersion { get; set; } = string.Empty;
}
