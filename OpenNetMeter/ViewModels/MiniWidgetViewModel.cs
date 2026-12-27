using System;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using OpenNetMeter.Localization;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.ViewModels;

public sealed class MiniWidgetViewModel : INotifyPropertyChanged
{
    private static readonly Bitmap PinLightImage = LoadBitmap("avares://OpenNetMeter/Assets/pin/pin.png");
    private static readonly Bitmap PinDarkImage = LoadBitmap("avares://OpenNetMeter/Assets/pin/pin-dark.png");
    private static readonly Bitmap UnpinLightImage = LoadBitmap("avares://OpenNetMeter/Assets/pin/unpin.png");
    private static readonly Bitmap UnpinDarkImage = LoadBitmap("avares://OpenNetMeter/Assets/pin/unpin-dark.png");

    private string downloadSpeedText = "35.2 Mbps";
    private string uploadSpeedText = "4.8 Mbps";
    private string totalDownloadText = "1.24 GB";
    private string totalUploadText = "98.4 MB";
    private string totalLabel = Strings.Widget_TotalLabel;
    private string totalToolTip = Strings.Widget_CurrentSession;
    private bool isUsageFromTotal;
    private bool isUsageLimitWarning;
    private bool isUsageLimitReached;
    private string? usageLimitToolTip;
    private string usageFromMenuHeader = Strings.Widget_UsageFromToday;
    private Action<bool> selectUsageFromTotal = _ => { };
    private string backgroundColor = "#cc252525";
    private bool isPinned;
    private bool darkMode;
    private ICommand togglePinnedCommand;
    private bool isInTaskbar;
    private bool isWaitingForTaskbar;
    private bool isTaskbarVertical;
    private bool showTaskbarTotals;
    private Action<bool> selectTaskbarPlacement = _ => { };

    public string DownloadSpeedText
    {
        get => downloadSpeedText;
        set
        {
            if (downloadSpeedText == value)
                return;
            downloadSpeedText = value;
            OnPropertyChanged(nameof(DownloadSpeedText));
            OnPropertyChanged(nameof(DownloadSpeedValue));
            OnPropertyChanged(nameof(DownloadSpeedUnit));
            OnPropertyChanged(nameof(TaskbarToolTip));
        }
    }

    public string UploadSpeedText
    {
        get => uploadSpeedText;
        set
        {
            if (uploadSpeedText == value)
                return;
            uploadSpeedText = value;
            OnPropertyChanged(nameof(UploadSpeedText));
            OnPropertyChanged(nameof(UploadSpeedValue));
            OnPropertyChanged(nameof(UploadSpeedUnit));
            OnPropertyChanged(nameof(TaskbarToolTip));
        }
    }

    /// <summary>Download total: the current session, or usage since the widget's chosen date.</summary>
    public string TotalDownloadText
    {
        get => totalDownloadText;
        set
        {
            if (totalDownloadText == value)
                return;
            totalDownloadText = value;
            OnPropertyChanged(nameof(TotalDownloadText));
            OnPropertyChanged(nameof(TaskbarToolTip));
        }
    }

    /// <summary>Upload total: the current session, or usage since the widget's chosen date.</summary>
    public string TotalUploadText
    {
        get => totalUploadText;
        set
        {
            if (totalUploadText == value)
                return;
            totalUploadText = value;
            OnPropertyChanged(nameof(TotalUploadText));
            OnPropertyChanged(nameof(TaskbarToolTip));
        }
    }

    public string TotalLabel
    {
        get => totalLabel;
        set
        {
            if (totalLabel == value)
                return;
            totalLabel = value;
            OnPropertyChanged(nameof(TotalLabel));
        }
    }

    public string TotalToolTip
    {
        get => totalToolTip;
        set
        {
            if (totalToolTip == value)
                return;
            totalToolTip = value;
            OnPropertyChanged(nameof(TotalToolTip));
            OnPropertyChanged(nameof(TaskbarToolTip));
        }
    }

    /// <summary>The download speed's number alone ("35.2"), for a taskbar too narrow for number and unit on one line.</summary>
    public string DownloadSpeedValue => SplitValueAndUnit(downloadSpeedText).Value;

    public string DownloadSpeedUnit => SplitValueAndUnit(downloadSpeedText).Unit;

    public string UploadSpeedValue => SplitValueAndUnit(uploadSpeedText).Value;

    public string UploadSpeedUnit => SplitValueAndUnit(uploadSpeedText).Unit;

    /// <summary>
    /// Everything the widget knows, for the widget in the taskbar: it has no room for labels, and can be set to
    /// leave the totals out.
    /// </summary>
    public string TaskbarToolTip
    {
        get
        {
            var text = $"↓ {downloadSpeedText}   ↑ {uploadSpeedText}\n{totalToolTip}: ↓ {totalDownloadText}   ↑ {totalUploadText}";
            return usageLimitToolTip == null ? text : $"{text}\n{usageLimitToolTip}";
        }
    }

    /// <summary>The widget is in the taskbar, not floating.</summary>
    public bool IsInTaskbar => isInTaskbar;

    /// <summary>The widget is set to the taskbar but floats, because the taskbar has no room for it right now.</summary>
    public bool IsWaitingForTaskbar => isWaitingForTaskbar;

    public void SetPlacement(bool inTaskbar, bool waitingForTaskbar)
    {
        if (isInTaskbar == inTaskbar && isWaitingForTaskbar == waitingForTaskbar)
            return;
        isInTaskbar = inTaskbar;
        isWaitingForTaskbar = waitingForTaskbar;
        OnPropertyChanged(nameof(IsInTaskbar));
        OnPropertyChanged(nameof(IsWaitingForTaskbar));
        OnPropertyChanged(nameof(PlacementMenuHeader));
    }

    /// <summary>The taskbar is on the left or right screen edge, where the widget stacks its texts.</summary>
    public bool IsTaskbarVertical
    {
        get => isTaskbarVertical;
        set
        {
            if (isTaskbarVertical == value)
                return;
            isTaskbarVertical = value;
            OnPropertyChanged(nameof(IsTaskbarVertical));
        }
    }

    /// <summary>Whether the widget in the taskbar shows the totals next to the speeds.</summary>
    public bool ShowTaskbarTotals
    {
        get => showTaskbarTotals;
        set
        {
            if (showTaskbarTotals == value)
                return;
            showTaskbarTotals = value;
            OnPropertyChanged(nameof(ShowTaskbarTotals));
        }
    }

    public string OpenMenuHeader => Strings.Widget_Open;
    public string PlacementMenuHeader =>
        isInTaskbar ? Strings.Widget_MakeFloating
        : isWaitingForTaskbar ? Strings.Widget_KeepFloating
        : Strings.Widget_MoveToTaskbar;
    public string TaskbarNoRoomMenuHeader => Strings.Widget_TaskbarNoRoom;
    public string HideMenuHeader => Strings.Widget_Hide;
    public string SessionMenuHeader => Strings.Widget_CurrentSession;
    public string ChooseDateMenuHeader => Strings.Widget_ChooseDate;

    public string UsageFromMenuHeader
    {
        get => usageFromMenuHeader;
        set
        {
            if (usageFromMenuHeader == value)
                return;
            usageFromMenuHeader = value;
            OnPropertyChanged(nameof(UsageFromMenuHeader));
        }
    }

    /// <summary>
    /// Whether the totals show usage since a date (true) or the current session (false).
    /// Setting it from the context menu asks the owner to change the saved mode, which then calls
    /// <see cref="SetUsageFromTotal"/> to reflect it here.
    /// </summary>
    public bool IsUsageFromTotal
    {
        get => isUsageFromTotal;
        set
        {
            if (isUsageFromTotal == value)
                return;
            selectUsageFromTotal(value);
        }
    }

    public bool IsSessionTotal
    {
        get => !isUsageFromTotal;
        set
        {
            if (isUsageFromTotal != value)
                return;
            selectUsageFromTotal(!value);
        }
    }

    public void SetUsageFromTotal(bool value)
    {
        if (isUsageFromTotal == value)
            return;
        isUsageFromTotal = value;
        OnPropertyChanged(nameof(IsUsageFromTotal));
        OnPropertyChanged(nameof(IsSessionTotal));
    }

    /// <summary>The usage limit's early warning is on (amber border).</summary>
    public bool IsUsageLimitWarning => isUsageLimitWarning;

    /// <summary>The usage limit has been reached (red border).</summary>
    public bool IsUsageLimitReached => isUsageLimitReached;

    /// <summary>Says why the border is coloured; null (no tooltip) while it isn't.</summary>
    public string? UsageLimitToolTip => usageLimitToolTip;

    /// <param name="text">What to tell the user; empty when there is nothing to warn about.</param>
    /// <param name="reached">Whether the limit itself was reached, rather than its early warning.</param>
    public void SetUsageLimitWarning(string text, bool reached)
    {
        var toolTip = text.Length == 0 ? null : text;
        if (usageLimitToolTip == toolTip && isUsageLimitReached == reached)
            return;

        usageLimitToolTip = toolTip;
        isUsageLimitWarning = toolTip != null && !reached;
        isUsageLimitReached = toolTip != null && reached;
        OnPropertyChanged(nameof(UsageLimitToolTip));
        OnPropertyChanged(nameof(TaskbarToolTip));
        OnPropertyChanged(nameof(IsUsageLimitWarning));
        OnPropertyChanged(nameof(IsUsageLimitReached));
    }

    public bool IsPinned
    {
        get => isPinned;
        set
        {
            if (isPinned == value)
                return;
            isPinned = value;
            SettingsManager.Current.MiniWidgetPinned = value;
            SettingsManager.Save();
            OnPropertyChanged(nameof(IsPinned));
            OnPropertyChanged(nameof(PinIconSource));
            OnPropertyChanged(nameof(PinToolTip));
        }
    }

    public string BackgroundColor
    {
        get => backgroundColor;
        private set
        {
            if (backgroundColor == value)
                return;
            backgroundColor = value;
            OnPropertyChanged(nameof(BackgroundColor));
        }
    }

    public IImage PinIconSource => IsPinned
        ? (darkMode ? UnpinDarkImage : UnpinLightImage)
        : (darkMode ? PinDarkImage : PinLightImage);

    public string PinToolTip => IsPinned ? Strings.Widget_Unpin : Strings.Widget_Pin;

    public ICommand OpenMainWindowCommand { get; private set; } = new RelayCommand(() => { });
    public ICommand HideWidgetCommand { get; private set; } = new RelayCommand(() => { });
    public ICommand ChooseUsageFromDateCommand { get; private set; } = new RelayCommand(() => { });
    public ICommand TogglePinnedCommand => togglePinnedCommand;
    public ICommand TogglePlacementCommand { get; }

    public MiniWidgetViewModel()
    {
        togglePinnedCommand = new RelayCommand(() => IsPinned = !IsPinned);
        TogglePlacementCommand = new RelayCommand(() => selectTaskbarPlacement(
            MiniWidgetPlacement.NextFromMenu(isInTaskbar, isWaitingForTaskbar) == MiniWidgetPlacement.Taskbar));
        isPinned = SettingsManager.Current.MiniWidgetPinned;
        showTaskbarTotals = SettingsManager.Current.MiniWidgetTaskbarTotals;
        RefreshBackground(SettingsManager.Current.DarkMode, SettingsManager.Current.MiniWidgetTransparentSlider);
    }

    public void SetActions(Action openMainWindow, Action hideWidget)
    {
        OpenMainWindowCommand = new RelayCommand(openMainWindow);
        HideWidgetCommand = new RelayCommand(hideWidget);
        OnPropertyChanged(nameof(OpenMainWindowCommand));
        OnPropertyChanged(nameof(HideWidgetCommand));
    }

    /// <summary>Wires the context-menu total options to the owner that persists them.</summary>
    public void SetTotalActions(Action<bool> selectUsageFromTotal, Action chooseUsageFromDate)
    {
        this.selectUsageFromTotal = selectUsageFromTotal;
        ChooseUsageFromDateCommand = new RelayCommand(chooseUsageFromDate);
        OnPropertyChanged(nameof(ChooseUsageFromDateCommand));
    }

    /// <summary>Wires the context menu's "Move to taskbar" / "Make floating" / "Keep floating" to the owner that persists the choice.</summary>
    public void SetPlacementAction(Action<bool> selectTaskbarPlacement)
    {
        this.selectTaskbarPlacement = selectTaskbarPlacement;
    }

    public void RefreshBackground(bool darkMode, int transparency)
    {
        var clampedTransparency = Math.Clamp(transparency, 0, 100);
        var alpha = ((100 - clampedTransparency) * 255) / 100;
        this.darkMode = darkMode;
        BackgroundColor = darkMode
            ? $"#{alpha:x2}252525"
            : $"#{alpha:x2}f1f1f1";
        OnPropertyChanged(nameof(PinIconSource));
    }

    /// <summary>
    /// Refreshes the texts built here after the app's language changed. The totals' texts come from
    /// <see cref="MiniWidgetSync"/>.
    /// </summary>
    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(PinToolTip));
        OnPropertyChanged(nameof(OpenMenuHeader));
        OnPropertyChanged(nameof(HideMenuHeader));
        OnPropertyChanged(nameof(PlacementMenuHeader));
        OnPropertyChanged(nameof(TaskbarNoRoomMenuHeader));
        OnPropertyChanged(nameof(SessionMenuHeader));
        OnPropertyChanged(nameof(ChooseDateMenuHeader));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Splits a formatted speed such as "35.2Mbps" or "1.5 MB/s" into its number and its unit. The unit starts at the
    /// first letter; a text without one is all number.
    /// </summary>
    internal static (string Value, string Unit) SplitValueAndUnit(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsLetter(text[i]))
                return (text[..i].Trim(), text[i..].Trim());
        }

        return (text.Trim(), string.Empty);
    }

    private static Bitmap LoadBitmap(string assetUri)
    {
        try
        {
            using var assetStream = AssetLoader.Open(new Uri(assetUri));
            return new Bitmap(assetStream);
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Failed to load mini widget pin asset '{assetUri}'", ex);
            throw;
        }
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

