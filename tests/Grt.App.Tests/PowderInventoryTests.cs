// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Grt.App.ViewModels;
using Grt.App.Views;
using Grt.Core;
using Grt.Engine;
using Xunit;

namespace Grt.App.Tests;

/// <summary>Parametric powder search's inventories and which powders it uses, on a load made here (no sample files).</summary>
public class PowderInventoryTests
{
    sealed class Fx : IDisposable
    {
        public readonly Workspace Ws = new(new Settings(), TimeSpan.FromMilliseconds(20));
        public readonly LoadDocument Doc;
        public readonly FakeDialogs Dialogs = new();
        public readonly PowderSynthesisPrefs Prefs = new();
        public readonly PowderRow[] Rows;

        public Fx()
        {
            Doc = Ws.New();
            foreach (var (k, v) in new[] { ("k", "1.23"), ("Qex", "3900"), ("Ba", "0.5"), ("a0", "1.5"), ("z1", "0.45") })
                Doc.Set("propellant", k, v);
            double own = PowderSearch.OfLoad(Doc).Brp;
            Assert.True(own > 0);
            PowderRow Row(string maker, string name, string lot, double part, bool user = false) =>
                new(new(maker, name, lot, own * part, own * part, own * part), user, _ => "");
            Rows =
            [
                Row("Winchester", "StaBall HD", "2023/08/18", 1.5), Row("Hodgdon", "Varget", "2021-05-12", 1),
                Row("Alliant", "Reloder 15", "2021-01-07", 1.02), Row("Hodgdon", "CFE-BLK", "2020-10-02", 0.5),
                Row("Hodgdon", "Varget", "2021-05-12", 0.99, user: true), Row("IMR", "4064", "2020-12-12", 1.04),
            ];
        }

        public PowderSynthesisViewModel Vm() => new(Doc, () => Ws.Units, new Settings(), Rows, Dialogs, Prefs);
        public PowderItem[] Items(params int[] rows) => rows.Select(i => new PowderItem(Rows[i])).ToArray();
        public void Dispose() => Ws.Dispose();
    }

    static string[] Names(IEnumerable<PowderItem> items) => items.Select(p => p.Maker + " " + p.Name).ToArray();

    [AvaloniaFact]
    public async Task Search_FollowsEachSetting_WithinTheInventory()
    {
        using var fx = new Fx();
        var vm = fx.Vm();
        Assert.Empty(vm.Powders);   // the databases have near ones, the inventory none
        Assert.Equal(Strings.Get("Synth_InvEmpty"), vm.EmptyText);
        await vm.Inventory.AddAsync(fx.Items(0, 1, 2, 4));
        Assert.Equal(["Alliant Reloder 15", "Hodgdon Varget", "Hodgdon Varget"], Names(vm.Powders));   // not IMR 4064
        await vm.Inventory.AddAsync(fx.Items(3, 5));
        Assert.Equal(4, vm.Powders.Count);
        vm.ToleranceText = "25";
        Assert.Equal(3, vm.Powders.Count);
        vm.Range = PowderRange.Above;
        Assert.Equal(["Alliant Reloder 15", "Hodgdon Varget"], Names(vm.Powders));
        vm.Source = PowderSource.User;
        Assert.Empty(vm.Powders);
        Assert.Equal("Powders that will be used: 0", vm.PowdersText);
        vm.Range = PowderRange.Both;
        Assert.Same(fx.Rows[4], Assert.Single(vm.Powders).Row);
        vm.ToleranceText = "";
        Assert.Empty(vm.Powders);
    }

    [AvaloniaFact]
    public async Task Manual_UsesTheWholeInventory_WhateverTheSearch()
    {
        using var fx = new Fx();
        var vm = fx.Vm();
        vm.ToleranceText = "1";
        vm.Manual = true;
        Assert.Empty(vm.Powders);
        Assert.Equal(Strings.Get("Synth_InvEmpty"), vm.EmptyText);
        await vm.Inventory.AddAsync(fx.Items(0, 3, 0));
        Assert.Equal(["Hodgdon CFE-BLK", "Winchester StaBall HD"], Names(vm.Powders));
        Assert.Equal("", vm.EmptyText);
        await vm.Inventory.AddAsync(fx.Items(3, 2));   // one is there already
        Assert.Equal(3, vm.Powders.Count);
        await vm.Inventory.RemoveAsync(fx.Items(0));
        Assert.Equal(["Alliant Reloder 15", "Hodgdon CFE-BLK"], Names(vm.Powders));

        vm.IsSearch = true;
        Assert.Empty(vm.Powders);
        vm.ToleranceText = "30";
        Assert.Equal(["Alliant Reloder 15"], Names(vm.Powders));
    }

    /// <summary>The user's own powder and the database's of the same names are two powders.</summary>
    [AvaloniaFact]
    public async Task SameNames_OwnAndDatabase_AreKeptApart()
    {
        using var fx = new Fx();
        var inv = fx.Vm().Inventory;
        await inv.AddAsync(fx.Items(4));
        Assert.Same(fx.Rows[4], Assert.Single(inv.Items).Row);
        Assert.Same(fx.Rows[4], Assert.Single(inv.Listed, c => c.InInventory).Item.Row);
        await inv.AddAsync(fx.Items(1));
        await inv.RemoveAsync(fx.Items(4));
        Assert.Same(fx.Rows[1], Assert.Single(inv.Items).Row);
    }

    [AvaloniaFact]
    public void AllPowders_ByMaker_FilteredByMakerAndSearch()
    {
        using var fx = new Fx();
        var inv = fx.Vm().Inventory;
        Assert.Equal(["All", "Alliant", "Hodgdon", "IMR", "Winchester"], inv.Makers);
        Assert.Equal(["Alliant", "Hodgdon", "Hodgdon", "Hodgdon", "IMR", "Winchester"], inv.Listed.Select(c => c.Item.Maker));
        inv.MakerIndex = 2;
        Assert.Equal(3, inv.Listed.Count);
        inv.Search = "cfe";
        Assert.Equal("CFE-BLK", Assert.Single(inv.Listed).Item.Name);
        inv.MakerIndex = 0;
        inv.Search = "win hd";
        Assert.Equal("StaBall HD", Assert.Single(inv.Listed).Item.Name);
    }

    [AvaloniaFact]
    public async Task Inventories_New_Copy_Rename_Delete()
    {
        using var fx = new Fx();
        var inv = fx.Vm().Inventory;
        await inv.AddAsync(fx.Items(0));
        fx.Dialogs.TextAnswers.Enqueue(" Rifle ");
        await inv.NewCommand.ExecuteAsync(null);
        Assert.Equal(("Rifle", 0), (inv.SelectedName, inv.Items.Count));
        await inv.AddAsync(fx.Items(1, 2));
        fx.Dialogs.TextAnswers.Enqueue("rifle");   // taken
        await inv.CopyCommand.ExecuteAsync(null);
        Assert.Equal(Strings.Format("Synth_InvNameTaken", "rifle"), Assert.Single(fx.Dialogs.Errors));
        fx.Dialogs.TextAnswers.Enqueue("Pistol");
        await inv.CopyCommand.ExecuteAsync(null);
        Assert.Equal(("Pistol", 2), (inv.SelectedName, inv.Items.Count));
        fx.Dialogs.TextAnswers.Enqueue("Handgun");
        await inv.RenameCommand.ExecuteAsync(null);
        Assert.Equal(["Handgun", "My powder inventory", "Rifle"], inv.Names);
        Assert.Equal("Handgun", inv.SelectedName);
        fx.Dialogs.TextAnswers.Enqueue(null);   // canceled
        await inv.NewCommand.ExecuteAsync(null);
        fx.Dialogs.Confirms.Enqueue(true);
        await inv.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(["My powder inventory", "Rifle"], inv.Names);
        Assert.Equal(["Winchester StaBall HD"], Names(inv.Items));
    }

    /// <summary>Two windows share the inventories; each keeps its own choice, and a closed one no longer follows.</summary>
    [AvaloniaFact]
    public async Task TwoWindows_ShareTheInventories()
    {
        using var fx = new Fx();
        var a = fx.Vm();
        await a.Inventory.AddAsync(fx.Items(0));
        a.Manual = true;
        var b = fx.Vm();
        Assert.True(b.Manual);
        Assert.Single(b.Powders);
        fx.Dialogs.TextAnswers.Enqueue("Other");
        await b.Inventory.NewCommand.ExecuteAsync(null);
        Assert.Empty(b.Powders);
        Assert.Single(a.Powders);
        await a.Inventory.AddAsync(fx.Items(1));
        Assert.Equal((2, 0), (a.Powders.Count, b.Powders.Count));
        b.Inventory.SelectedName = "My powder inventory";
        Assert.Equal(2, b.Powders.Count);
        b.Closed();
        await a.Inventory.AddAsync(fx.Items(2));
        Assert.Equal((3, 2), (a.Powders.Count, b.Powders.Count));
    }

    [AvaloniaFact]
    public void MissingPowders_AreCounted_AndStayInTheInventory()
    {
        using var fx = new Fx();
        fx.Prefs.Inventories.Put(new("Mine", [new("Gone", "X", ""), InventoryPowder.Of(fx.Rows[0])]));
        var inv = fx.Vm().Inventory;
        Assert.Single(inv.Items);
        Assert.Equal(Strings.Format("Synth_InvMissing", 1), inv.MissingText);
        _ = inv.RemoveAsync(fx.Items(0));
        Assert.Equal("Gone", Assert.Single(fx.Prefs.Inventories.Find("Mine")!.Powders).Maker);
    }

    async Task Open(Fx fx, PowderSynthesisViewModel vm, string name, string xml)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, name + ".xml");
            File.WriteAllText(path, xml);
            fx.Dialogs.SearchConfigOpens.Enqueue(path);
            await vm.OpenConfigCommand.ExecuteAsync(null);
            Assert.Empty(fx.Dialogs.Errors);
        }
        finally { dir.Delete(true); }
    }

    /// <summary>A configuration brings the powders it was saved with: as the search when that finds them, else as an
    /// inventory of its own; the user's inventory is not touched.</summary>
    [AvaloniaFact]
    public async Task OpenConfiguration_UsesItsPowders()
    {
        using var fx = new Fx();
        var vm = fx.Vm();
        await vm.Inventory.AddAsync(fx.Items(0, 1, 2));
        var search = vm.ToConfig().ToXml();
        vm.Manual = true;
        var manual = vm.ToConfig().ToXml();

        await Open(fx, vm, "search", search);
        Assert.False(vm.Manual);
        Assert.Equal(2, vm.Powders.Count);
        await Open(fx, vm, "manual", manual);   // an inventory has just these: it is used
        Assert.True(vm.Manual);
        Assert.Equal("My powder inventory", vm.Inventory.SelectedName);
        await vm.Inventory.AddAsync(fx.Items(5));
        await Open(fx, vm, "manual", manual);
        Assert.Equal(("manual", 3), (vm.Inventory.SelectedName, vm.Powders.Count));
        Assert.Equal(4, fx.Prefs.Inventories.Find("My powder inventory")!.Powders.Count);

        await Open(fx, vm, "settings", System.Text.RegularExpressions.Regex.Replace(manual, "(?s) *<ViaSynthesisPropellantList>.*</ViaSynthesisPropellantList>\n", ""));
        Assert.True(vm.Manual);   // no list in the file: the powders stay
        Assert.Equal("manual", vm.Inventory.SelectedName);
    }

    [AvaloniaFact]
    public async Task Start_WithoutPowders_SaysSo()
    {
        using var fx = new Fx();
        var vm = fx.Vm();
        vm.Manual = true;
        vm.P.Enabled = true;
        (vm.P.MinText, vm.P.MaxText) = ("3000", "4000");
        await vm.StartCommand.ExecuteAsync(null);
        Assert.Equal([Strings.Get("Synth_NoPowders")], fx.Dialogs.Errors);
    }

    static (PowderSynthesisViewModel Vm, IReadOnlyList<PowderRow> Rows) Rifle(Fx fx, Settings? settings = null)
    {
        // a 7 mm rifle load and a powder of its burn rate (SevenCreedmoorFixture's values, which starts from a sample)
        foreach (var (k, v) in new[] { ("Dz", 7.2136), ("oal", 70.739), ("caselen", 48.77) }) fx.Doc.SetNumber("caliber", k, v, "mm");
        fx.Doc.SetNumber("caliber", "Aeff", 39.9, "mm2");
        fx.Doc.SetNumber("caliber", "casevol", 3.41, "cm3");
        fx.Doc.SetNumber("caliber", "pMaxZul", 4300, "bar");
        fx.Doc.SetNumber("caliber", "ps", 250, "bar");
        fx.Doc.SetNumber("caliber", "sebert", 3, "");
        fx.Doc.SetNumber("gun", "xe", 609.6, "mm");
        foreach (var (k, v, unit) in new[] { ("glen", 28.8, "mm"), ("Dbul", 7.21, "mm"), ("mp", 7.776, "g"), ("gdepth", 6.83, "mm"),
            ("gtaildiaA", 7.2, "mm"), ("gtaildiaB", 6, "mm"), ("gtailh", 2.2, "mm"), ("gtailtype", 2, "") })
            fx.Doc.SetNumber("projectile", k, v, unit);
        fx.Doc.SetNumber("propellant", "mc", 2.9, "g");
        Dictionary<string, string> Powder(string name) => new(StringComparer.OrdinalIgnoreCase)
        {
            ["mname"] = "Shooters World", ["pname"] = name, ["lotid"] = "2021-03-17", ["Ba"] = "0.5221", ["Qex"] = "3730", ["k"] = "1.2409",
            ["eta"] = "1", ["a0"] = "2.0027", ["a1"] = "0", ["z1"] = "0.4782", ["z2"] = "0.7917", ["pc"] = "1580", ["pcd"] = "970", ["pt"] = "21",
            ["tcc"] = "0", ["tch"] = "0",
        };
        var rows = PowderSearch.Rows(new[] { "A", "B", "C" }.Select(Powder), []);
        var vm = new PowderSynthesisViewModel(fx.Doc, () => fx.Ws.Units, settings ?? new Settings(), rows, fx.Dialogs, fx.Prefs);
        return (vm, rows);
    }

    /// <summary>A whole run over an inventory: each of its powders is worked out, none of the others.</summary>
    [AvaloniaFact]
    public async Task Start_Manual_WorksOutEachPowderOfTheInventory()
    {
        using var fx = new Fx();
        var (vm, rows) = Rifle(fx);
        await vm.Inventory.AddAsync([new(rows[2]), new(rows[0])]);
        vm.Manual = true;
        vm.P.Enabled = true;
        (vm.P.MinText, vm.P.MaxText) = ("3000", "3400");
        await vm.StartCommand.ExecuteAsync(null);
        Assert.Empty(fx.Dialogs.Errors);
        Assert.Equal(Strings.Format("Synth_Finished", 2, 0), vm.ProgressText);
        Assert.Equal(["Shooters World A 2021-03-17", "Shooters World C 2021-03-17"], vm.Results.Select(r => r.Name));
        Assert.All(vm.Results, r => Assert.False(r.Marks.P.Out));
    }

    /// <summary>A powder Kolbe's model can't work out is discarded alone: the powders after it are still searched (it
    /// was taken for a case without room, which ended the run).</summary>
    [AvaloniaFact]
    public async Task Start_KolbesModel_APowderItCannotWorkOutDoesNotStopTheRun()
    {
        using var fx = new Fx();
        var settings = new Settings
        {
            Model = InteriorModel.Bnp1,
            Bnp1Powder = load => PowderSearch.OfLoad(new LoadDocument(load)).Name == "A" ? null : new Bnp1Powder(Bnp1Base.Single, GrtLoad.Parse(load).P.Ba),
        };
        var (vm, rows) = Rifle(fx, settings);
        await vm.Inventory.AddAsync(rows.Select(r => new PowderItem(r)));
        vm.Manual = true;
        vm.P.Enabled = true;
        (vm.P.MinText, vm.P.MaxText) = ("2000", "3400");
        await vm.StartCommand.ExecuteAsync(null);
        Assert.Equal(Strings.Format("Synth_Finished", 2, 1), vm.ProgressText);
        Assert.Equal(["Shooters World B 2021-03-17", "Shooters World C 2021-03-17"], vm.Results.Select(r => r.Name));
    }

    /// <summary>Neither the target nor the load ratio minimum may lose a powder that has a charge inside every limit:
    /// GRT's search gives up when its first charge is already past the target.</summary>
    [AvaloniaTheory]
    [InlineData("", "")]
    [InlineData("3390", "")]
    [InlineData("3010", "")]
    [InlineData("", "10")]
    [InlineData("3010", "at")]   // the load ratio of a charge inside the pressure limits, over the target
    public async Task Start_KeepsEachPowderWithAChargeInsideTheLimits(string target, string lvMin)
    {
        using var fx = new Fx();
        var (vm, rows) = Rifle(fx);
        await vm.Inventory.AddAsync([new(rows[0])]);
        vm.Manual = true;
        vm.P.Enabled = true;
        (vm.P.MinText, vm.P.MaxText) = ("3000", "3400");
        foreach (var f in vm.Filters) (f.Min, f.Max) = (true, true);
        double at = 0;
        if (lvMin == "at")
        {
            vm.P.TargetText = "3390";
            await vm.StartCommand.ExecuteAsync(null);
            at = Assert.Single(vm.Results).Result.LoadRatio * 100 - 0.2;
            lvMin = at.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture);
        }
        vm.P.TargetText = target;
        if (lvMin.Length > 0) (vm.LvEnabled, vm.LvMinText, vm.LvMaxText) = (true, lvMin, "120");
        await vm.StartCommand.ExecuteAsync(null);
        var r = Assert.Single(vm.Results).Result;
        Assert.InRange(r.MaxPressure, 2999.5, 3400.5);
        Assert.True(r.LoadRatio * 100 >= at);
        Assert.Equal(0, vm.Discarded);
    }

    /// <summary>The window's controls: add and remove, the inventory boxes of both tabs through a new inventory and a
    /// rename, and the modes.</summary>
    [AvaloniaFact]
    public async Task Window_Controls()
    {
        using var fx = new Fx();
        var vm = fx.Vm();
        var w = new PowderSynthesisWindow { DataContext = vm };
        w.Show();
        try
        {
            T Get<T>(string name) where T : Control => w.FindControl<T>(name)!;
            void Click(string name)
            {
                Get<Button>(name).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
            }
            void Shot(string name)
            {
                Dispatcher.UIThread.RunJobs();
                if (Environment.GetEnvironmentVariable("GRT_CAPTURE_DIR") is { Length: > 0 } dir)
                    w.CaptureRenderedFrame()!.Save(Path.Combine(dir, name), PngBitmapEncoderOptions.Default);
            }

            var tabs = Get<TabControl>("Tabs");
            Assert.Equal(0, tabs.SelectedIndex);   // an empty inventory: start there
            Dispatcher.UIThread.RunJobs();
            Get<TextBox>("PowderSearchBox").Text = "hodgdon";
            Dispatcher.UIThread.RunJobs();
            var all = Get<ListBox>("AllList");
            Assert.Equal(3, all.ItemCount);
            var db = Get<ComboBox>("DatabaseBox");
            Assert.Equal(["All", "GMP", "User"], db.Items.Cast<string>());
            db.SelectedIndex = 1;
            Assert.Equal(["GMP", "GMP"], all.Items.Cast<PowderChoice>().Select(c => c.Item.Database));
            db.SelectedIndex = 2;
            Assert.Equal("User", Assert.Single(all.Items.Cast<PowderChoice>()).Item.Database);
            db.SelectedIndex = 0;
            Assert.Equal(3, all.ItemCount);
            Assert.True(w.CanResize);
            Assert.True(all.Bounds.Width > 430, $"{all.Bounds.Width}");   // the arrows leave the lists the width
            all.SelectAll();
            Click("InvAddButton");
            Get<TextBox>("PowderSearchBox").Text = "";
            Assert.Equal(3, Get<ListBox>("InventoryList").ItemCount);
            Get<ListBox>("InventoryList").SelectedIndex = 0;
            Click("InvRemoveButton");
            Assert.Equal(2, vm.Inventory.Items.Count);
            fx.Dialogs.TextAnswers.Enqueue("Rifle");
            await vm.Inventory.CopyCommand.ExecuteAsync(null);
            Shot("powdersearch-inventory.png");
            Assert.Equal("Rifle", Get<ComboBox>("InventoryBox").SelectedItem);
            fx.Dialogs.TextAnswers.Enqueue("Bench");
            await vm.Inventory.RenameCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Bench", Get<ComboBox>("InventoryBox").SelectedItem);

            tabs.SelectedIndex = 1;
            vm.ToleranceText = "5";
            Shot("powdersearch-search.png");
            Assert.Equal(1, Get<ListBox>("PowderList").ItemCount);   // one of the inventory's two is near enough
            Assert.Equal("Bench", Get<ComboBox>("DataInventoryBox").SelectedItem);
            Get<RadioButton>("ManualMode").IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(vm.Manual);
            Assert.False(Get<RadioButton>("SearchMode").IsChecked);
            Assert.Equal(2, Get<ListBox>("PowderList").ItemCount);
            Shot("powdersearch-manual.png");
            await vm.Inventory.AddAsync(fx.Items(0));
            Get<ComboBox>("DataInventoryBox").SelectedItem = "My powder inventory";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((2, 2), (vm.Powders.Count, Get<ListBox>("MyList").ItemCount));

            tabs.SelectedIndex = 2;
            Shot("powdersearch-shot.png");
            Assert.Equal("Powders that will be used: 2", Get<TextBlock>("PowdersLabel").Text);
        }
        finally { w.Close(); }
    }

    /// <summary>The burnt share and efficiency sorts, up and down, and that the configuration keeps them.</summary>
    [AvaloniaFact]
    public void Results_SortByBurntAndEfficiency()
    {
        using var fx = new Fx();
        var (vm, _) = Rifle(fx);
        foreach (var (name, z, eff) in new[] { ("a", 0.9, 0.31), ("b", 0.8, 0.33), ("c", 1.0, 0.29) })
            vm.Results.Add(new(name, 0, new Result { z = z, Efficiency = eff }, default, [], false, false));
        foreach (var (by, order) in new[] { (SynthSort.BurntUp, "bac"), (SynthSort.BurntDown, "cab"), (SynthSort.EffUp, "cab"), (SynthSort.EffDown, "bac") })
        {
            vm.SortCommand.Execute(by);
            Assert.Equal(order, string.Concat(vm.Results.Select(r => r.Name)));
            Assert.Equal(by switch { SynthSort.BurntUp => "z_up", SynthSort.BurntDown => "z_down", SynthSort.EffUp => "eff_up", _ => "eff_down" },
                vm.ToConfig().SortBy);
        }
        Assert.Equal("efficiency ▼", vm.SortText);
        var again = new PowderSynthesisViewModel(fx.Doc, () => fx.Ws.Units, new Settings(), fx.Rows, fx.Dialogs, new() { Config = vm.ToConfig() });
        Assert.Equal(SynthSort.EffDown, again.SortBy);
    }

    /// <summary>Start synthesis shows the results tab, with the diagram over the list; a refused start stays.</summary>
    [AvaloniaFact]
    public async Task Window_Start_SwitchesToTheResults_DiagramOverTheList()
    {
        using var fx = new Fx();
        var (vm, rows) = Rifle(fx);
        await vm.Inventory.AddAsync(rows.Select(r => new PowderItem(r)));
        vm.Manual = true;
        var w = new PowderSynthesisWindow { DataContext = vm };
        w.Show();
        try
        {
            var tabs = w.FindControl<TabControl>("Tabs")!;
            Assert.Equal(1, tabs.SelectedIndex);   // the inventory has powders
            tabs.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            var start = w.FindControl<Button>("StartButton")!;
            start.Command!.Execute(null);   // no target yet
            Assert.Equal(2, tabs.SelectedIndex);

            vm.P.Enabled = true;
            (vm.P.MinText, vm.P.MaxText) = ("3000", "3400");
            start.Command.Execute(null);
            Assert.True(vm.Busy);
            Assert.Equal(3, tabs.SelectedIndex);
            Dispatcher.UIThread.RunJobs();
            var cancel = w.FindControl<Button>("CancelRunButton")!;
            Assert.Equal(vm.Busy, cancel.IsVisible);
            for (int i = 0; vm.Busy && i < 3000; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(10); }
            Assert.Equal(3, vm.Results.Count);
            Assert.False(cancel.IsVisible);

            var sort = w.FindControl<Button>("SortButton")!;
            Assert.Equal("Sort by", sort.Content);
            foreach (var by in Enum.GetValues<SynthSort>().Where(s => s != SynthSort.None))
            {
                vm.SortCommand.Execute(by);
                Assert.Equal(Strings.Get("Synth_Sort" + by), sort.Content);
                Assert.Matches("[▲▼]$", (string)sort.Content!);
            }
            vm.SortCommand.Execute(SynthSort.VDown);

            vm.SelectedResult = vm.Results[0];
            Dispatcher.UIThread.RunJobs();
            var chart = w.FindControl<ChartView>("SynthChart")!;
            var list = w.FindControl<ListBox>("ResultList")!;
            double Top(Control c) => c.TranslatePoint(default, w)!.Value.Y;
            Assert.True(Top(chart) + chart.Bounds.Height <= Top(list));
            Assert.True(chart.Bounds.Width > w.Width * 0.9 && list.Bounds.Width > w.Width * 0.9);
            if (Environment.GetEnvironmentVariable("GRT_CAPTURE_DIR") is { Length: > 0 } dir)
                w.CaptureRenderedFrame()!.Save(Path.Combine(dir, "powdersearch-results.png"), PngBitmapEncoderOptions.Default);
        }
        finally { w.Close(); }
    }

    /// <summary>The session keeps whether the whole inventory is used.</summary>
    [Fact]
    public void Session_KeepsManual()
    {
        var file = Path.GetTempFileName();
        try
        {
            LastOpen.Write(file, LastOpen.None with { PowderSearchManual = true });
            Assert.True(LastOpen.Read(file).PowderSearchManual);
            Assert.Null(LastOpen.None.PowderSearchManual);
        }
        finally { File.Delete(file); }
    }
}
