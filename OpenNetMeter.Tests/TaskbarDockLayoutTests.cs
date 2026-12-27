using Avalonia;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

/// <summary>
/// Where the mini widget goes inside the taskbar. The rectangles are made up but shaped like real ones: a horizontal
/// taskbar 1920 by 48 with the notification area at its right end, and a vertical one 96 by 2160 (a taskbar on the
/// left edge at 200% scaling) with the notification area at the bottom.
/// </summary>
public class TaskbarDockLayoutTests
{
    private const int Gap = 4;

    private static readonly PixelRect Horizontal = new(0, 0, 1920, 48);
    private static readonly PixelRect HorizontalNotify = new(1700, 0, 220, 48);
    private static readonly PixelSize HorizontalWidget = new(120, 40);

    private static readonly PixelRect Vertical = new(0, 0, 96, 2160);
    private static readonly PixelRect VerticalNotify = new(0, 1800, 96, 360);
    private static readonly PixelSize VerticalWidget = new(80, 212);

    [Fact]
    public void IsVertical_IsTrueOnlyForATaskbarTallerThanItIsWide()
    {
        Assert.True(TaskbarDockLayout.IsVertical(Vertical));
        Assert.False(TaskbarDockLayout.IsVertical(Horizontal));
        Assert.False(TaskbarDockLayout.IsVertical(new PixelRect(0, 0, 100, 100)));
    }

    [Fact]
    public void Place_Horizontal_PutsTheWidgetBeforeTheNotifyArea_CentredAcrossTheBar()
    {
        var position = TaskbarDockLayout.Place(Horizontal, HorizontalNotify, HorizontalWidget, Gap, offset: 0);

        // Ends one gap before the notification area (1700 - 4 - 120), with 4 pixels above and below.
        Assert.Equal(new PixelPoint(1576, 4), position);
    }

    [Fact]
    public void Place_Vertical_PutsTheWidgetAboveTheNotifyArea_CentredAcrossTheBar()
    {
        var position = TaskbarDockLayout.Place(Vertical, VerticalNotify, VerticalWidget, Gap, offset: 0);

        // Ends one gap above the notification area (1800 - 4 - 212), with 8 pixels left and right.
        Assert.Equal(new PixelPoint(8, 1584), position);
    }

    [Fact]
    public void Place_OffsetMovesTheWidgetAwayFromTheNotifyArea()
    {
        Assert.Equal(new PixelPoint(1476, 4), TaskbarDockLayout.Place(Horizontal, HorizontalNotify, HorizontalWidget, Gap, 100));
        Assert.Equal(new PixelPoint(8, 1484), TaskbarDockLayout.Place(Vertical, VerticalNotify, VerticalWidget, Gap, 100));
    }

    [Theory]
    [InlineData(-1, 1576)]
    [InlineData(-500, 1576)]
    [InlineData(1576, 0)]
    [InlineData(99999, 0)]
    public void Place_KeepsTheWidgetOnTheTaskbar_WhateverTheOffset(int offset, int expectedX)
    {
        var position = TaskbarDockLayout.Place(Horizontal, HorizontalNotify, HorizontalWidget, Gap, offset);

        Assert.Equal(expectedX, position.X);
    }

    [Fact]
    public void Place_NotifyAreaAtTheStart_PutsTheWidgetAfterIt_AndOffsetMovesItTowardsTheEnd()
    {
        var notify = new PixelRect(0, 0, 200, 48);

        Assert.Equal(new PixelPoint(204, 4), TaskbarDockLayout.Place(Horizontal, notify, HorizontalWidget, Gap, 0));
        Assert.Equal(new PixelPoint(254, 4), TaskbarDockLayout.Place(Horizontal, notify, HorizontalWidget, Gap, 50));
        Assert.Equal(new PixelPoint(1800, 4), TaskbarDockLayout.Place(Horizontal, notify, HorizontalWidget, Gap, 99999));
    }

    [Fact]
    public void Place_WithoutANotifyArea_UsesTheEndOfTheTaskbar()
    {
        var position = TaskbarDockLayout.Place(Horizontal, default, HorizontalWidget, Gap, 0);

        Assert.Equal(new PixelPoint(1796, 4), position);
    }

    [Fact]
    public void Place_WidgetLongerThanTheFreeSpace_StartsAtTheTaskbarsStart()
    {
        var taskbar = new PixelRect(0, 0, 300, 48);
        var notify = new PixelRect(200, 0, 100, 48);
        var widget = new PixelSize(250, 40);

        Assert.Equal(new PixelPoint(0, 4), TaskbarDockLayout.Place(taskbar, notify, widget, Gap, 0));
        Assert.Equal(0, TaskbarDockLayout.MaxOffset(taskbar, notify, widget, Gap));
    }

    [Fact]
    public void Place_WorksInAnyCoordinateSpace_NotOnlyOneThatStartsAtZero()
    {
        // A taskbar on a second monitor to the right, in screen coordinates.
        var taskbar = new PixelRect(1920, 1032, 1920, 48);
        var notify = new PixelRect(3600, 1032, 240, 48);
        var widget = new PixelSize(100, 48);

        Assert.Equal(new PixelPoint(3498, 1032), TaskbarDockLayout.Place(taskbar, notify, widget, 2, 0));
        Assert.Equal(1578, TaskbarDockLayout.MaxOffset(taskbar, notify, widget, 2));
    }

    [Fact]
    public void MaxOffset_IsTheDistanceFromTheNearestPlaceToTheFarEndOfTheTaskbar()
    {
        Assert.Equal(1576, TaskbarDockLayout.MaxOffset(Horizontal, HorizontalNotify, HorizontalWidget, Gap));
        Assert.Equal(1584, TaskbarDockLayout.MaxOffset(Vertical, VerticalNotify, VerticalWidget, Gap));
        Assert.Equal(1596, TaskbarDockLayout.MaxOffset(Horizontal, new PixelRect(0, 0, 200, 48), HorizontalWidget, Gap));
    }

    [Theory]
    // Notification area at the end: dragging left or up (negative) moves away from it.
    [InlineData(0, -200, 200)]
    [InlineData(200, 50, 150)]
    [InlineData(0, 50, 0)]
    [InlineData(0, -99999, 1576)]
    public void OffsetAfterDrag_Horizontal_FollowsThePointer_WithinTheTaskbar(int startOffset, int pointerDelta, int expected)
    {
        var offset = TaskbarDockLayout.OffsetAfterDrag(Horizontal, HorizontalNotify, HorizontalWidget, Gap, startOffset, pointerDelta);

        Assert.Equal(expected, offset);
    }

    [Theory]
    [InlineData(0, -200, 200)]
    [InlineData(200, 120, 80)]
    [InlineData(100, 500, 0)]
    [InlineData(0, -99999, 1584)]
    public void OffsetAfterDrag_Vertical_FollowsThePointer_WithinTheTaskbar(int startOffset, int pointerDelta, int expected)
    {
        var offset = TaskbarDockLayout.OffsetAfterDrag(Vertical, VerticalNotify, VerticalWidget, Gap, startOffset, pointerDelta);

        Assert.Equal(expected, offset);
    }

    [Fact]
    public void OffsetAfterDrag_NotifyAreaAtTheStart_GrowsTowardsTheEnd()
    {
        var notify = new PixelRect(0, 0, 200, 48);

        Assert.Equal(80, TaskbarDockLayout.OffsetAfterDrag(Horizontal, notify, HorizontalWidget, Gap, 0, 80));
        Assert.Equal(0, TaskbarDockLayout.OffsetAfterDrag(Horizontal, notify, HorizontalWidget, Gap, 0, -80));
        Assert.Equal(1596, TaskbarDockLayout.OffsetAfterDrag(Horizontal, notify, HorizontalWidget, Gap, 0, 99999));
    }

    [Fact]
    public void OffsetAfterDrag_AndPlace_Agree_SoTheWidgetStaysUnderThePointer()
    {
        var before = TaskbarDockLayout.Place(Vertical, VerticalNotify, VerticalWidget, Gap, 300);
        var offset = TaskbarDockLayout.OffsetAfterDrag(Vertical, VerticalNotify, VerticalWidget, Gap, 300, pointerDelta: -75);
        var after = TaskbarDockLayout.Place(Vertical, VerticalNotify, VerticalWidget, Gap, offset);

        Assert.Equal(before.Y - 75, after.Y);
        Assert.Equal(before.X, after.X);
    }

    [Fact]
    public void PlaceClassic_Horizontal_TakesTheWidgetsSpaceFromTheEndOfTheTaskList()
    {
        var dock = TaskbarDockLayout.PlaceClassic(
            vertical: false,
            rebar: new PixelSize(1600, 40),
            fullTaskList: new PixelRect(100, 0, 1400, 40),
            widget: new PixelSize(120, 36),
            gap: Gap);

        Assert.Equal(new PixelRect(100, 0, 1276, 40), dock.TaskList);
        Assert.Equal(new PixelPoint(1380, 2), dock.Widget);
        // The widget ends exactly where the task list used to.
        Assert.Equal(1500, dock.Widget.X + 120);
    }

    [Fact]
    public void PlaceClassic_Vertical_TakesTheWidgetsSpaceFromTheBottomOfTheTaskList()
    {
        var dock = TaskbarDockLayout.PlaceClassic(
            vertical: true,
            rebar: new PixelSize(62, 900),
            fullTaskList: new PixelRect(0, 50, 62, 800),
            widget: new PixelSize(62, 150),
            gap: Gap);

        Assert.Equal(new PixelRect(0, 50, 62, 646), dock.TaskList);
        Assert.Equal(new PixelPoint(0, 700), dock.Widget);
        Assert.Equal(850, dock.Widget.Y + 150);
    }

    [Fact]
    public void PlaceClassic_NeverGivesTheTaskListANegativeSize()
    {
        var dock = TaskbarDockLayout.PlaceClassic(
            vertical: false,
            rebar: new PixelSize(200, 40),
            fullTaskList: new PixelRect(0, 0, 100, 40),
            widget: new PixelSize(120, 36),
            gap: Gap);

        Assert.Equal(0, dock.TaskList.Width);
        Assert.Equal(40, dock.TaskList.Height);
    }

    [Theory]
    // 1366 pixels wide at 100%: the task list keeps 324 of its 465 pixels.
    [InlineData(465, 139, true)]
    // The same screen at 150%: the task list is 234 pixels long and the widget 204.
    [InlineData(234, 204, false)]
    // Exactly the minimum is left: 336 - (140 + the gap of 4) = 192.
    [InlineData(336, 140, true)]
    [InlineData(335, 140, false)]
    public void HasRoomOnClassic_Horizontal_KeepsAMinimumOfTheTaskList(int taskListWidth, int widgetWidth, bool expected)
    {
        var hasRoom = TaskbarDockLayout.HasRoomOnClassic(
            vertical: false,
            taskList: new PixelRect(488, 0, taskListWidth, 40),
            widget: new PixelSize(widgetWidth, 40),
            gap: Gap,
            minTaskList: 192);

        Assert.Equal(expected, hasRoom);
    }

    [Theory]
    [InlineData(326, 106, true)]
    [InlineData(250, 106, false)]
    public void HasRoomOnClassic_Vertical_MeasuresAlongTheTaskbar(int taskListHeight, int widgetHeight, bool expected)
    {
        var hasRoom = TaskbarDockLayout.HasRoomOnClassic(
            vertical: true,
            taskList: new PixelRect(0, 160, 62, taskListHeight),
            widget: new PixelSize(62, widgetHeight),
            gap: Gap,
            minTaskList: 192);

        Assert.Equal(expected, hasRoom);
    }
}
