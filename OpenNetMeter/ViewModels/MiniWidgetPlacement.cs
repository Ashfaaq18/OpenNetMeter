namespace OpenNetMeter.ViewModels;

/// <summary>Where the mini widget lives, as stored in the settings.</summary>
internal static class MiniWidgetPlacement
{
    /// <summary>A small window of its own that the user drags anywhere.</summary>
    public const int Floating = 0;

    /// <summary>Inside the Windows taskbar, next to the notification area.</summary>
    public const int Taskbar = 1;

    /// <summary>
    /// The taskbar offset that means "wherever fits best": next to the notification area, or past the Widgets button
    /// when Windows puts that there. Dragging the widget replaces it with a distance.
    /// </summary>
    public const int AutomaticOffset = -1;

    public static int Normalize(int placement) => placement == Taskbar ? Taskbar : Floating;

    /// <summary>
    /// The placement the widget menu's item chooses. A widget that is set to the taskbar but floats for lack of room
    /// there is offered <see cref="Floating"/>: <see cref="Taskbar"/> is what it already has, and would change nothing.
    /// </summary>
    public static int NextFromMenu(bool inTaskbar, bool waitingForTaskbar) =>
        inTaskbar || waitingForTaskbar ? Floating : Taskbar;
}
