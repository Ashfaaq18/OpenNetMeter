using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;
using OpenNetMeter.Views;

namespace OpenNetMeter.Services;

/// <summary>
/// Keeps the mini widget inside the Windows taskbar, next to the notification area.
/// <para>
/// The widget's window is made a child of the taskbar, so Windows treats it as part of the taskbar: it goes away with
/// the taskbar behind a full-screen app, slides with a taskbar that hides itself, and never covers another window.
/// The taskbar belongs to Explorer and knows nothing about the widget, so a timer keeps the widget in place as the
/// taskbar changes (tray icons come and go, it moves to another edge, the display scaling changes) and puts it back
/// when Explorer restarts and builds a new taskbar.
/// </para>
/// <para>
/// A Windows 11 taskbar can't make room, so the widget sits on top of it and the user can drag it along the taskbar.
/// A classic taskbar (Windows 10) has a task list window that can be shortened, which gives the widget a space of
/// its own. That space comes out of the room for the taskbar's own buttons, so when too little would be left (a
/// small screen, large display scaling) the widget stays out and <see cref="HasRoom"/> is false until there is room.
/// </para>
/// </summary>
internal sealed class WindowsTaskbarWidgetHost : IDisposable
{
    private const string TaskbarClass = "Shell_TrayWnd";
    private const string NotifyAreaClass = "TrayNotifyWnd";
    // The Windows 11 taskbar draws itself in one of these; a classic taskbar has none.
    private const string XamlIslandClass = "Windows.UI.Composition.DesktopWindowContentBridge";
    private const string RebarClass = "ReBarWindow32";
    private const string TaskListClass = "MSTaskSwWClass";

    // In device-independent pixels.
    private const int Gap = 2;
    private const int WidgetsButtonSpace = 160;

    // What a classic task list keeps for itself: four taskbar buttons. With less, the widget stays out.
    private const int MinTaskListLength = 192;
    // Extra room it takes for the widget to go back in, so a taskbar right at the limit doesn't flip back and forth.
    private const int RoomMargin = 48;

    // Explorer refusing the widget this many times in a row means it won't work on this system.
    private const int MaxFailures = 5;

    private readonly MiniWidgetViewModel viewModel;
    private readonly Func<IntPtr> findTaskbar;
    private readonly DispatcherTimer timer;
    private readonly LayeredWindowPresenter presenter = new();

    private TaskbarWidgetWindow? window;
    private IntPtr hwnd;
    private IntPtr taskbar;
    private IntPtr parent;
    private IntPtr notifyArea;
    private IntPtr taskList;
    private bool classic;
    private bool vertical;
    private bool lightTaskbar;
    private double scale = 1;
    private uint dpi;

    private bool active;
    private bool presenting;
    private bool presentQueued;
    private int failures;
    private int dragStartOffset;

    // How long the classic task list was made, and how much of it that took; -1 while nothing is taken.
    private int shortenedExtent = -1;
    private int takenExtent;

    // The classic task list had no room for the widget, which was this long (pixels along the taskbar) at the time.
    private bool crowdedOut;
    private int crowdedOutExtent;

    /// <param name="findTaskbar">
    /// Finds the taskbar's window (zero if there is none). Windows' own by default; a stand-in window lets the
    /// docking be tried out on a taskbar this machine doesn't have.
    /// </param>
    public WindowsTaskbarWidgetHost(MiniWidgetViewModel viewModel, Func<IntPtr>? findTaskbar = null)
    {
        this.viewModel = viewModel;
        this.findTaskbar = findTaskbar ?? (() => WidgetNative.FindWindowW(TaskbarClass, null));
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => Maintain();
    }

    /// <summary>The widget belongs in the taskbar right now (even while Explorer has no taskbar to put it in).</summary>
    public bool IsActive => active;

    /// <summary>
    /// False while the widget belongs in the taskbar but the taskbar has no room for it. This host keeps watching
    /// and puts the widget in when there is room.
    /// </summary>
    public bool HasRoom => !crowdedOut;

    /// <summary>Raised when the taskbar won't take the widget, after which this host has stopped trying.</summary>
    public event Action? Failed;

    /// <summary>Raised when <see cref="HasRoom"/> changes while the widget belongs in the taskbar.</summary>
    public event Action? RoomChanged;

    public void Show()
    {
        if (active)
            return;

        active = true;
        failures = 0;
        crowdedOut = false;
        viewModel.PropertyChanged += ViewModel_PropertyChanged;
        TryDock();
        if (active)
            timer.Start();
    }

    public void Hide()
    {
        if (!active)
            return;

        active = false;
        crowdedOut = false;
        timer.Stop();
        viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        Undock();
    }

    /// <summary>Puts the widget back where it goes by itself, undoing any dragging.</summary>
    public void ResetOffset()
    {
        SettingsManager.Current.MiniWidgetTaskbarOffset = MiniWidgetPlacement.AutomaticOffset;
        if (window != null)
            Present();
    }

    public void Dispose()
    {
        Hide();
        presenter.Dispose();
    }

    private void Maintain()
    {
        try
        {
            if (!active)
                return;

            if (window == null)
            {
                if (!crowdedOut || RoomMayBeBack())
                    TryDock();
                return;
            }

            // Explorer restarted (a new taskbar, and the old one took the widget's window with it), or something
            // took the widget out of the taskbar.
            if (!WidgetNative.IsWindow(hwnd) ||
                findTaskbar() != taskbar ||
                WidgetNative.GetParent(hwnd) != parent)
            {
                Redock();
                return;
            }

            // The window was laid out for one orientation and one scaling, so these start over.
            var taskbarRect = WidgetNative.GetScreenRect(taskbar);
            if (WidgetNative.GetDpiForWindow(taskbar) != dpi || TaskbarDockLayout.IsVertical(taskbarRect) != vertical)
            {
                Redock();
                return;
            }

            var light = IsTaskbarLight();
            if (light != lightTaskbar)
            {
                lightTaskbar = light;
                window.RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark;
            }

            // Also catches anything that changed how the widget looks without telling this host.
            Present();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to keep the mini widget in the taskbar", ex);
        }
    }

    private void TryDock()
    {
        if (window != null)
            return;

        // No taskbar: Explorer isn't running (yet). The timer tries again.
        var bar = findTaskbar();
        var barRect = WidgetNative.GetScreenRect(bar);
        if (bar == IntPtr.Zero || barRect.Width <= 0 || barRect.Height <= 0)
            return;

        taskbar = bar;
        FindTaskbarParts();
        dpi = WidgetNative.GetDpiForWindow(bar);
        scale = dpi > 0 ? dpi / 96.0 : 1;
        vertical = TaskbarDockLayout.IsVertical(barRect);
        lightTaskbar = IsTaskbarLight();
        viewModel.IsTaskbarVertical = vertical;

        var widget = new TaskbarWidgetWindow
        {
            DataContext = viewModel,
            RequestedThemeVariant = lightTaskbar ? ThemeVariant.Light : ThemeVariant.Dark,
            CanDrag = !classic,
            // Shown where the taskbar is: on its monitor, so with its scaling, and hidden behind it (the taskbar is
            // always on top) for the moment before it becomes the taskbar's child.
            Position = barRect.Position,
        };
        if (vertical)
        {
            widget.Width = barRect.Width / scale;
            widget.SizeToContent = SizeToContent.Height;
        }
        else
        {
            widget.Height = barRect.Height / scale;
            widget.SizeToContent = SizeToContent.Width;
        }

        // Avalonia's Show makes the window a top-level one again, so it can only move into the taskbar afterwards.
        widget.Show();

        var handle = widget.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero || !Embed(handle))
        {
            widget.Close();
            if (++failures >= MaxFailures)
            {
                EventLogger.Info("The taskbar did not accept the mini widget; it stays a floating window");
                Hide();
                Failed?.Invoke();
            }
            return;
        }

        failures = 0;
        window = widget;
        hwnd = handle;
        widget.Closed += Window_Closed;
        widget.LayoutUpdated += Window_LayoutUpdated;
        widget.PointerEntered += Window_PointerChanged;
        widget.PointerExited += Window_PointerChanged;
        widget.DragStarted += Window_DragStarted;
        widget.DragMoved += Window_DragMoved;
        widget.DragEnded += Window_DragEnded;

        Present();

        // Still docked after its first placement, so the room that was missing is there.
        if (window != null && crowdedOut)
        {
            crowdedOut = false;
            EventLogger.Info("The taskbar has room for the mini widget again");
            RoomChanged?.Invoke();
        }
    }

    /// <summary>Turns the window into a layered child of the taskbar. False if Windows didn't go along.</summary>
    private bool Embed(IntPtr handle)
    {
        var style = WidgetNative.GetStyle(handle, WidgetNative.GwlStyle);
        style &= ~(WidgetNative.WsPopup | WidgetNative.WsCaption | WidgetNative.WsThickFrame);
        style |= WidgetNative.WsChild | WidgetNative.WsClipSiblings;
        WidgetNative.SetStyle(handle, WidgetNative.GwlStyle, style);

        WidgetNative.SetParent(handle, parent);
        if (WidgetNative.GetParent(handle) != parent)
            return false;

        // Only apps whose manifest declares Windows 8 or later may have layered child windows (see app.manifest);
        // without the style the widget would be drawn underneath the taskbar.
        var extendedStyle = WidgetNative.GetStyle(handle, WidgetNative.GwlExStyle) | WidgetNative.WsExLayered;
        WidgetNative.SetStyle(handle, WidgetNative.GwlExStyle, extendedStyle);
        return (WidgetNative.GetStyle(handle, WidgetNative.GwlExStyle) & WidgetNative.WsExLayered) != 0;
    }

    private void FindTaskbarParts()
    {
        notifyArea = WidgetNative.FindWindowExW(taskbar, IntPtr.Zero, NotifyAreaClass, null);

        var modern = WidgetNative.FindWindowExW(taskbar, IntPtr.Zero, XamlIslandClass, null) != IntPtr.Zero;
        var rebar = modern ? IntPtr.Zero : WidgetNative.FindWindowExW(taskbar, IntPtr.Zero, RebarClass, null);
        taskList = rebar != IntPtr.Zero ? WidgetNative.FindWindowExW(rebar, IntPtr.Zero, TaskListClass, null) : IntPtr.Zero;

        // The Windows 11 taskbar still has a rebar and a task list, but they are leftovers that show nothing.
        classic = taskList != IntPtr.Zero;
        parent = classic ? rebar : taskbar;
        shortenedExtent = -1;
        takenExtent = 0;
    }

    private void Redock()
    {
        Undock();
        TryDock();
    }

    private void Undock()
    {
        RestoreTaskList();

        var widget = window;
        window = null;
        hwnd = IntPtr.Zero;
        presentQueued = false;
        if (widget == null)
            return;

        widget.Closed -= Window_Closed;
        widget.LayoutUpdated -= Window_LayoutUpdated;
        widget.PointerEntered -= Window_PointerChanged;
        widget.PointerExited -= Window_PointerChanged;
        widget.DragStarted -= Window_DragStarted;
        widget.DragMoved -= Window_DragMoved;
        widget.DragEnded -= Window_DragEnded;

        try
        {
            widget.Close();
        }
        catch (Exception ex)
        {
            // Its native window may already be gone, destroyed along with Explorer's taskbar.
            EventLogger.Error("Failed to close the taskbar widget window", ex);
        }
    }

    /// <summary>Lays the widget out, puts it in its place and draws it.</summary>
    private void Present()
    {
        if (window == null || hwnd == IntPtr.Zero || presenting)
            return;

        presenting = true;
        try
        {
            // Everything below reads the window's real size, so pending changes (a longer text) go in first.
            window.UpdateLayout();
            MatchTaskbarThickness();
            window.UpdateLayout();
            if (!UpdatePlacement())
            {
                GiveWay();
                return;
            }

            if (!presenter.Present(window, hwnd))
                EventLogger.Error("Windows did not accept the taskbar widget's picture", new Win32Exception());
        }
        finally
        {
            presenting = false;
        }
    }

    private void QueuePresent()
    {
        if (presentQueued || presenting || window == null)
            return;

        presentQueued = true;
        // Loaded priority: after the bindings and styles that follow whatever just changed.
        Dispatcher.UIThread.Post(() =>
        {
            if (!presentQueued)
                return;

            presentQueued = false;
            try
            {
                Present();
            }
            catch (Exception ex)
            {
                EventLogger.Error("Failed to draw the taskbar widget", ex);
            }
        }, DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Makes the widget exactly as thick as the taskbar. Its length is left to the content (SizeToContent).
    /// </summary>
    private void MatchTaskbarThickness()
    {
        var bar = WidgetNative.GetScreenRect(taskbar);
        var own = WidgetNative.GetScreenRect(hwnd);
        if (bar.Width <= 0 || bar.Height <= 0 || own.Width <= 0 || own.Height <= 0)
            return;

        var width = vertical ? bar.Width : own.Width;
        var height = vertical ? own.Height : bar.Height;
        if (width == own.Width && height == own.Height)
            return;

        WidgetNative.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, width, height,
            WidgetNative.SwpNoMove | WidgetNative.SwpNoZOrder | WidgetNative.SwpNoActivate);
    }

    /// <summary>Puts the widget in its place. False if a classic taskbar has no room for it; nothing is moved then.</summary>
    private bool UpdatePlacement()
    {
        var size = WidgetNative.GetScreenRect(hwnd).Size;
        if (size.Width <= 0 || size.Height <= 0)
            return true;

        PixelPoint target;
        if (classic)
        {
            var full = FullTaskList();
            if (!TaskbarDockLayout.HasRoomOnClassic(vertical, full, size, ToPixels(Gap), ToPixels(MinTaskListLength)))
            {
                crowdedOutExtent = vertical ? size.Height : size.Width;
                return false;
            }

            target = PlaceOnClassicTaskbar(full, size);
        }
        else
        {
            target = TaskbarDockLayout.Place(
                WidgetNative.GetRectIn(parent, taskbar),
                WidgetNative.GetRectIn(parent, notifyArea),
                size,
                ToPixels(Gap),
                ToPixels(CurrentOffset()));
        }

        var current = WidgetNative.GetRectIn(parent, hwnd).Position;
        var onTop = WidgetNative.GetWindow(hwnd, WidgetNative.GwHwndPrev) == IntPtr.Zero;
        if (current == target && onTop)
            return true;

        // On top of the taskbar's other children, which is what draws the taskbar itself on Windows 11.
        WidgetNative.SetWindowPos(hwnd, WidgetNative.HwndTop, target.X, target.Y, 0, 0,
            WidgetNative.SwpNoSize | WidgetNative.SwpNoActivate | WidgetNative.SwpShowWindow);
        return true;
    }

    /// <summary>
    /// Takes the widget out of a classic taskbar that has no room for it and gives the task list its length back.
    /// The timer puts the widget back in when there is room.
    /// </summary>
    private void GiveWay()
    {
        Undock();
        if (crowdedOut)
            return;

        crowdedOut = true;
        EventLogger.Info("The taskbar has no room for the mini widget; it floats until there is");
        RoomChanged?.Invoke();
    }

    /// <summary>
    /// The task list has grown enough to try the widget in it again, or the taskbar is no longer the one that had
    /// no room (Explorer restarted, another screen edge, another display scaling).
    /// </summary>
    private bool RoomMayBeBack()
    {
        var bar = findTaskbar();
        if (bar == IntPtr.Zero)
            return false;

        if (bar != taskbar ||
            !WidgetNative.IsWindow(taskList) ||
            WidgetNative.GetDpiForWindow(bar) != dpi ||
            TaskbarDockLayout.IsVertical(WidgetNative.GetScreenRect(bar)) != vertical)
        {
            return true;
        }

        // Only the widget's length along the taskbar counts.
        var widget = new PixelSize(crowdedOutExtent, crowdedOutExtent);
        return TaskbarDockLayout.HasRoomOnClassic(
            vertical, WidgetNative.GetRectIn(parent, taskList), widget, ToPixels(Gap), ToPixels(MinTaskListLength + RoomMargin));
    }

    /// <summary>
    /// The classic task list at the length the taskbar gave it. The taskbar gives the task list its full length back
    /// whenever it lays itself out, which shows as a length other than the one this host set.
    /// </summary>
    private PixelRect FullTaskList()
    {
        var list = WidgetNative.GetRectIn(parent, taskList);
        var extent = vertical ? list.Height : list.Width;
        if (extent != shortenedExtent)
            return list;

        return vertical ? list.WithHeight(extent + takenExtent) : list.WithWidth(extent + takenExtent);
    }

    /// <summary>
    /// Shortens the task list by the widget's length and returns the widget's place in the space that frees up.
    /// </summary>
    /// <param name="full">The task list before any of it was taken (see <see cref="FullTaskList"/>).</param>
    private PixelPoint PlaceOnClassicTaskbar(PixelRect full, PixelSize size)
    {
        var list = WidgetNative.GetRectIn(parent, taskList);
        var dock = TaskbarDockLayout.PlaceClassic(vertical, WidgetNative.GetScreenRect(parent).Size, full, size, ToPixels(Gap));
        if (dock.TaskList != list)
            WidgetNative.MoveWindow(taskList, dock.TaskList.X, dock.TaskList.Y, dock.TaskList.Width, dock.TaskList.Height, true);

        shortenedExtent = vertical ? dock.TaskList.Height : dock.TaskList.Width;
        takenExtent = (vertical ? full.Height : full.Width) - shortenedExtent;
        return dock.Widget;
    }

    /// <summary>Gives the classic task list the length back that the widget took.</summary>
    private void RestoreTaskList()
    {
        if (classic && shortenedExtent >= 0 && WidgetNative.IsWindow(taskList))
        {
            var list = WidgetNative.GetRectIn(parent, taskList);
            var extent = vertical ? list.Height : list.Width;
            if (extent == shortenedExtent && takenExtent > 0)
            {
                var full = vertical ? list.WithHeight(extent + takenExtent) : list.WithWidth(extent + takenExtent);
                WidgetNative.MoveWindow(taskList, full.X, full.Y, full.Width, full.Height, true);
            }
        }

        shortenedExtent = -1;
        takenExtent = 0;
    }

    /// <summary>How far from the notification area the widget goes, in device-independent pixels.</summary>
    private int CurrentOffset()
    {
        var saved = SettingsManager.Current.MiniWidgetTaskbarOffset;
        if (saved >= 0)
            return saved;

        return !vertical && OperatingSystem.IsWindows() && WindowsTaskbarSettings.IsWidgetsButtonNextToNotifyArea()
            ? WidgetsButtonSpace
            : 0;
    }

    private int ToPixels(int deviceIndependentPixels) => (int)Math.Round(deviceIndependentPixels * scale);

    private static bool IsTaskbarLight() => OperatingSystem.IsWindows() && WindowsTaskbarSettings.IsTaskbarLight();

    private void Window_DragStarted()
    {
        if (window == null || classic)
            return;

        var size = WidgetNative.GetScreenRect(hwnd).Size;
        var furthest = TaskbarDockLayout.MaxOffset(
            WidgetNative.GetRectIn(parent, taskbar), WidgetNative.GetRectIn(parent, notifyArea), size, ToPixels(Gap));
        dragStartOffset = Math.Min(ToPixels(CurrentOffset()), furthest);
    }

    private void Window_DragMoved(PixelPoint delta)
    {
        if (window == null || classic)
            return;

        var offset = TaskbarDockLayout.OffsetAfterDrag(
            WidgetNative.GetRectIn(parent, taskbar),
            WidgetNative.GetRectIn(parent, notifyArea),
            WidgetNative.GetScreenRect(hwnd).Size,
            ToPixels(Gap),
            dragStartOffset,
            vertical ? delta.Y : delta.X);

        SettingsManager.Current.MiniWidgetTaskbarOffset = (int)Math.Round(offset / scale);
        UpdatePlacement();
    }

    private void Window_DragEnded() => SettingsManager.SaveInBackground();

    private void Window_Closed(object? sender, EventArgs e)
    {
        // Not closed by this host: Explorer went away and took its taskbar, and the widget in it, along. The timer
        // puts a new widget in the new taskbar.
        if (ReferenceEquals(sender, window))
            Undock();
    }

    private void Window_LayoutUpdated(object? sender, EventArgs e) => QueuePresent();

    private void Window_PointerChanged(object? sender, Avalonia.Input.PointerEventArgs e) => QueuePresent();

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e) => QueuePresent();
}
