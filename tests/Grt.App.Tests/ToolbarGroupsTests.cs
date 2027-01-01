// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Grt.App.ViewModels;
using Grt.App.Views;
using Grt.Core;
using Grt.Engine;
using Xunit;

namespace Grt.App.Tests;

[Collection("IconSet")]
public sealed class ToolbarGroupsTests
{
    static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    static Border Grip(MainWindow window, string id) => window.GetVisualDescendants().OfType<Border>().Single(c => c.Name == "ToolbarGroupGrip" + id);
    static Point At(MainWindow window, Control c, double x = .5) => c.TranslatePoint(new Point(c.Bounds.Width * x, c.Bounds.Height / 2), window)!.Value;

    [Fact]
    public void Order_NormalizesUnknownDuplicatesAndNewSections()
    {
        Assert.Equal(new[] { "b", "a", "c" }, MainWindow.NormalizeToolbarGroupOrder(["b", "missing", "b"], ["a", "b", "c"]));
        Assert.Equal(new[] { "a", "b" }, MainWindow.NormalizeToolbarGroupOrder(null, ["a", "b"]));
    }

    [AvaloniaFact]
    public void ModelSeparatorFollowsConditionalModelAtEnd()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        using var vm = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        var w = new MainWindow(vm, null) { Width = 1800, Height = 900 };
        w.Show();
        Pump();
        var bar = w.FindControl<WrapPanel>("Toolbar")!;
        var model = w.Part<Button>("ModelButton");
        var modelSeparator = Assert.IsType<Separator>(bar.Children[bar.Children.IndexOf(model) + 1]);
        vm.Shell.ToolbarGroupOrder = ["Cmd_New", "DatasheetButton", "Cmd_GunDb", "Cmd_UnitConverter", "UnitsButton", "UpdateButton", "ModelButton"];
        Pump();
        Assert.Same(model, bar.Children[^1]);
        Assert.Same(modelSeparator, bar.Children[^2]);
        Assert.Equal(model.IsVisible, modelSeparator.IsVisible);
        Assert.Equal(6, bar.Children.OfType<Separator>().Count());
        w.Close();
    }

    [AvaloniaFact]
    public void GripsMoveFlatSectionsAndCancelOutsideOrEscape()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        using var vm = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        var w = new MainWindow(vm, null) { Width = 1800, Height = 900 };
        w.Show();
        Pump();
        var toolbar = w.FindControl<WrapPanel>("Toolbar")!;
        var originalControls = toolbar.Children.ToArray();
        Assert.False(Grip(w, "Cmd_New").IsVisible);
        vm.MoveWindows = true;
        Pump();
        var source = Grip(w, "Cmd_New");
        var destination = Grip(w, "Cmd_GunDb");
        Assert.True(source.IsEffectivelyVisible);
        var start = At(w, source);
        var end = At(w, destination, .1);
        w.MouseDown(start, MouseButton.Left);
        w.MouseMove(end);
        w.MouseUp(end, MouseButton.Left);
        Pump();
        Assert.True(Array.IndexOf(vm.Shell.ToolbarGroupOrder, "Cmd_New") > Array.IndexOf(vm.Shell.ToolbarGroupOrder, "DatasheetButton"));
        Assert.Equal(originalControls.Length, toolbar.Children.Count);
        Assert.All(originalControls, c => Assert.Contains(c, toolbar.Children));
        var afterMove = vm.Shell.ToolbarGroupOrder.ToArray();
        start = At(w, source);
        w.MouseDown(start, MouseButton.Left);
        w.MouseMove(new Point(20, w.Bounds.Height - 10));
        w.MouseUp(new Point(20, w.Bounds.Height - 10), MouseButton.Left);
        Pump();
        Assert.Equal(afterMove, vm.Shell.ToolbarGroupOrder);
        start = At(w, source);
        end = At(w, destination);
        w.MouseDown(start, MouseButton.Left);
        w.MouseMove(end);
        w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        w.MouseUp(end, MouseButton.Left);
        Pump();
        Assert.Equal(afterMove, vm.Shell.ToolbarGroupOrder);
        var newButton = toolbar.Children.OfType<Button>().Single(c => Equals(ToolTip.GetTip(c), Strings.Plain("Cmd_New")));
        var clicks = 0;
        newButton.Command = new CommunityToolkit.Mvvm.Input.RelayCommand(() => clicks++);
        var buttonPoint = At(w, newButton);
        w.MouseDown(buttonPoint, MouseButton.Left);
        w.MouseUp(buttonPoint, MouseButton.Left);
        Assert.Equal(1, clicks);
        vm.MoveWindows = false;
        Pump();
        Assert.False(source.IsVisible);
        buttonPoint = At(w, newButton);
        w.MouseDown(buttonPoint, MouseButton.Left);
        w.MouseUp(buttonPoint, MouseButton.Left);
        Assert.Equal(2, clicks);
        w.Close();
    }

    [AvaloniaFact]
    public void WrappedSectionsMoveWithoutSplittingDockedInspector()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        using var vm = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        var w = new MainWindow(vm, null) { Width = 620, Height = 900 };
        w.Show();
        ws.New();
        Pump();
        var toolbar = w.FindControl<WrapPanel>("Toolbar")!;
        var separators = toolbar.Children.OfType<Separator>().ToArray();
        vm.InspectorToolbarPosition = toolbar.Children.IndexOf(separators[1]) + 1;
        vm.MoveWindows = true;
        Pump();
        var inspector = toolbar.Children.OfType<StackPanel>().Single(c => c.Name == "InspectorToolbarSection");
        var source = Grip(w, "UpdateButton");
        var target = Grip(w, "Cmd_New");
        Assert.True(At(w, source).Y > At(w, target).Y);
        var start = At(w, source);
        var end = At(w, target, .1);
        w.MouseDown(start, MouseButton.Left);
        w.MouseMove(end);
        w.MouseUp(end, MouseButton.Left);
        Pump();
        Assert.True(Array.IndexOf(vm.Shell.ToolbarGroupOrder, "UpdateButton") < Array.IndexOf(vm.Shell.ToolbarGroupOrder, "Cmd_New"));
        var index = toolbar.Children.IndexOf(inspector);
        Assert.Equal(vm.InspectorToolbarPosition, index);
        Assert.IsType<Separator>(toolbar.Children[index - 1]);
        Assert.IsType<Separator>(toolbar.Children[index + 1]);
        Assert.Equal(separators.Length + 1, toolbar.Children.OfType<Separator>().Count());
        w.Close();
    }

    [AvaloniaFact]
    public void GroupsCrossTheDockedInspectorInBothDirections()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        using var vm = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        var w = new MainWindow(vm, null) { Width = 2400, Height = 900 };
        w.Show();
        ws.New();
        Pump();
        var bar = w.FindControl<WrapPanel>("Toolbar")!;
        // docked before the last section, the Units button's separator behind it
        vm.InspectorToolbarPosition = bar.Children.IndexOf(w.Part<Button>("BallisticButton")) - (w.Part<Button>("UpdateButton").IsVisible ? 0 : 1);
        vm.MoveWindows = true;
        Pump();
        Control Inspector() => bar.Children.Single(c => c.Name == "InspectorToolbarSection");
        int Index(Control c) => bar.Children.IndexOf(c);
        var newButton = bar.Children.OfType<Button>().Single(c => Equals(ToolTip.GetTip(c), Strings.Plain("Cmd_New")));
        var datasheet = w.Part<Button>("DatasheetButton");
        Assert.True(Index(newButton) < Index(Inspector()));

        void Drag(string id, double side)
        {
            var start = At(w, Grip(w, id));
            var end = At(w, Inspector(), side);
            w.MouseDown(start, MouseButton.Left);
            w.MouseMove(end);
            w.MouseUp(end, MouseButton.Left);
            Pump();
        }

        Drag("Cmd_New", .8);
        Assert.True(Index(newButton) > Index(Inspector()));
        Drag("DatasheetButton", .8);
        Assert.True(Index(datasheet) > Index(Inspector()));
        Assert.True(Index(newButton) > Index(Inspector()));
        Drag("Cmd_New", .2);
        Assert.True(Index(newButton) < Index(Inspector()));
        Assert.True(Index(datasheet) > Index(Inspector()));
        w.Close();
    }

    [AvaloniaFact]
    public void DockedInspectorIsSeparatedFromEveryNeighbour()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        using var vm = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        var w = new MainWindow(vm, null) { Width = 1800, Height = 900 };
        w.Show();
        ws.New();
        Pump();
        var toolbar = w.FindControl<WrapPanel>("Toolbar")!;
        var sections = toolbar.Children.Count;
        var boundaries = toolbar.Children.OfType<Separator>().Select(s => toolbar.Children.IndexOf(s) + 1).Prepend(0).Append(sections).ToArray();
        foreach (var position in boundaries)
        {
            vm.InspectorToolbarPosition = position;
            Pump();
            var shown = toolbar.Children.Where(c => c.IsVisible).ToList();
            var index = shown.FindIndex(c => c.Name == "InspectorToolbarSection");
            if (index > 0) Assert.IsType<Separator>(shown[index - 1]);
            if (index < shown.Count - 1) Assert.IsType<Separator>(shown[index + 1]);
            Assert.DoesNotContain(shown.Zip(shown.Skip(1)), p => p.First is Separator && p.Second is Separator);
        }
        vm.ToggleInspectorCommand.Execute(null);
        Pump();
        Assert.DoesNotContain(toolbar.Children, c => c.Name?.StartsWith("InspectorSeparator") == true);
        vm.InspectorToolbarPosition = null;
        Pump();
        Assert.Equal(sections, toolbar.Children.Count);
        w.Close();
    }

    [AvaloniaFact]
    public void PointerMoveUpdatesOtherWindowAndResetRestoresBoth()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        var group = new MainWindows();
        using var first = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => a(), group: group);
        using var second = first.Sibling();
        var a = new MainWindow(first, null) { Width = 1800, Height = 900 };
        var b = new MainWindow(second, null) { Width = 1800, Height = 900 };
        a.Show();
        b.Show();
        first.MoveWindows = true;
        Pump();
        var start = At(a, Grip(a, "Cmd_New"));
        var end = At(a, Grip(a, "Cmd_GunDb"), .1);
        a.MouseDown(start, MouseButton.Left);
        a.MouseMove(end);
        a.MouseUp(end, MouseButton.Left);
        Pump();
        var bar = b.FindControl<WrapPanel>("Toolbar")!;
        var newButton = bar.Children.OfType<Button>().Single(c => Equals(ToolTip.GetTip(c), Strings.Plain("Cmd_New")));
        var datasheet = b.Part<Button>("DatasheetButton");
        Assert.True(bar.Children.IndexOf(datasheet) < bar.Children.IndexOf(newButton));
        Assert.Equal(first.Shell.ToolbarGroupOrder, second.Shell.ToolbarGroupOrder);
        Assert.False(second.MoveWindows);
        Assert.False(Grip(b, "Cmd_New").IsVisible);
        first.ResetSplits();
        Pump();
        Assert.Empty(second.Shell.ToolbarGroupOrder);
        Assert.True(bar.Children.IndexOf(newButton) < bar.Children.IndexOf(datasheet));
        a.Close();
        b.Close();
    }

    [AvaloniaFact]
    public void OrderIsSharedPersistedAndReset()
    {
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open("no-such-grt.db");
        var group = new MainWindows();
        using var first = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => a(), group: group);
        using var second = first.Sibling();
        first.Shell.ToolbarGroupOrder = ["Cmd_GunDb", "Cmd_New"];
        Assert.Equal(first.Shell.ToolbarGroupOrder, second.Shell.ToolbarGroupOrder);
        var saved = System.Text.Json.JsonSerializer.Deserialize<LastOpen>(System.Text.Json.JsonSerializer.Serialize(group.Session()))!;
        using var restored = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => a());
        restored.LoadDrawingFlags(saved);
        Assert.Equal(first.Shell.ToolbarGroupOrder, restored.Shell.ToolbarGroupOrder);
        first.ResetSplits();
        Assert.Empty(first.Shell.ToolbarGroupOrder);
        Assert.Empty(second.Shell.ToolbarGroupOrder);
    }
}
