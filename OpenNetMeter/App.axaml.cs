using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Data.Sqlite;
using OpenNetMeter.Models;
using OpenNetMeter.Localization;
using OpenNetMeter.Services;
using OpenNetMeter.ViewModels;
using OpenNetMeter.Views;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;

namespace OpenNetMeter;

public partial class App : Application
{
    private static bool unhandledHandlersRegistered;
    // The Fluent theme's font for every window, popup and tooltip.
    private const string ThemeFontKey = "ContentControlThemeFontFamily";

    private ResourceDictionary? localizedTexts;

    /// <summary>
    /// How long after the capture start a /StartMinimized launch waits before pre-warming the main window: long enough
    /// that startup (widget, tray icon, capture, database) is done and the machine is idle again.
    /// </summary>
    private static readonly TimeSpan PreWarmDelay = TimeSpan.FromSeconds(3);

    /// <summary>How long an exit the user asked for (tray menu, installer) waits for <see cref="SaveOnExit"/>.</summary>
    private static readonly TimeSpan ExitSaveTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The same when Windows ends the session. Windows treats an app that hasn't answered its end-of-session query
    /// within 5 seconds as hung and kills it, and that is when the disk is busiest, so this leaves room for the rest
    /// of the exit.
    /// </summary>
    private static readonly TimeSpan SessionEndSaveTimeout = TimeSpan.FromSeconds(3);

    // The Store build's own update checks (see StoreUpdateService). The first waits until startup is well over (and
    // Windows only restarts an app after an update if it had run for a minute); the Store allows ten checks a day.
    private static readonly TimeSpan FirstStoreUpdateCheckDelay = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan StoreUpdateCheckInterval = TimeSpan.FromHours(6);

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        // The texts go in before any window is built. This runs in the XAML previewer too, which shows them as well.
        Localizer.Apply(SettingsManager.Current.Language);
        ApplyLocalizedTexts();
        Localizer.LanguageChanged += ApplyLocalizedTexts;
    }

    /// <summary>
    /// Publishes the current language's texts as the <c>Str.*</c> resources XAML uses. The whole dictionary is swapped,
    /// so a language change updates everything on screen in one pass.
    /// </summary>
    private void ApplyLocalizedTexts()
    {
        var texts = new ResourceDictionary();
        foreach (var (name, text) in Localizer.GetTexts())
            texts[Localizer.ResourceKeyPrefix + name] = text;
        if (Localizer.Current.Font is { } font)
            texts[ThemeFontKey] = new FontFamily(font);

        var merged = Resources.MergedDictionaries;
        if (localizedTexts != null && merged.IndexOf(localizedTexts) is var index and >= 0)
            merged[index] = texts;
        else
            merged.Add(texts);
        localizedTexts = texts;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        RegisterUnhandledExceptionLoggingOnce();
        EventLogger.Info("Application starting");

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = global::Avalonia.Controls.ShutdownMode.OnExplicitShutdown;
            bool startMinimized = HasStartMinimizedArgument();

            // Startup order is chosen to get the mini widget on screen first: everything up to widget.Show() below is
            // what the widget waits for, and the main window (three tabs, three overlays, hundreds of bindings) is
            // built afterwards in a deferred step.

            // The saved theme goes on before any window exists, so no resource is resolved against the wrong
            // variant and then re-resolved when the theme changes.
            IThemeService themeService = new AvaloniaThemeService(this);
            themeService.ApplyDarkMode(SettingsManager.Current.DarkMode);

            // Capture is the slowest part of startup (adapters, WLAN event log, ETW session, database), so it begins
            // before any window or view model is built and overlaps with all of it.
            INetworkCaptureService networkCaptureService = OperatingSystem.IsWindows()
                ? new WindowsNetworkCaptureService()
                : new PlaceholderNetworkCaptureService();
            Task<bool> captureStart = StartCaptureInBackground(networkCaptureService);

            IMiniWidgetService miniWidgetService = new PlaceholderMiniWidgetService();
            ITrayService trayService = new PlaceholderTrayService();
            ITrayNotificationService trayNotificationService = OperatingSystem.IsWindows()
                ? new WindowsTrayNotificationService()
                : new PlaceholderTrayNotificationService();

            ExitRequest? exitRequest = null;

            // Raised only when Windows ends the session (shutdown, restart, sign-out), before the windows close and
            // Exit runs. All of it happens inside Windows' end-of-session query, so the exit below has a deadline.
            bool sessionEnding = false;
            desktop.ShutdownRequested += (_, _) =>
            {
                sessionEnding = true;
                EventLogger.Info("Windows is ending the session");
            };

            desktop.Exit += (_, _) =>
            {
                EventLogger.Info("Application exiting");
                exitRequest?.Dispose();
                trayService.Dispose();
                trayNotificationService.Dispose();
                miniWidgetService.Dispose();
                SaveOnExit(networkCaptureService, sessionEnding ? SessionEndSaveTimeout : ExitSaveTimeout);
                // Event Log entries are written on a background thread; give the last ones a moment to land.
                EventLogger.Flush(TimeSpan.FromSeconds(1));
            };

            var windowService = new AvaloniaWindowService();
            IExternalLinkService externalLinkService = new ExternalLinkService();
            IFileSaveDialogService fileSaveDialogService = new AvaloniaFileSaveDialogService();
            IFileRevealService fileRevealService = new FileRevealService();
            var miniWidgetViewModel = new MiniWidgetViewModel();
            IStartupRegistrationService startupRegistrationService = OperatingSystem.IsWindows()
                ? new WindowsStartupRegistrationService()
                : new PlaceholderStartupRegistrationService();
            IProcessIconService processIconService = OperatingSystem.IsWindows()
                ? new WindowsProcessIconService()
                : new PlaceholderProcessIconService();

            // The window is built on first use rather than up front. The deferred step below normally gets there
            // first, but the widget's Open command, the tray and a second launch's activation can all ask for it
            // sooner. Only ever called on the UI thread, and never before startup completes: the desktop lifetime
            // shows a MainWindow that is assigned by then, which a /StartMinimized launch must not do.
            MainWindowViewModel? mainViewModel = null;
            MainWindow? mainWindow = null;
            MainWindow EnsureMainWindow()
            {
                if (mainWindow != null)
                    return mainWindow;

                var window = new MainWindow();
                window.InitializeWindowState(miniWidgetService, trayNotificationService);
                window.DataContext = mainViewModel;
                // The view model's window commands (minimize, close) find the window through the lifetime.
                desktop.MainWindow = window;
                mainWindow = window;
                return window;
            }

            miniWidgetService = OperatingSystem.IsWindows()
                ? new WindowsMiniWidgetService(miniWidgetViewModel, EnsureMainWindow)
                : new PlaceholderMiniWidgetService();

            // The installer asks a running copy to exit like the tray menu's Exit does, before it removes the app.
            if (OperatingSystem.IsWindows())
            {
                exitRequest = ExitRequest.Listen(() => Dispatcher.UIThread.Post(() =>
                {
                    EventLogger.Info("Exit requested by the installer");
                    mainWindow?.PrepareForExit();
                    desktop.Shutdown();
                }));
            }

            // Built before the widget is shown (it has no synchronous I/O) because the widget's text comes from it.
            var viewModel = new MainWindowViewModel(windowService, networkCaptureService, processIconService, externalLinkService, miniWidgetViewModel, miniWidgetService, startupRegistrationService, themeService, fileSaveDialogService, fileRevealService);
            mainViewModel = viewModel;

            // The Store build updates itself while it runs: the Store alone only updates an app that is closed.
            StoreUpdateService? storeUpdates = null;
#if WINDOWS
            if (AppPackage.IsPackaged && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                AppRestart.RegisterForUpdates();
                storeUpdates = new StoreUpdateService(
                    new WindowsStoreUpdateClient(() => mainWindow?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero),
                    new WindowsAppRelaunch(),
                    new SavedStoreUpdateMemory(),
                    canRestartNow: () => mainWindow is not { IsVisible: true } && !viewModel.Summary.IsRecording);
                viewModel.Settings.AttachStoreUpdates(storeUpdates);
                storeUpdates.UserActionNeeded += version =>
                {
                    var window = EnsureMainWindow();
                    trayNotificationService.ShowUpdateAvailable(
                        window,
                        Strings.Update_NotificationTitle,
                        Localizer.Format(Strings.Update_NotificationMessage, $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}"),
                        window.OpenFromTray);
                };
            }
#endif

            // A click on the notification opens the window. (Its handle is for the fallback, which hangs off a window.)
            viewModel.UsageLimitAlertRaised += alert =>
            {
                var window = EnsureMainWindow();
                trayNotificationService.ShowUsageLimitAlert(window, alert, window.OpenFromTray);
            };

            // Work that must not compete with the capture start runs once it has returned (success or not).
            _ = captureStart.ContinueWith(
                started =>
                {
                    if (!started.Result)
                        return;

                    Dispatcher.UIThread.Post(() =>
                    {
                        viewModel.OnCaptureStartCompleted();
                        if (storeUpdates != null)
                            StartStoreUpdateChecks(storeUpdates);

                        // A minimized launch never shows the main window, so its first-show cost would land on the
                        // user's first open. Pay it a few seconds from now, invisibly, while the app is idle.
                        if (startMinimized)
                            DispatcherTimer.RunOnce(() => EnsureMainWindow().StartPreWarm(startMinimized), PreWarmDelay, DispatcherPriority.Background);
                    });
                },
                TaskScheduler.Default);

            if (OperatingSystem.IsWindows() && SettingsManager.Current.MiniWidgetVisibility)
            {
                miniWidgetService.Show();
                // Loaded priority runs after the widget's first layout and render, so this is when it is on screen.
                Dispatcher.UIThread.Post(StartupTiming.LogWidgetShown, DispatcherPriority.Loaded);
            }

            // Background priority runs after the widget's first layout and render (and after the Default-priority
            // network updates queued above), so none of this delays the widget.
            Dispatcher.UIThread.Post(() =>
            {
                var window = EnsureMainWindow();

                // A /StartMinimized launch stays in the tray; the tray icon (or the widget) shows the window.
                // Shown before the tray icon is added so a slow Explorer can't delay the window.
                if (!startMinimized && !window.IsVisible)
                    window.Show();

                // The tray icon is added after the window, not earlier: it is a synchronous call into Explorer and
                // needs the window.
                trayService = OperatingSystem.IsWindows()
                    ? new WindowsTrayService(this, desktop, window, miniWidgetService)
                    : new PlaceholderTrayService();

                // A second launch (shortcut, Start menu) exits and asks this copy to show its window instead. One that
                // arrived before this point is still pending on the event and is delivered as soon as this registers.
                Program.InstanceGuard?.ListenForActivation(() => Dispatcher.UIThread.Post(() => EnsureMainWindow().OpenFromTray()));

                StartupTiming.LogMainWindowBuilt();
            }, DispatcherPriority.Background);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Start() enumerates adapters, reads the WLAN event log, starts the ETW session and opens the database.
    /// On the UI thread that kept the widget from appearing for seconds, so it runs in the background. The
    /// capture service serialises Start/Stop and raises its events from worker threads anyway, and every
    /// subscriber (MainWindowViewModel, SummaryViewModel.OnTrafficBatch) is safe to call off the UI thread.
    /// Subscribers that attach after NetworkChanged has already fired catch up through CurrentSnapshot.
    /// </summary>
    /// <returns>False if the service was disposed before the start ran (the app is exiting); true otherwise,
    /// including when the start failed, which is logged.</returns>
    private static Task<bool> StartCaptureInBackground(INetworkCaptureService networkCaptureService)
    {
        return Task.Run(() =>
        {
            StartupTiming.LogCaptureBegun();
            try
            {
                networkCaptureService.Start();
                StartupTiming.LogCaptureStarted();
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
            catch (Exception ex)
            {
                EventLogger.Error("Failed to start network capture", ex);
            }

            return true;
        });
    }

    private static void StartStoreUpdateChecks(StoreUpdateService updates)
    {
        // This start may be the one an update asked for; either way its restart task has done its work.
        _ = Task.Run(updates.ForgetRelaunch);
        DispatcherTimer.RunOnce(() => _ = updates.CheckAsync(automatic: true), FirstStoreUpdateCheckDelay, DispatcherPriority.Background);
        // Started timers are kept alive by the dispatcher.
        new DispatcherTimer(StoreUpdateCheckInterval, DispatcherPriority.Background, (_, _) => _ = updates.CheckAsync(automatic: true)).Start();
    }

    /// <summary>
    /// Writes what must outlive the process: the settings, the traffic counted since the last database write
    /// (stopping capture writes it) and the database's WAL (closing the last connection checkpoints it into the main
    /// file, so the next launch doesn't replay it; connections are pooled, so the shared write connection and the
    /// pooled read-only ones are closed explicitly).
    ///
    /// All of it is file I/O, so it runs on a background thread and the UI thread waits no longer than
    /// <paramref name="timeout"/>. On a disk too slow for that, the traffic since the last database write is lost
    /// rather than the app hanging; the database itself is safe to abandon mid-write.
    /// </summary>
    private static void SaveOnExit(INetworkCaptureService networkCaptureService, TimeSpan timeout)
    {
        var save = Task.Run(() =>
        {
            RunExitStep("save the settings", SettingsManager.Save);
            RunExitStep("stop network capture", networkCaptureService.Dispose);
            RunExitStep("close the database", () =>
            {
                ApplicationDB.CloseSharedConnection();
                SqliteConnection.ClearAllPools();
            });
        });

        if (!save.Wait(timeout))
            EventLogger.Warn($"Saving on exit took longer than {timeout.TotalSeconds:0} s and was abandoned");
    }

    private static void RunExitStep(string what, Action step)
    {
        try
        {
            step();
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Failed to {what} on exit", ex);
        }
    }

    private static void RegisterUnhandledExceptionLoggingOnce()
    {
        if (unhandledHandlersRegistered)
            return;

        unhandledHandlersRegistered = true;

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                EventLogger.Error("Unhandled exception", ex);
            }
            else
            {
                EventLogger.Error($"Unhandled exception object: {e.ExceptionObject}");
            }

            // The process is about to terminate; don't lose the entry that explains why.
            EventLogger.Flush(TimeSpan.FromSeconds(1));
        };
    }

    private static bool HasStartMinimizedArgument()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "/StartMinimized", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
