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
