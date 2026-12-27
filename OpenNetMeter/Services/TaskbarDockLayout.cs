using System;
using Avalonia;

namespace OpenNetMeter.Services;

/// <summary>The task list's new bounds and the widget's position on a classic (Windows 10 style) taskbar.</summary>
internal readonly record struct ClassicTaskbarDock(PixelRect TaskList, PixelPoint Widget);

/// <summary>
/// Where the docked mini widget goes inside the taskbar. Pure arithmetic on rectangles that share one coordinate
/// space (the client area of the window the widget is a child of), so it is the same for a taskbar on any screen
/// edge, and for right-to-left Windows, where that client area is mirrored.
/// </summary>
internal static class TaskbarDockLayout
{
    /// <summary>A taskbar on the left or right screen edge: taller than it is wide.</summary>
    public static bool IsVertical(PixelRect taskbar) => taskbar.Height > taskbar.Width;

    /// <summary>
    /// The widget's top-left corner on a taskbar that can't make room for it (Windows 11): next to the notification
    /// area, on the side the task list is on, and centred across the taskbar's thickness.
    /// </summary>
    /// <param name="notifyArea">The notification area (clock and tray icons); empty if it wasn't found.</param>
    /// <param name="gap">Pixels kept free between the widget and the notification area.</param>
    /// <param name="offset">Extra pixels away from the notification area, from the user dragging the widget.</param>
    public static PixelPoint Place(PixelRect taskbar, PixelRect notifyArea, PixelSize widget, int gap, int offset)
    {
        var axis = new Axis(taskbar, notifyArea, widget, gap);
        var along = axis.NotifyAtEnd
            ? axis.Nearest - Math.Clamp(offset, 0, axis.MaxOffset)
            : axis.Nearest + Math.Clamp(offset, 0, axis.MaxOffset);

        return axis.Vertical
            ? new PixelPoint(taskbar.X + (taskbar.Width - widget.Width) / 2, along)
            : new PixelPoint(along, taskbar.Y + (taskbar.Height - widget.Height) / 2);
    }

    /// <summary>How far the widget can be moved away from the notification area before it leaves the taskbar.</summary>
    public static int MaxOffset(PixelRect taskbar, PixelRect notifyArea, PixelSize widget, int gap) =>
        new Axis(taskbar, notifyArea, widget, gap).MaxOffset;

    /// <summary>
    /// The offset after the pointer moved <paramref name="pointerDelta"/> pixels along the taskbar (right or down is
    /// positive) since the drag began at <paramref name="startOffset"/>.
    /// </summary>
    public static int OffsetAfterDrag(PixelRect taskbar, PixelRect notifyArea, PixelSize widget, int gap, int startOffset, int pointerDelta)
    {
        var axis = new Axis(taskbar, notifyArea, widget, gap);
        var offset = axis.NotifyAtEnd ? startOffset - pointerDelta : startOffset + pointerDelta;
        return Math.Clamp(offset, 0, axis.MaxOffset);
    }

    /// <summary>
    /// A classic taskbar lets its task list be made shorter, so the widget gets a space of its own between the task
    /// list and the notification area instead of covering buttons. All in the client coordinates of the task list's
    /// parent (the rebar), which is also the widget's parent there.
    /// </summary>
    /// <param name="fullTaskList">The task list as the taskbar laid it out, before any of it was taken.</param>
    public static ClassicTaskbarDock PlaceClassic(bool vertical, PixelSize rebar, PixelRect fullTaskList, PixelSize widget, int gap)
    {
        if (vertical)
        {
            var reserved = Math.Clamp(widget.Height + gap, 0, fullTaskList.Height);
            var list = new PixelRect(fullTaskList.X, fullTaskList.Y, fullTaskList.Width, fullTaskList.Height - reserved);
            return new ClassicTaskbarDock(
                list,
                new PixelPoint(Math.Max(0, (rebar.Width - widget.Width) / 2), list.Bottom + gap));
        }
        else
        {
            var reserved = Math.Clamp(widget.Width + gap, 0, fullTaskList.Width);
            var list = new PixelRect(fullTaskList.X, fullTaskList.Y, fullTaskList.Width - reserved, fullTaskList.Height);
            return new ClassicTaskbarDock(
                list,
                new PixelPoint(list.Right + gap, Math.Max(0, (rebar.Height - widget.Height) / 2)));
        }
    }

    /// <summary>
    /// Whether a classic task list can give up the widget's length and still be at least
    /// <paramref name="minTaskList"/> long. Without that, the widget would leave no room for the taskbar's own
    /// buttons on a small or crowded taskbar.
    /// </summary>
    /// <param name="taskList">The task list at the length the taskbar gave it, before any of it is taken.</param>
    public static bool HasRoomOnClassic(bool vertical, PixelRect taskList, PixelSize widget, int gap, int minTaskList)
    {
        var available = vertical ? taskList.Height : taskList.Width;
        var needed = (vertical ? widget.Height : widget.Width) + gap;
        return available - needed >= minTaskList;
    }

    /// <summary>The taskbar's long axis, with the widget's range of positions along it.</summary>
    private readonly struct Axis
    {
        public Axis(PixelRect taskbar, PixelRect notifyArea, PixelSize widget, int gap)
        {
            Vertical = IsVertical(taskbar);
            var barStart = Vertical ? taskbar.Y : taskbar.X;
            var barEnd = Vertical ? taskbar.Bottom : taskbar.Right;
            var extent = Vertical ? widget.Height : widget.Width;

            var hasNotify = notifyArea.Width > 0 && notifyArea.Height > 0;
            var notifyStart = Vertical ? notifyArea.Y : notifyArea.X;
            var notifyEnd = Vertical ? notifyArea.Bottom : notifyArea.Right;

            // The notification area is at the end of the taskbar unless something moved it to the start.
            NotifyAtEnd = !hasNotify || notifyStart + notifyEnd >= barStart + barEnd;
            if (NotifyAtEnd)
            {
                var limit = (hasNotify ? notifyStart : barEnd) - gap;
                Nearest = Math.Max(barStart, limit - extent);
                MaxOffset = Nearest - barStart;
            }
            else
            {
                Nearest = Math.Min(notifyEnd + gap, Math.Max(barStart, barEnd - extent));
                MaxOffset = Math.Max(0, barEnd - extent - Nearest);
            }
        }

        public bool Vertical { get; }
        public bool NotifyAtEnd { get; }
        /// <summary>The widget's position along the axis when it is right next to the notification area.</summary>
        public int Nearest { get; }
        public int MaxOffset { get; }
    }
}
