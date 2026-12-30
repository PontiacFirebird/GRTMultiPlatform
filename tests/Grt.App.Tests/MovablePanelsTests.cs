// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Grt.App.ViewModels;
using Grt.App.Views;
using Grt.Core;
using Grt.Engine;
using Xunit;

namespace Grt.App.Tests;

[Collection("IconSet")]
public sealed class MovablePanelsTests : IDisposable
{
    readonly Workspace _ws = new(new Settings(), TimeSpan.FromMilliseconds(20));
    readonly ReloadingDb _db = ReloadingDb.Open(Path.Combine(Path.GetTempPath(), "no-such-grt.db"));
    MainWindowViewModel? _vm;
    MainWindow? _window;

    void Open(LastOpen? session = null)
    {
        _vm = new MainWindowViewModel(_ws, _db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        if (session is not null) _vm.LoadDrawingFlags(session);
        _window = new MainWindow(_vm, null) { Width = 1800, Height = 1000 };
        _window.Show();
        _ws.New();
        Pump();
    }

    static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    Control Named(string name) => _window!.FindControl<DocumentHost>("Documents")!.SelectedView!.GetVisualDescendants()
        .OfType<Control>().Single(c => c.Name == name);
    MenuItem Menu(string key) => _window!.GetLogicalDescendants().OfType<MenuItem>().Single(m => (string?)m.Header == Strings.Get(key));
    Point At(Control control, double x, double y) => control.TranslatePoint(new Point(control.Bounds.Width * x, control.Bounds.Height * y), _window!)!.Value;

    void Move(char source, string target, double x, double y)
    {
        var start = At(Named("MoveHandle" + source), 0.5, 0.5);
        var end = At(Named(target), x, y);
        var window = _window!;
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(end);
        window.MouseUp(end, MouseButton.Left);
        Pump();
    }

    [AvaloniaFact]
    public void MoveMode_DragsPanelsAndLocksTheirPositions()
    {
        Open();
        var item = Menu("Cmd_MoveWindows");
        Assert.Equal("Move Windows", item.Header);
        Assert.Null(item.InputGesture);
        Assert.False(item.IsChecked);
        Assert.False(Named("MoveHandleD").IsEffectivelyVisible);
        item.Command!.Execute(null);
        Pump();
        Assert.True(item.IsChecked);
        Assert.True(Named("MoveHandleD").IsEffectivelyVisible);

        Move('D', "LeftGrid", 0.02, 0.5);
        Assert.Equal("C|D|A|PF|R", _vm!.ExpertSplits.Arrangement);
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("LeftGrid"), 0, 0).X);
        Move('P', "LeftGrid", 0.5, 0.98);
        Move('F', "ProjectileGrid", 0.5, 0.98);
        Assert.Equal("C|D|APF|R", _vm.ExpertSplits.Arrangement);
        Assert.True(At(Named("LeftGrid"), 0, 0).Y < At(Named("ProjectileGrid"), 0, 0).Y);
        Assert.True(At(Named("ProjectileGrid"), 0, 0).Y < At(Named("PropellantGrid"), 0, 0).Y);
        Assert.Same(_vm.Selected!.LeftRows, ((PropertyGrid)Named("LeftGrid")).Rows);
        Assert.Same(_vm.Selected.ProjectileShownRows, ((PropertyGrid)Named("ProjectileGrid")).Rows);
        Assert.Same(_vm.Selected.PropellantShownRows, ((PropertyGrid)Named("PropellantGrid")).Rows);
        item.Command.Execute(null);
        Pump();
        Assert.False(item.IsChecked);
        Assert.False(Named("MoveHandleD").IsEffectivelyVisible);
        Assert.Equal("C|D|APF|R", _vm.ExpertSplits.Arrangement);
    }

    [AvaloniaFact]
    public void CustomPositions_RestorePerMode_AndReset()
    {
        Open();
        _vm!.MoveWindows = true;
        Pump();
        Move('D', "LeftGrid", 0.02, 0.5);
        var saved = _vm.LastOpen();
        Assert.Equal("C|D|A|PF|R", saved.ExpertSplits!.Arrangement);
        _vm.ExpertMode = false;
        Pump();
        Assert.Null(_vm.CompactSplits.Arrangement);
        _vm.ExpertMode = true;
        Pump();
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("LeftGrid"), 0, 0).X);
        _window!.Close();
        _vm.Dispose();
        _window = null;
        Open(saved);
        Assert.False(_vm!.MoveWindows);
        Assert.Equal("C|D|A|PF|R", _vm.ExpertSplits.Arrangement);
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("LeftGrid"), 0, 0).X);
        Menu("Cmd_ResetWindows").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Pump();
        Assert.Equal(PaneSplits.Default, _vm.ExpertSplits);
        Assert.True(At(Named("DrawingPane"), 0, 0).Y > At(Named("LeftGrid"), 0, 0).Y);
    }

    [AvaloniaFact]
    public void Inspector_DocksInToolbar_SurvivesSessionAndReset()
    {
        Open();
        _vm!.MoveWindows = true;
        Pump();
        var window = _window!;
        var toolbar = window.FindControl<WrapPanel>("Toolbar")!;
        var start = At(Named("MoveHandleI"), 0.5, 0.5);
        var target = At(toolbar, 0.3, 0.5);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(target);
        window.MouseUp(target, MouseButton.Left);
        Pump();
        Assert.NotNull(_vm.InspectorToolbarPosition);
        var section = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        var firstInfo = section.Children.OfType<Control>().Single(c => c.Name == "InfoBar");
        Assert.True(firstInfo.IsEffectivelyVisible);
        var firstPosition = _vm.InspectorToolbarPosition;
        var handle = section.Children.OfType<Border>().Single(c => c.Name == "InspectorToolbarHandle");
        start = At(handle, 0.5, 0.5);
        target = At(toolbar, 0.01, 0.5);
        var marker = window.FindControl<Border>("InspectorDropMarker")!;
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(target);
        Pump();
        Assert.True(marker.IsVisible);
        window.MouseUp(target, MouseButton.Left);
        Pump();
        Assert.False(marker.IsVisible);
        Assert.NotEqual(firstPosition, _vm.InspectorToolbarPosition);
        _vm.MoveWindows = false;
        Pump();
        Assert.False(handle.IsEffectivelyVisible);
        _vm.Inspector = false;
        Pump();
        Assert.False(section.IsEffectivelyVisible);
        _vm.Inspector = true;
        Pump();
        Assert.True(section.IsEffectivelyVisible);
        var label = window.GetVisualDescendants<TextBlock>().First(t => t.Classes.Contains("label") && t.IsEffectivelyVisible &&
            t.DataContext is FieldViewModel { Info.Length: > 0 } && window.InputHitTest(At(t, 0.5, 0.5)) == t);
        var info = firstInfo.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "InfoLine");
        var expectedHelp = ((FieldViewModel)label.DataContext!).Info;
        window.MouseMove(At(label, 0.5, 0.5));
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (info.Text != expectedHelp && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(10);
            Dispatcher.UIThread.RunJobs();
        }
        Assert.Equal(expectedHelp, info.Text);
        _ws.New();
        Pump();
        var secondInfo = section.Children.OfType<Control>().Single(c => c.Name == "InfoBar");
        Assert.NotSame(firstInfo, secondInfo);
        var saved = _vm.LastOpen();
        var restored = System.Text.Json.JsonSerializer.Deserialize<LastOpen>(System.Text.Json.JsonSerializer.Serialize(saved))!;
        Assert.Equal(saved.InspectorToolbarPosition, restored.InspectorToolbarPosition);
        window.Close();
        _vm.Dispose();
        _window = null;
        Open(restored);
        toolbar = _window!.FindControl<WrapPanel>("Toolbar")!;
        Assert.Contains(toolbar.Children, c => c.Name == "InspectorToolbarSection");
        Menu("Cmd_ResetWindows").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Pump();
        Assert.Null(_vm!.InspectorToolbarPosition);
        Assert.DoesNotContain(toolbar.Children, c => c.Name == "InspectorToolbarSection");
        Assert.True(Named("InfoBar").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Inspector_DropsOnEmptyRightSideOfToolbar()
    {
        Open();
        _vm!.MoveWindows = true;
        Pump();
        var window = _window!;
        var toolbar = window.FindControl<WrapPanel>("Toolbar")!;
        var row = (Control)toolbar.Parent!;
        var start = At(Named("MoveHandleI"), 0.5, 0.5);
        var end = At(row, 0.99, 0.5);
        Assert.True(end.X > At(toolbar, 1, 0).X);
        var marker = window.FindControl<Border>("InspectorDropMarker")!;
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(end);
        Pump();
        Assert.True(marker.IsVisible);
        window.MouseUp(end, MouseButton.Left);
        Pump();
        Assert.False(marker.IsVisible);
        Assert.NotNull(_vm.InspectorToolbarPosition);
        Assert.Contains(toolbar.Children, c => c.Name == "InspectorToolbarSection");
    }

    [AvaloniaFact]
    public void Inspector_CanBeDraggedBackBelowTabs_WhenPathIsHidden()
    {
        Open();
        _vm!.InspectorToolbarPosition = 3;
        _vm.MoveWindows = true;
        _vm.ShowFileLocation = false;
        Pump();
        var window = _window!;
        var toolbar = window.FindControl<WrapPanel>("Toolbar")!;
        var section = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        var handle = section.Children.OfType<Border>().Single(c => c.Name == "InspectorToolbarHandle");
        var start = At(handle, 0.5, 0.5);
        window.MouseDown(start, MouseButton.Left);
        Pump();
        var target = Named("InspectorReturnTarget");
        Assert.True(target.IsEffectivelyVisible);
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Pump();
        Assert.False(target.IsVisible);
        Assert.Equal(3, _vm.InspectorToolbarPosition);
        window.MouseUp(start, MouseButton.Left);
        window.MouseDown(start, MouseButton.Left);
        Pump();
        Assert.True(target.IsEffectivelyVisible);
        var end = At(target, 0.5, 0.5);
        window.MouseMove(end);
        window.MouseUp(end, MouseButton.Left);
        Pump();
        Assert.Null(_vm.InspectorToolbarPosition);
        Assert.False(target.IsVisible);
        Assert.True(Named("InfoBar").IsEffectivelyVisible);
        Assert.True(At(Named("InfoBar"), 0, 0).Y < At(Named("PanelScroll"), 0, 0).Y);
        Assert.False(Named("PathLine").IsVisible);
    }

    [AvaloniaFact]
    public void Inspector_WidthCanBeResizedAndRestored()
    {
        Open();
        _vm!.InspectorToolbarPosition = 3;
        Pump();
        var window = _window!;
        var toolbar = window.FindControl<WrapPanel>("Toolbar")!;
        var section = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        var grip = section.Children.OfType<Border>().Single(c => c.Name == "InspectorResizeGrip");
        Assert.False(grip.IsVisible);
        var before = section.Bounds.Width;
        _vm.MoveWindows = true;
        Pump();
        Assert.True(grip.IsEffectivelyVisible);
        Drag(grip, new Vector(90, 0));
        Assert.InRange(section.Bounds.Width, before + 89, before + 91);
        Assert.Equal(before + 90, _vm.InspectorToolbarWidth, 1);
        Drag(grip, new Vector(-40, 0));
        Assert.Equal(before + 50, _vm.InspectorToolbarWidth, 1);
        _vm.MoveWindows = false;
        Pump();
        Assert.False(grip.IsVisible);
        Drag(grip, new Vector(60, 0));
        Assert.Equal(before + 50, _vm.InspectorToolbarWidth, 1);
        var saved = System.Text.Json.JsonSerializer.Deserialize<LastOpen>(System.Text.Json.JsonSerializer.Serialize(_vm.LastOpen()))!;
        window.Close();
        _vm.Dispose();
        _window = null;
        Open(saved);
        toolbar = _window!.FindControl<WrapPanel>("Toolbar")!;
        section = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        Assert.Equal(before + 50, section.Bounds.Width, 1);
        Menu("Cmd_ResetWindows").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Pump();
        Assert.Equal(AppShell.DefaultInspectorToolbarWidth, _vm!.InspectorToolbarWidth);
    }

    [AvaloniaFact]
    public void Inspector_CanFillTheEntireToolbar_AndRestoreItsWidth()
    {
        Open();
        _vm!.InspectorToolbarPosition = 3;
        _vm.MoveWindows = true;
        Pump();
        var window = _window!;
        var toolbar = window.FindControl<WrapPanel>("Toolbar")!;
        var area = window.FindControl<DockPanel>("ToolbarArea")!;
        var section = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        var grip = section.Children.OfType<Border>().Single(c => c.Name == "InspectorResizeGrip");
        Assert.True(area.Bounds.Width > 1200);
        var start = At(grip, 0.5, 0.5);
        var edge = new Point(At(area, 1, 0).X - 2, start.Y);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(edge);
        window.MouseUp(edge, MouseButton.Left);
        Pump();
        Assert.Equal(area.Bounds.Width, section.Bounds.Width, 1);
        Assert.Equal(area.Bounds.Width, _vm.InspectorToolbarWidth, 1);
        var saved = System.Text.Json.JsonSerializer.Deserialize<LastOpen>(System.Text.Json.JsonSerializer.Serialize(_vm.LastOpen()))!;
        window.Close();
        _vm.Dispose();
        _window = null;
        Open(saved);
        var reopened = _window!;
        area = reopened.FindControl<DockPanel>("ToolbarArea")!;
        section = reopened.FindControl<WrapPanel>("Toolbar")!.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        Assert.Equal(area.Bounds.Width, section.Bounds.Width, 1);
    }

    [AvaloniaFact]
    public void Inspector_NarrowWindow_KeepsResizeGripReachable()
    {
        Open();
        _vm!.InspectorToolbarPosition = 3;
        _vm.InspectorToolbarWidth = 1000;
        _vm.MoveWindows = true;
        _window!.Width = 600;
        Pump();
        var toolbar = _window.FindControl<WrapPanel>("Toolbar")!;
        var section = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        var grip = section.Children.OfType<Border>().Single(c => c.Name == "InspectorResizeGrip");
        Assert.True(At(grip, 1, 0).X <= _window.ClientSize.Width);
        var start = At(grip, 0.5, 0.5);
        _window.MouseDown(start, MouseButton.Left);
        _window.MouseMove(start + new Vector(-80, 0));
        _window.MouseUp(start + new Vector(-80, 0), MouseButton.Left);
        Pump();
        Assert.True(_vm.InspectorToolbarWidth < 1000);
    }

    [AvaloniaFact]
    public void Inspector_DragOutsideToolbar_ClearsPreviewAndDoesNotMove()
    {
        Open();
        _vm!.MoveWindows = true;
        Pump();
        var window = _window!;
        var toolbar = window.FindControl<WrapPanel>("Toolbar")!;
        var marker = window.FindControl<Border>("InspectorDropMarker")!;
        var start = At(Named("MoveHandleI"), 0.5, 0.5);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(At(toolbar, 0.5, 0.5));
        Pump();
        Assert.True(marker.IsVisible);
        var outside = At(Named("ResultsColumn"), 0.5, 0.5);
        window.MouseMove(outside);
        Pump();
        Assert.False(marker.IsVisible);
        window.MouseUp(outside, MouseButton.Left);
        Pump();
        Assert.Null(_vm.InspectorToolbarPosition);
    }

    [AvaloniaFact]
    public void MoveHandles_StayInsideTheScrolledViewport()
    {
        Open();
        _window!.Width = 600;
        _vm!.MoveWindows = true;
        Pump();
        var scroll = (ScrollViewer)Named("PanelScroll");
        Assert.True(scroll.Extent.Width > scroll.Viewport.Width);
        scroll.Offset = new Vector(scroll.Extent.Width - scroll.Viewport.Width, 0);
        Pump();
        var viewportLeft = At(scroll, 0, 0).X;
        var viewportRight = viewportLeft + scroll.Viewport.Width;
        foreach (var id in "CADPFR")
        {
            var handle = Named("MoveHandle" + id);
            if (!handle.IsEffectivelyVisible) continue;
            Assert.InRange(At(handle, 0, 0).X, viewportLeft - 1, viewportRight + 1);
            Assert.InRange(At(handle, 1, 0).X, viewportLeft - 1, viewportRight + 1);
        }
    }

    [AvaloniaFact]
    public void FileLocation_CanBeHiddenAndRestoredFromSession()
    {
        Open();
        var item = Menu("Cmd_ShowFileLocation");
        Assert.True(item.IsChecked);
        Assert.True(Named("PathLine").IsEffectivelyVisible);
        item.Command!.Execute(null);
        Pump();
        Assert.False(item.IsChecked);
        Assert.False(Named("PathLine").IsEffectivelyVisible);
        var saved = _vm!.LastOpen();
        Assert.False(saved.ShowFileLocation);
        _window!.Close();
        _vm.Dispose();
        _window = null;
        Open(saved);
        Assert.False(Named("PathLine").IsEffectivelyVisible);
        Menu("Cmd_ShowFileLocation").Command!.Execute(null);
        Pump();
        Assert.True(Named("PathLine").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void HiddenPanels_ReturnToTheirPlace_AndResultsMenuStillMovesResults()
    {
        Open();
        _vm!.ExpertSplits = PaneSplits.Default with { Arrangement = "D|APF|C|R" };
        Pump();
        _vm.TogglePanelCommand.Execute(Panels.Drawing);
        Pump();
        _vm.TogglePanelCommand.Execute(Panels.Drawing);
        Pump();
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("LeftGrid"), 0, 0).X);
        _vm.PlaceResultsCommand.Execute(PaneSplits.ResultsLeft);
        Pump();
        Assert.True(_vm.IsResultsLeft);
        Assert.True(At(Named("ResultsColumn"), 0, 0).X < At(Named("DrawingPane"), 0, 0).X);
        _vm.PlaceResultsCommand.Execute(PaneSplits.ResultsRight);
        Pump();
        Assert.True(_vm.IsResultsRight);
        Assert.True(At(Named("ResultsColumn"), 0, 0).X > At(Named("LeftGrid"), 0, 0).X);
    }

    [AvaloniaFact]
    public void CompactAndResults_CanBeMovedIndependently()
    {
        Open();
        _vm!.TogglePanelCommand.Execute(Panels.Compact);
        _vm.MoveWindows = true;
        Pump();
        Move('D', "LeftGrid", 0.02, 0.5);
        Move('C', "DrawingPane", 0.98, 0.5);
        _vm.TogglePanelCommand.Execute(Panels.Caliber);
        _vm.TogglePanelCommand.Execute(Panels.Projectile);
        _vm.TogglePanelCommand.Execute(Panels.Propellant);
        Pump();
        Assert.Equal("D|C|A|PF|R", _vm.ExpertSplits.Arrangement);
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("CompactGrid"), 0, 0).X);
        Assert.True(At(Named("CompactGrid"), 0, 0).X < At(Named("ResultsColumn"), 0, 0).X);
        Move('R', "DrawingPane", 0.02, 0.5);
        Assert.True(At(Named("ResultsColumn"), 0, 0).X < At(Named("DrawingPane"), 0, 0).X);
        Assert.True(_vm.IsResultsLeft);
    }

    [AvaloniaFact]
    public void CompactMode_DrawingCompactAndResults_CanBeArrangedAndRestored()
    {
        Open();
        _vm!.ExpertMode = false;
        _vm.TogglePanelCommand.Execute(Panels.Drawing);
        _vm.MoveWindows = true;
        Pump();
        Move('D', "CompactGrid", 0.02, 0.5);
        Assert.Equal("D|C|A|PF|R", _vm.CompactSplits.Arrangement);
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("CompactGrid"), 0, 0).X);
        Assert.True(At(Named("CompactGrid"), 0, 0).X < At(Named("ResultsColumn"), 0, 0).X);
        var session = _vm.LastOpen();
        _window!.Close();
        _vm.Dispose();
        _window = null;
        Open(session);
        Assert.False(_vm!.ExpertMode);
        Assert.Equal("D|C|A|PF|R", _vm.CompactSplits.Arrangement);
        Assert.True(At(Named("DrawingPane"), 0, 0).X < At(Named("CompactGrid"), 0, 0).X);
        Assert.True(At(Named("CompactGrid"), 0, 0).X < At(Named("ResultsColumn"), 0, 0).X);
    }

    [AvaloniaFact]
    public void CartridgeProperties_CanMove_AndCanceledDragDoesNotChangeTheLayout()
    {
        Open();
        _vm!.MoveWindows = true;
        Pump();
        var start = At(Named("MoveHandleA"), 0.5, 0.5);
        var target = At(Named("ResultsColumn"), 0.98, 0.5);
        var window = _window!;
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(target);
        _vm.MoveWindows = false;
        window.MouseUp(target, MouseButton.Left);
        Pump();
        Assert.Null(_vm.ExpertSplits.Arrangement);
        _vm.MoveWindows = true;
        Pump();
        Move('A', "ResultsColumn", 0.98, 0.5);
        Assert.Equal("C|D|PF|R|A", _vm.ExpertSplits.Arrangement);
        Assert.True(At(Named("LeftGrid"), 0, 0).X > At(Named("ResultsColumn"), 0, 0).X);
    }

    [AvaloniaFact]
    public void ResultsCheckmarks_IgnoreHiddenColumns()
    {
        Open();
        _vm!.ExpertSplits = PaneSplits.Default with { Arrangement = "C|R|AD|PF" };
        Pump();
        Assert.True(_vm.IsResultsLeft);
        _vm.TogglePanelCommand.Execute(Panels.Compact);
        Pump();
        Assert.True(_vm.IsResultsMiddle);
        _vm.TogglePanelCommand.Execute(Panels.Compact);
        Pump();
        Assert.True(_vm.IsResultsLeft);
    }

    [AvaloniaFact]
    public void LayoutIsSharedAcrossMainWindows_ButMoveModeIsLocal()
    {
        var group = new MainWindows();
        using var first = new MainWindowViewModel(_ws, _db, TestUserDb.Unused(), new FakeDialogs(), a => a(), group: group);
        using var second = first.Sibling();
        first.MoveWindows = true;
        first.KeepSplits(first.ExpertSplits with { Arrangement = "D|APF|C|R" });
        Assert.Equal("D|APF|C|R", second.ExpertSplits.Arrangement);
        Assert.True(first.MoveWindows);
        Assert.False(second.MoveWindows);
        first.ShowFileLocation = false;
        Assert.False(second.ShowFileLocation);
        Assert.False(group.Session().ShowFileLocation);
        first.InspectorToolbarPosition = 3;
        Assert.Equal(3, second.InspectorToolbarPosition);
        Assert.Equal(3, group.Session().InspectorToolbarPosition);
        first.InspectorToolbarWidth = 470;
        Assert.Equal(470, second.InspectorToolbarWidth);
        Assert.Equal(470, group.Session().InspectorToolbarWidth);
        Assert.Equal("D|APF|C|R", group.Session().ExpertSplits!.Arrangement);
    }

    [AvaloniaFact]
    public void CustomSplitters_ResizeAndRestore_WithoutSqueezingNewRows()
    {
        Open();
        _vm!.ExpertSplits = PaneSplits.Default with { Arrangement = "D|AP|F|C|R" };
        Pump();
        var grid = (Grid)Named("CustomPanelGrid");
        var split = grid.Children.OfType<GridSplitter>().First();
        var beforeWidth = Named("DrawingPane").Bounds.Width;
        Drag(split, new Vector(60, 0));
        Assert.InRange(Named("DrawingPane").Bounds.Width, beforeWidth + 50, beforeWidth + 70);
        Assert.NotNull(_vm.ExpertSplits.PanelWidths);
        var projectile = Named("ProjectileGrid");
        var rows = (Grid)projectile.Parent!;
        var rowSplit = rows.Children.OfType<GridSplitter>().Single();
        var beforeHeight = Named("LeftGrid").Bounds.Height;
        Drag(rowSplit, new Vector(0, 60));
        Assert.InRange(Named("LeftGrid").Bounds.Height, beforeHeight + 50, beforeHeight + 70);
        var savedHeight = Named("LeftGrid").Bounds.Height;
        var savedWidth = Named("DrawingPane").Bounds.Width;
        var session = _vm.LastOpen();
        _window!.Close();
        _vm.Dispose();
        _window = null;
        Open(session);
        Pump();
        Assert.InRange(Named("DrawingPane").Bounds.Width, savedWidth - 2, savedWidth + 2);
        Assert.InRange(Named("LeftGrid").Bounds.Height, savedHeight - 2, savedHeight + 2);
        _vm!.MoveWindows = true;
        Pump();
        Move('F', "ProjectileGrid", 0.5, 0.98);
        Assert.True(Named("PropellantGrid").Bounds.Height > 100);
    }

    void Drag(Control control, Vector by)
    {
        var start = At(control, 0.5, 0.5);
        var window = _window!;
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + by / 2);
        window.MouseMove(start + by);
        window.MouseUp(start + by, MouseButton.Left);
        Pump();
    }

    public void Dispose()
    {
        _window?.Close();
        _vm?.Dispose();
        _ws.Dispose();
        _db.Dispose();
    }
}
