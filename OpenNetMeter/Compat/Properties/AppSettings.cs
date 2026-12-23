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
}
