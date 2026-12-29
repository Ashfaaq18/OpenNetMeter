using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Threading;
using OpenNetMeter.Localization;
using OpenNetMeter.Models;
using OpenNetMeter.Services;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.ViewModels;

public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private const string RepositoryUri = "https://github.com/Ashfaaq18/OpenNetMeter";
    private const string PrivacyPolicyUri = "https://github.com/Ashfaaq18/OpenNetMeter/blob/main/PRIVACY.md";

    private readonly MiniWidgetViewModel miniWidgetViewModel;
    private readonly IMiniWidgetService miniWidgetService;
    private readonly IStartupRegistrationService startupRegistrationService;
    private readonly IExternalLinkService externalLinkService;
    private readonly IThemeService themeService;
    private readonly IFileSaveDialogService fileSaveDialogService;
    private readonly INetworkCaptureService networkCaptureService;
    private readonly Dictionary<string, string> adapterNames = new(StringComparer.OrdinalIgnoreCase);
    private AdapterChoice? selectedAdapterChoice;
    private bool isRebuildingAdapterChoices;
    private bool isPinnedAdapterMissing;
    private string missingAdapterId = string.Empty;
    // What the adapter list was last built from, to rebuild its labels when the language changes.
    private IReadOnlyList<NetworkAdapterOption> knownAdapters = [];
    private bool isAdapterListKnown;
    private int adapterRefreshVersion;
    private bool startWithWindows;
    private bool minimizeOnStart;
    private bool darkMode;
    private int selectedLanguageIndex;
    private bool miniWidgetVisible = true;
    private double miniWidgetTransparency = 20;
    private int miniWidgetPlacement;
    private bool miniWidgetTaskbarTotals = true;
    private bool miniWidgetHideInFullScreen = true;
    private int miniWidgetTotalMode;
    private string miniWidgetUsageFromStored = MiniWidgetUsageFrom.FollowToday;
    private int selectedNetworkTargetIndex = 2;
    private int selectedSpeedMagnitudeIndex;
    private int selectedSpeedUnitIndex;
    private bool isCheckingForUpdates;
    private bool isUpdateAvailable;
    // Builds the message in the current language; null when there is none.
    private Func<string>? getUpdateStatusMessage;
    private string downloadUrl = string.Empty;
    private StoreUpdateService? storeUpdates;
    private int selectedRetentionIndex;
    private string foreverRetentionWarning = string.Empty;
    private bool isExporting;
    private bool isConfirmationOpen;
    private string confirmationMessage = string.Empty;
    private Action? pendingConfirm;
    private Action? pendingCancel;

    public SettingsViewModel(MiniWidgetViewModel miniWidgetViewModel, IMiniWidgetService miniWidgetService, IStartupRegistrationService startupRegistrationService, IExternalLinkService externalLinkService, IThemeService themeService, IFileSaveDialogService fileSaveDialogService, IFileRevealService fileRevealService, INetworkCaptureService networkCaptureService)
    {
        ExportStatus = new ExportStatusViewModel(fileRevealService);
        this.miniWidgetViewModel = miniWidgetViewModel;
        this.miniWidgetService = miniWidgetService;
        this.startupRegistrationService = startupRegistrationService;
        this.externalLinkService = externalLinkService;
        this.themeService = themeService;
        this.fileSaveDialogService = fileSaveDialogService;
        this.networkCaptureService = networkCaptureService;
        var settings = SettingsManager.Current;
        startWithWindows = settings.StartWithWin;
        minimizeOnStart = settings.MinimizeOnStart;
        darkMode = settings.DarkMode;
        selectedLanguageIndex = IndexOfLanguage(settings.Language);
        miniWidgetVisible = settings.MiniWidgetVisibility;
        miniWidgetTransparency = settings.MiniWidgetTransparentSlider;
        miniWidgetPlacement = ViewModels.MiniWidgetPlacement.Normalize(settings.MiniWidgetPlacement);
        miniWidgetTaskbarTotals = settings.MiniWidgetTaskbarTotals;
        miniWidgetHideInFullScreen = settings.MiniWidgetHideInFullScreen;
        miniWidgetTotalMode = MiniWidgetUsageFrom.NormalizeMode(settings.MiniWidgetTotalMode);
        miniWidgetUsageFromStored = settings.MiniWidgetUsageFromDate ?? MiniWidgetUsageFrom.FollowToday;
        selectedNetworkTargetIndex = settings.NetworkType;
        selectedSpeedMagnitudeIndex = settings.NetworkSpeedMagnitude;
        selectedSpeedUnitIndex = settings.NetworkSpeedFormat;
        selectedRetentionIndex = HistoryRetention.IndexOf(settings.HistoryRetentionDays);
        if (IsForeverRetentionSelected)
            foreverRetentionWarning = BuildForeverRetentionWarning();

        ResetDataCommand = new RelayCommand(ResetData);
        ExportAllCommand = new RelayCommand(async () => await ExportAllAsync());
        CheckForUpdatesCommand = new RelayCommand(async () => await CheckForUpdatesAsync());
        DownloadUpdateCommand = new RelayCommand(DownloadUpdate);
        OpenRepositoryCommand = new RelayCommand(() => this.externalLinkService.Open(RepositoryUri));
        OpenPrivacyPolicyCommand = new RelayCommand(() => this.externalLinkService.Open(PrivacyPolicyUri));
        OpenSupportCommand = new RelayCommand(() => this.externalLinkService.Open(ExternalLinks.SupportUri));
        ConfirmCommand = new RelayCommand(Confirm);
        CancelConfirmationCommand = new RelayCommand(CancelConfirmation);

        // The saved theme is applied before any window exists (see App), so only changes are applied here.
        this.miniWidgetService.VisibilityChanged += SyncMiniWidgetVisibility;
        this.miniWidgetViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(MiniWidgetViewModel.IsWaitingForTaskbar))
                return;
            OnPropertyChanged(nameof(IsMiniWidgetWaitingForTaskbar));
            OnPropertyChanged(nameof(ShowsFloatingWidgetOptions));
        };
        this.miniWidgetService.RefreshAppearance(darkMode, (int)Math.Round(miniWidgetTransparency));

        // Show Automatic (and any saved pinned adapter) right away. Enumerating adapters reads the WLAN event log,
        // so the real list is loaded when the Settings tab is first opened (MainWindowViewModel.SelectedTabIndex).
        ApplyAdapterChoices([], listIsKnown: false);
    }

    /// <summary>
    /// Startup work that has to wait until network capture is running so it doesn't compete with it. Call once,
    /// on the UI thread, after the capture start has completed.
    /// </summary>
    public void RunDeferredStartupWork()
    {
        // Self-heal the logon task if its exe no longer exists (the install folder moved), or if an
        // older build left Task Scheduler's default three-day execution limit on it (which stops the
        // tray copy after 72 hours). First needed for 0.15.0 -> 0.16.0, where the x86 install in
        // Program Files (x86) is removed.
        if (startWithWindows)
        {
            bool repairMinimized = minimizeOnStart;
            IStartupRegistrationService startupService = startupRegistrationService;
            _ = Task.Run(() => startupService.RepairIfStale(repairMinimized));
        }
    }

    public SettingsViewModel()
        : this(new MiniWidgetViewModel(), new PlaceholderMiniWidgetService(), new PlaceholderStartupRegistrationService(), new NoOpExternalLinkService(), new NoOpThemeService(), new PlaceholderFileSaveDialogService(), new PlaceholderFileRevealService(), new PlaceholderNetworkCaptureService())
    {
    }

    public bool StartWithWindows
    {
        get => startWithWindows;
        set
        {
            if (startWithWindows == value)
                return;

            startWithWindows = value;
            SettingsManager.Current.StartWithWin = value;
            SettingsManager.Save();
            startupRegistrationService.SetEnabled(value, MinimizeOnStart);
            OnPropertyChanged(nameof(StartWithWindows));
            OnPropertyChanged(nameof(CanChangeMinimizeOnStart));
        }
    }

    public bool MinimizeOnStart
    {
        get => minimizeOnStart;
        set
        {
            if (minimizeOnStart == value)
                return;
            minimizeOnStart = value;
            SettingsManager.Current.MinimizeOnStart = value;
            SettingsManager.Save();
            OnPropertyChanged(nameof(MinimizeOnStart));
        }
    }

    public bool CanChangeMinimizeOnStart => !StartWithWindows;

    public bool DarkMode
    {
        get => darkMode;
        set
        {
            if (darkMode == value)
                return;
            darkMode = value;
            SettingsManager.Current.DarkMode = value;
            SettingsManager.Save();
            themeService.ApplyDarkMode(value);
            miniWidgetService.RefreshAppearance(value, (int)Math.Round(MiniWidgetTransparency));
            OnPropertyChanged(nameof(DarkMode));
        }
    }

    /// <summary>"System default" first, then <see cref="Localizer.Languages"/>, each under its own name.</summary>
    public LocalizedOption[] LanguageOptions { get; } =
    [
        new(() => Strings.Settings_LanguageSystem),
        .. Localizer.Languages.Select(language => new LocalizedOption(() => language.NativeName))
    ];

    public int SelectedLanguageIndex
    {
        get => selectedLanguageIndex;
        set
        {
            if (selectedLanguageIndex == value || value < 0 || value >= LanguageOptions.Length)
                return;
            selectedLanguageIndex = value;
            var code = value == 0 ? Localizer.FollowSystem : Localizer.Languages[value - 1].Code;
            SettingsManager.Current.Language = code;
            SettingsManager.Save();
            // Takes effect immediately, here included: MainWindowViewModel calls RefreshLanguage.
            Localizer.Apply(code);
            OnPropertyChanged(nameof(SelectedLanguageIndex));
        }
    }

    // A code this version doesn't know shows as "System default", which is also how Localizer treats it.
    private static int IndexOfLanguage(string code)
    {
        for (int i = 0; i < Localizer.Languages.Count; i++)
        {
            if (string.Equals(Localizer.Languages[i].Code, code, StringComparison.OrdinalIgnoreCase))
                return i + 1;
        }

        return 0;
    }

    /// <summary>Refreshes the texts built here after the app's language changed.</summary>
    public void RefreshLanguage()
    {
        foreach (var option in LanguageOptions.Concat(SpeedMagnitudes).Concat(SpeedUnits).Concat(RetentionOptions))
            option.RefreshText();

        if (IsForeverRetentionSelected)
            foreverRetentionWarning = BuildForeverRetentionWarning();
        OnPropertyChanged(nameof(ForeverRetentionWarning));
        OnPropertyChanged(nameof(UpdateStatusMessage));
        ExportStatus.RefreshLanguage();
        ApplyAdapterChoices(knownAdapters, isAdapterListKnown);
    }

    public bool MiniWidgetVisible
    {
        get => miniWidgetVisible;
        set
        {
            if (miniWidgetVisible == value)
                return;
            miniWidgetVisible = value;
            SettingsManager.Current.MiniWidgetVisibility = value;
            SettingsManager.Save();
            if (value)
                miniWidgetService.Show();
            else
                miniWidgetService.Hide();
            OnPropertyChanged(nameof(MiniWidgetVisible));
        }
    }

    public double MiniWidgetTransparency
    {
        get => miniWidgetTransparency;
        set
        {
            if (miniWidgetTransparency.Equals(value))
                return;
            miniWidgetTransparency = value;
            SettingsManager.Current.MiniWidgetTransparentSlider = (int)Math.Round(value);
            // In the background: the slider sets this for every step of a drag.
            SettingsManager.SaveInBackground();
            miniWidgetService.RefreshAppearance(DarkMode, (int)Math.Round(value));
            OnPropertyChanged(nameof(MiniWidgetTransparency));
        }
    }

    /// <summary><see cref="ViewModels.MiniWidgetPlacement.Taskbar"/> or <see cref="ViewModels.MiniWidgetPlacement.Floating"/>.</summary>
    public int MiniWidgetPlacement
    {
        get => miniWidgetPlacement;
        set
        {
            value = ViewModels.MiniWidgetPlacement.Normalize(value);
            if (miniWidgetPlacement == value)
                return;
            miniWidgetPlacement = value;
            SettingsManager.Current.MiniWidgetPlacement = value;
            SettingsManager.Save();
            miniWidgetService.ApplySettings();
            OnPropertyChanged(nameof(MiniWidgetPlacement));
            OnPropertyChanged(nameof(IsMiniWidgetInTaskbar));
            OnPropertyChanged(nameof(IsMiniWidgetFloating));
            OnPropertyChanged(nameof(ShowsFloatingWidgetOptions));
        }
    }

    /// <summary>The widget is set to the taskbar but floats until the taskbar has room for it.</summary>
    public bool IsMiniWidgetWaitingForTaskbar => miniWidgetViewModel.IsWaitingForTaskbar;

    /// <summary>The options that only a floating widget has, which it also needs while it floats for lack of room.</summary>
    public bool ShowsFloatingWidgetOptions => IsMiniWidgetFloating || IsMiniWidgetWaitingForTaskbar;

    public bool IsMiniWidgetInTaskbar
    {
        get => MiniWidgetPlacement == ViewModels.MiniWidgetPlacement.Taskbar;
        set
        {
            if (value)
                MiniWidgetPlacement = ViewModels.MiniWidgetPlacement.Taskbar;
        }
    }

    public bool IsMiniWidgetFloating
    {
        get => MiniWidgetPlacement == ViewModels.MiniWidgetPlacement.Floating;
        set
        {
            if (value)
                MiniWidgetPlacement = ViewModels.MiniWidgetPlacement.Floating;
        }
    }

    /// <summary>Whether the widget in the taskbar shows the totals next to the speeds.</summary>
    public bool MiniWidgetTaskbarTotals
    {
        get => miniWidgetTaskbarTotals;
        set
        {
            if (miniWidgetTaskbarTotals == value)
                return;
            miniWidgetTaskbarTotals = value;
            SettingsManager.Current.MiniWidgetTaskbarTotals = value;
            SettingsManager.Save();
            miniWidgetViewModel.ShowTaskbarTotals = value;
            OnPropertyChanged(nameof(MiniWidgetTaskbarTotals));
        }
    }

    /// <summary>Whether the floating widget hides while a full-screen app covers its monitor.</summary>
    public bool MiniWidgetHideInFullScreen
    {
        get => miniWidgetHideInFullScreen;
        set
        {
            if (miniWidgetHideInFullScreen == value)
                return;
            miniWidgetHideInFullScreen = value;
            SettingsManager.Current.MiniWidgetHideInFullScreen = value;
            SettingsManager.Save();
            miniWidgetService.ApplySettings();
            OnPropertyChanged(nameof(MiniWidgetHideInFullScreen));
        }
    }

    /// <summary><see cref="MiniWidgetUsageFrom.ModeSession"/> or <see cref="MiniWidgetUsageFrom.ModeUsageFrom"/>.</summary>
    public int MiniWidgetTotalMode
    {
        get => miniWidgetTotalMode;
        set
        {
            value = MiniWidgetUsageFrom.NormalizeMode(value);
            if (miniWidgetTotalMode == value)
                return;
            miniWidgetTotalMode = value;
            SettingsManager.Current.MiniWidgetTotalMode = value;
            SettingsManager.Save();
            OnPropertyChanged(nameof(MiniWidgetTotalMode));
            OnPropertyChanged(nameof(IsMiniWidgetTotalSession));
            OnPropertyChanged(nameof(IsMiniWidgetTotalUsageFrom));
        }
    }

    public bool IsMiniWidgetTotalSession
    {
        get => MiniWidgetTotalMode == MiniWidgetUsageFrom.ModeSession;
        set
        {
            if (value)
                MiniWidgetTotalMode = MiniWidgetUsageFrom.ModeSession;
        }
    }

    public bool IsMiniWidgetTotalUsageFrom
    {
        get => MiniWidgetTotalMode == MiniWidgetUsageFrom.ModeUsageFrom;
        set
        {
            if (value)
                MiniWidgetTotalMode = MiniWidgetUsageFrom.ModeUsageFrom;
        }
    }

    /// <summary>
    /// The date the widget's "Usage from" total counts from, independent of the Summary page.
    /// Choosing today stores "follow today", so it rolls over at midnight.
    /// </summary>
    public DateTimeOffset? MiniWidgetUsageFromDate
    {
        get => EffectiveMiniWidgetUsageFromDate;
        set
        {
            var today = AppClock.Today;
            var chosen = MiniWidgetUsageFrom.Clamp((value ?? today).Date, today, SettingsManager.Current.HistoryRetentionDays);
            SetMiniWidgetUsageFromStored(MiniWidgetUsageFrom.ToStored(chosen, today));
        }
    }

    public DateTime EffectiveMiniWidgetUsageFromDate =>
        MiniWidgetUsageFrom.Resolve(miniWidgetUsageFromStored, AppClock.Today, SettingsManager.Current.HistoryRetentionDays);

    public bool MiniWidgetUsageFromFollowsToday => MiniWidgetUsageFrom.IsFollowToday(miniWidgetUsageFromStored);

    private void SetMiniWidgetUsageFromStored(string stored)
    {
        if (string.Equals(miniWidgetUsageFromStored, stored, StringComparison.Ordinal))
        {
            // The DatePicker may hold an unclamped value; push the effective date back to it.
            OnPropertyChanged(nameof(MiniWidgetUsageFromDate));
            return;
        }

        miniWidgetUsageFromStored = stored;
        SettingsManager.Current.MiniWidgetUsageFromDate = stored;
        SettingsManager.Save();
        OnPropertyChanged(nameof(MiniWidgetUsageFromDate));
    }

    /// <summary>Re-applies the retention limit to the widget's date after history was shortened.</summary>
    private void ClampMiniWidgetUsageFromDate()
    {
        if (MiniWidgetUsageFromFollowsToday)
            return;

        SetMiniWidgetUsageFromStored(MiniWidgetUsageFrom.ToStored(EffectiveMiniWidgetUsageFromDate, AppClock.Today));
    }

    public int SelectedNetworkTargetIndex
    {
        get => selectedNetworkTargetIndex;
        set
        {
            if (selectedNetworkTargetIndex == value)
                return;
            selectedNetworkTargetIndex = value;
            SettingsManager.Current.NetworkType = value;
            SettingsManager.Save();
            OnPropertyChanged(nameof(SelectedNetworkTargetIndex));
            OnPropertyChanged(nameof(IsNetworkTargetPrivate));
            OnPropertyChanged(nameof(IsNetworkTargetPublic));
            OnPropertyChanged(nameof(IsNetworkTargetBoth));
        }
    }

    public bool IsNetworkTargetPrivate
    {
        get => SelectedNetworkTargetIndex == 0;
        set
        {
            if (value)
                SelectedNetworkTargetIndex = 0;
        }
    }

    public bool IsNetworkTargetPublic
    {
        get => SelectedNetworkTargetIndex == 1;
        set
        {
            if (value)
                SelectedNetworkTargetIndex = 1;
        }
    }

    public bool IsNetworkTargetBoth
    {
        get => SelectedNetworkTargetIndex == 2;
        set
        {
            if (value)
                SelectedNetworkTargetIndex = 2;
        }
    }

    public LocalizedOption[] SpeedMagnitudes { get; } =
    [
        new(() => Strings.Settings_MagnitudeAuto),
        new(() => Strings.Settings_MagnitudeKilo),
        new(() => Strings.Settings_MagnitudeMega),
        new(() => Strings.Settings_MagnitudeGiga)
    ];

    public int SelectedSpeedMagnitudeIndex
    {
        get => selectedSpeedMagnitudeIndex;
        set
        {
            if (selectedSpeedMagnitudeIndex == value)
                return;
            selectedSpeedMagnitudeIndex = value;
            SettingsManager.Current.NetworkSpeedMagnitude = value;
            SettingsManager.Save();
            OnPropertyChanged(nameof(SelectedSpeedMagnitudeIndex));
        }
    }

    public LocalizedOption[] SpeedUnits { get; } =
    [
        new(() => Strings.Settings_UnitBits),
        new(() => Strings.Settings_UnitBytes)
    ];

    public int SelectedSpeedUnitIndex
    {
        get => selectedSpeedUnitIndex;
        set
        {
            if (selectedSpeedUnitIndex == value)
                return;
            selectedSpeedUnitIndex = value;
            SettingsManager.Current.NetworkSpeedFormat = value;
            SettingsManager.Save();
            OnPropertyChanged(nameof(SelectedSpeedUnitIndex));
        }
    }

    public ObservableCollection<AdapterChoice> AdapterChoices { get; } = [];

    public AdapterChoice? SelectedAdapterChoice
    {
        get => selectedAdapterChoice;
        set
        {
            // The ComboBox clears its selection while the list is rebuilt; ApplyAdapterChoices restores it.
            if (isRebuildingAdapterChoices)
                return;

            if (value == null)
            {
                // Nothing to save; snap the ComboBox back to the current choice.
                OnPropertyChanged(nameof(SelectedAdapterChoice));
                return;
            }

            if (Equals(selectedAdapterChoice, value))
                return;

            selectedAdapterChoice = value;

            // An empty Id is Automatic. For a pinned adapter keep its real display name,
            // not the "(not connected)" label, so it can be shown again later.
            var settings = SettingsManager.Current;
            settings.NetworkAdapterId = value.Id;
            settings.NetworkAdapterName = value.Id.Length == 0
                ? string.Empty
                : adapterNames.GetValueOrDefault(value.Id, value.Label);
            SettingsManager.Save();

            IsPinnedAdapterMissing = value.Id.Length > 0 &&
                string.Equals(value.Id, missingAdapterId, StringComparison.OrdinalIgnoreCase);
            OnPropertyChanged(nameof(SelectedAdapterChoice));

            // Takes effect immediately: the capture service switches adapters or disconnects.
            networkCaptureService.RefreshAdapterSelection();
        }
    }

    /// <summary>
    /// True when a pinned adapter is saved but isn't currently available, i.e. the
    /// "(not connected)" choice is the selected one. Nothing is counted in that state.
    /// </summary>
    public bool IsPinnedAdapterMissing
    {
        get => isPinnedAdapterMissing;
        private set
        {
            if (isPinnedAdapterMissing == value)
                return;
            isPinnedAdapterMissing = value;
            OnPropertyChanged(nameof(IsPinnedAdapterMissing));
        }
    }

    /// <summary>
    /// Reloads the adapter list. Enumeration runs off the UI thread; the collection is rebuilt on it.
    /// </summary>
    public async void RefreshAdapterChoices()
    {
        // Only the latest refresh may rebuild the list, so a slow earlier one can't overwrite it.
        int version = ++adapterRefreshVersion;
        try
        {
            var adapters = await Task.Run(networkCaptureService.GetAvailableAdapters);
            Dispatcher.UIThread.Post(() =>
            {
                if (version == adapterRefreshVersion)
                    ApplyAdapterChoices(adapters, listIsKnown: true);
            });
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to refresh network adapter list", ex);
        }
    }

    /// <param name="listIsKnown">
    /// False for the placeholder list shown before the adapters were enumerated. A saved pinned adapter is then
    /// listed under its saved name rather than flagged "(not connected)", which isn't known yet.
    /// </param>
    private void ApplyAdapterChoices(IReadOnlyList<NetworkAdapterOption> adapters, bool listIsKnown)
    {
        knownAdapters = adapters;
        isAdapterListKnown = listIsKnown;

        var settings = SettingsManager.Current;
        var savedId = settings.NetworkAdapterId ?? string.Empty;

        var choices = new List<AdapterChoice> { new(string.Empty, Strings.Settings_AdapterAutomatic) };
        adapterNames.Clear();
        foreach (var adapter in adapters)
        {
            choices.Add(new AdapterChoice(adapter.Id, adapter.DisplayName));
            adapterNames[adapter.Id] = adapter.DisplayName;
        }

        // A pinned adapter that isn't available stays selectable so the saved choice isn't lost.
        bool isPinnedAdapterListed = savedId.Length > 0 && adapterNames.ContainsKey(savedId);
        bool isMissing = listIsKnown && savedId.Length > 0 && !isPinnedAdapterListed;
        missingAdapterId = isMissing ? savedId : string.Empty;
        if (savedId.Length > 0 && !isPinnedAdapterListed)
        {
            var name = string.IsNullOrWhiteSpace(settings.NetworkAdapterName) ? savedId : settings.NetworkAdapterName;
            adapterNames[savedId] = name;
            choices.Add(new AdapterChoice(savedId, isMissing ? Localizer.Format(Strings.Settings_AdapterNotConnected, name) : name));
        }

        var selected = choices.FirstOrDefault(c => string.Equals(c.Id, savedId, StringComparison.OrdinalIgnoreCase)) ?? choices[0];

        if (AdapterChoices.SequenceEqual(choices))
        {
            // Same Ids and labels: leave the collection alone, because rebuilding it closes an open dropdown.
            selected = AdapterChoices[choices.IndexOf(selected)];
            bool selectionChanged = !ReferenceEquals(selectedAdapterChoice, selected);
            selectedAdapterChoice = selected;
            if (selectionChanged)
                OnPropertyChanged(nameof(SelectedAdapterChoice));
        }
        else
        {
            isRebuildingAdapterChoices = true;
            try
            {
                AdapterChoices.Clear();
                foreach (var choice in choices)
                    AdapterChoices.Add(choice);

                selectedAdapterChoice = selected;
            }
            finally
            {
                isRebuildingAdapterChoices = false;
            }

            OnPropertyChanged(nameof(SelectedAdapterChoice));
        }

        IsPinnedAdapterMissing = isMissing;
    }

    public LocalizedOption[] RetentionOptions { get; } = HistoryRetention.Options.Select(o => new LocalizedOption(o.GetLabel)).ToArray();

    public int SelectedRetentionIndex
    {
        get => selectedRetentionIndex;
        set
        {
            if (selectedRetentionIndex == value || value < 0 || value >= HistoryRetention.Options.Length)
                return;

            if (IsConfirmationOpen)
            {
                // Keyboard input can still reach the ComboBox behind the overlay; snap it back.
                OnPropertyChanged(nameof(SelectedRetentionIndex));
                return;
            }

            selectedRetentionIndex = value;
            NotifyRetentionSelectionChanged();

            var (getLabel, newDays) = HistoryRetention.Options[value];
            if (!HistoryRetention.IsShorter(newDays, SettingsManager.Current.HistoryRetentionDays))
            {
                SaveRetention(newDays);
                return;
            }

            OpenConfirmation(
                Localizer.Format(Strings.Confirm_ShortenRetention, getLabel()),
                onConfirm: () =>
                {
                    SaveRetention(newDays);
                    ClampMiniWidgetUsageFromDate();
                    RetentionShortened?.Invoke();
                },
                onCancel: () =>
                {
                    selectedRetentionIndex = HistoryRetention.IndexOf(SettingsManager.Current.HistoryRetentionDays);
                    NotifyRetentionSelectionChanged();
                });
        }
    }

    public bool IsForeverRetentionSelected =>
        HistoryRetention.Options[selectedRetentionIndex].Days == HistoryRetention.Forever;

    public string ForeverRetentionWarning => foreverRetentionWarning;

    // Stats the database files, so it is computed when the selection changes rather than on every read.
    private static string BuildForeverRetentionWarning() =>
        Localizer.Format(
            Strings.Settings_RetentionForeverWarning,
            ByteSizeFormatter.FormatBytes(UsageDatabase.GetDatabaseSizeBytes()));

    public ExportStatusViewModel ExportStatus { get; }

    public UsageLimitSettingsViewModel UsageLimit { get; } = new();

    public string VersionText { get; } = FormatVersion(Assembly.GetExecutingAssembly().GetName().Version);

    public bool IsCheckingForUpdates
    {
        get => isCheckingForUpdates;
        private set
        {
            if (isCheckingForUpdates == value)
                return;
            isCheckingForUpdates = value;
            OnPropertyChanged(nameof(IsCheckingForUpdates));
        }
    }

    public bool IsUpdateAvailable
    {
        get => isUpdateAvailable;
        private set
        {
            if (isUpdateAvailable == value)
                return;
            isUpdateAvailable = value;
            OnPropertyChanged(nameof(IsUpdateAvailable));
        }
    }

    public string UpdateStatusMessage => getUpdateStatusMessage?.Invoke() ?? string.Empty;

    private void SetUpdateStatus(Func<string>? getMessage)
    {
        getUpdateStatusMessage = getMessage;
        OnPropertyChanged(nameof(UpdateStatusMessage));
    }

    public bool IsConfirmationOpen
    {
        get => isConfirmationOpen;
        private set
        {
            if (isConfirmationOpen == value)
                return;
            isConfirmationOpen = value;
            OnPropertyChanged(nameof(IsConfirmationOpen));
        }
    }

    public string ConfirmationMessage
    {
        get => confirmationMessage;
        private set
        {
            if (confirmationMessage == value)
                return;
            confirmationMessage = value;
            OnPropertyChanged(nameof(ConfirmationMessage));
        }
    }

    // A Store (MSIX) build is updated through the Microsoft Store (see StoreUpdateService), never from GitHub.
    public bool ShowUpdateCheck => storeUpdates != null || !AppPackage.IsPackaged;

    /// <summary>True when updates come from the Microsoft Store, which installs them itself.</summary>
    public bool IsStoreUpdate => storeUpdates != null;

    /// <summary>Makes the update row show, and act on, the Store's updates. Call once, on the UI thread.</summary>
    internal void AttachStoreUpdates(StoreUpdateService updates)
    {
        storeUpdates = updates;
        updates.Changed += ApplyStoreUpdateStatus;
        OnPropertyChanged(nameof(ShowUpdateCheck));
        OnPropertyChanged(nameof(IsStoreUpdate));
        ApplyStoreUpdateStatus();
    }

    private void ApplyStoreUpdateStatus()
    {
        if (storeUpdates is not { } updates)
            return;

        string version = FormatVersion(updates.AvailableVersion);
        IsCheckingForUpdates = updates.Status is StoreUpdateStatus.Checking or StoreUpdateStatus.Installing;
        IsUpdateAvailable = updates.Status is StoreUpdateStatus.Available or StoreUpdateStatus.InstallFailed;
        Func<string>? message = updates.Status switch
        {
            StoreUpdateStatus.Checking => () => Strings.Update_Checking,
            StoreUpdateStatus.UpToDate => () => Strings.Update_UpToDate,
            StoreUpdateStatus.Available => () => Localizer.Format(Strings.Update_Available, version),
            StoreUpdateStatus.Installing => () => Strings.Update_Installing,
            StoreUpdateStatus.InstallFailed => () => Strings.Update_InstallFailed,
            StoreUpdateStatus.CheckFailed => () => Strings.Update_CheckFailed,
            _ => null,
        };
        SetUpdateStatus(message);
    }

    private async Task InstallStoreUpdateAsync(StoreUpdateService updates)
    {
        await updates.InstallAsync();
        // The Store's dialog could not do it; its page for the app can.
        if (updates.Status == StoreUpdateStatus.InstallFailed)
            externalLinkService.Open(ExternalLinks.StoreProductUri);
    }

    public ICommand ResetDataCommand { get; }
    public ICommand ExportAllCommand { get; }
    public ICommand CheckForUpdatesCommand { get; }
    public ICommand DownloadUpdateCommand { get; }
    public ICommand OpenRepositoryCommand { get; }
    public ICommand OpenPrivacyPolicyCommand { get; }
    public ICommand OpenSupportCommand { get; }
    public ICommand ConfirmCommand { get; }
    public ICommand CancelConfirmationCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? DeleteAllDataConfirmed;
    public event Action? RetentionShortened;

    public void SyncMiniWidgetVisibility(bool isVisible)
    {
        if (miniWidgetVisible == isVisible)
            return;

        miniWidgetVisible = isVisible;
        SettingsManager.Current.MiniWidgetVisibility = isVisible;
        SettingsManager.Save();
        OnPropertyChanged(nameof(MiniWidgetVisible));
    }

    private void ResetData()
    {
        if (IsConfirmationOpen)
            return;

        OpenConfirmation(
            Strings.Confirm_DeleteAll,
            onConfirm: () => DeleteAllDataConfirmed?.Invoke());
    }

    private void NotifyRetentionSelectionChanged()
    {
        if (IsForeverRetentionSelected)
            foreverRetentionWarning = BuildForeverRetentionWarning();

        OnPropertyChanged(nameof(SelectedRetentionIndex));
        OnPropertyChanged(nameof(IsForeverRetentionSelected));
        OnPropertyChanged(nameof(ForeverRetentionWarning));
    }

    private static string FormatVersion(Version? version) =>
        version == null ? string.Empty : $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";

    private static void SaveRetention(int days)
    {
        SettingsManager.Current.HistoryRetentionDays = days;
        SettingsManager.Save();
    }

    private async Task ExportAllAsync()
    {
        if (isExporting)
            return;

        isExporting = true;
        ExportStatus.Clear();
        try
        {
            string? path = await fileSaveDialogService.PickSavePathAsync(
                Strings.Settings_ExportData,
                $"OpenNetMeter-usage-{AppClock.Today:yyyyMMdd}",
                UsageExporter.FileTypes);
            if (string.IsNullOrWhiteSpace(path))
                return;

            ExportStatus.ShowProgress();
            int count = await UsageExporter.ExportAsync(UsageDatabase.ResolveDatabasePath(), path);
            ExportStatus.ShowSuccess(count, path);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Error exporting usage data", ex);
            ExportStatus.ShowError();
        }
        finally
        {
            isExporting = false;
        }
    }

    private async Task CheckForUpdatesAsync()
    {
        if (storeUpdates != null)
        {
            await storeUpdates.CheckAsync(automatic: false);
            return;
        }

        if (!ShowUpdateCheck)
            return;

        IsCheckingForUpdates = true;
        SetUpdateStatus(() => Strings.Update_Checking);
        IsUpdateAvailable = false;
        downloadUrl = string.Empty;
        Func<string>? statusMessage = null;

        const int minDisplayTimeMs = 2000;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            (Version? latestVersion, string? nextDownloadUrl) = await UpdateChecker.CheckForUpdatesAsync();
            if (latestVersion != null && nextDownloadUrl != null)
            {
                Version? currentVersion = Assembly.GetExecutingAssembly()?.GetName()?.Version;
                if (currentVersion != null && latestVersion > currentVersion)
                {
                    downloadUrl = nextDownloadUrl;
                    statusMessage = () => Localizer.Format(Strings.Update_Available, latestVersion);
                    IsUpdateAvailable = true;
                }
                else
                {
                    statusMessage = () => Strings.Update_UpToDate;
                }
            }
            else
            {
                statusMessage = () => Strings.Update_CheckFailed;
            }
        }
        catch (Exception ex)
        {
            statusMessage = () => Strings.Update_CheckFailed;
            EventLogger.Error("Error checking for updates", ex);
        }
        finally
        {
            stopwatch.Stop();

            int remainingTime = minDisplayTimeMs - (int)stopwatch.ElapsedMilliseconds;
            if (remainingTime > 0)
            {
                await Task.Delay(remainingTime);
            }

            IsCheckingForUpdates = false;
            SetUpdateStatus(statusMessage);
        }
    }

    private void DownloadUpdate()
    {
        if (storeUpdates != null)
        {
            _ = InstallStoreUpdateAsync(storeUpdates);
            return;
        }

        if (!ShowUpdateCheck)
            return;

        if (string.IsNullOrWhiteSpace(downloadUrl))
        {
            SetUpdateStatus(() => Strings.Update_NoDownload);
            return;
        }

        try
        {
            externalLinkService.Open(downloadUrl);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Error launching update download URL", ex);
            SetUpdateStatus(() => Strings.Update_OpenFailed);
        }
    }

    private void OpenConfirmation(string message, Action onConfirm, Action? onCancel = null)
    {
        pendingConfirm = onConfirm;
        pendingCancel = onCancel;
        ConfirmationMessage = message;
        IsConfirmationOpen = true;
    }

    private void Confirm()
    {
        var action = pendingConfirm;
        CloseConfirmation();
        action?.Invoke();
    }

    private void CancelConfirmation()
    {
        var action = pendingCancel;
        CloseConfirmation();
        action?.Invoke();
    }

    private void CloseConfirmation()
    {
        pendingConfirm = null;
        pendingCancel = null;
        IsConfirmationOpen = false;
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private sealed class NoOpExternalLinkService : IExternalLinkService
    {
        public void Open(string uri)
        {
        }
    }
}

