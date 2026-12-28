// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Grt.App.ViewModels;
using Grt.App.Views;
using Grt.Core;
using TestSupport;
using Xunit;

namespace Grt.App.Tests;

/// <summary>The Choose a caliber / projectile / propellant list keeps its scroll position when its window comes
/// back to the front (another Space on a Mac, Alt+Tab elsewhere). Coming back gives the focus back to the last
/// clicked or opened row, and the list used to scroll to that row.</summary>
public sealed class DbListScrollTests : IDisposable
{
    readonly string _tmp = Directory.CreateTempSubdirectory("grtdbscroll-").FullName;
    readonly TempUserDb _user = new();
    public void Dispose()
    {
        _user.Dispose();
        Directory.Delete(_tmp, recursive: true);
    }

    static string Rows()
    {
        var sql = new StringBuilder(
            "INSERT INTO caliber(id,cipname,standard,ciptype,ciporigin,G1,L3,L6,V,Pmax,c_Q,mode) VALUES" +
            "(1,'308 Win','SAAMI','2 Rifle','USA',7.82,51.18,71.12,3.6,4150,48.15,'');" +
            "INSERT INTO projectile(id,mname,pname,lotid,caliber,gdia,glen,gmass,g1bc,g7bc,gUBCS,mode) VALUES");
        for (int i = 0; i < 80; i++)
            sql.Append(i == 0 ? "" : ",").Append($"({i + 1},'Sierra','MatchKing {100 + i}','','.308',7.82,31.5,{100 + i},0.462,0.218,'MSB1','')");
        sql.Append(";INSERT INTO propellant(id,mname,pname,lotid,mode) VALUES(1,'Hodgdon','H4831','','');");
        return sql.ToString();
    }

    (DbWindow w, ListBox list, ScrollViewer scroll, Control maker) Open(ReloadingDb db)
    {
        var vm = DbPickerViewModel.Create(db, _user.Db, "projectile", new FakeDialogs(), () => UnitSet.Metric, standalone: true);
        while (vm.Rows.FirstOrDefault(r => r.IsMaker && !r.IsExpanded) is { } closed) vm.Toggle(closed);
        var w = new DbWindow { DataContext = vm, Width = 760, Height = 420 };
        w.Show();
        Dispatcher.UIThread.RunJobs();
        var list = w.FindControl<ListBox>("List")!;
        var scroll = Assert.IsType<ScrollViewer>(list.Scroll);
        var first = vm.Rows.First(r => r.IsMaker);
        list.ScrollIntoView(first);
        list.UpdateLayout();
        var maker = Assert.IsAssignableFrom<Control>(list.ContainerFromItem(first));
        return (w, list, scroll, maker);
    }

    [AvaloniaFact]
    public void ComingBackToTheWindow_KeepsTheScrollPosition()
    {
        using var db = ReloadingDb.Open(GrtTestDb.Create(_tmp, Rows()));
        var (w, _, scroll, maker) = Open(db);
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height * 3, $"extent {scroll.Extent.Height}, viewport {scroll.Viewport.Height}");
        maker.Focus(NavigationMethod.Directional);   // as opening a maker leaves it
        Dispatcher.UIThread.RunJobs();
        scroll.Offset = new Vector(0, scroll.Extent.Height - scroll.Viewport.Height);   // the wheel scrolls on
        Dispatcher.UIThread.RunJobs();
        var before = scroll.Offset.Y;
        Assert.True(before > scroll.Viewport.Height);

        // Away to another window and back: the window's last focused row gets the focus again
        var other = new Window { Content = new TextBox() };
        other.Show();
        ((TextBox)other.Content!).Focus();
        Dispatcher.UIThread.RunJobs();
        w.Activate();
        Dispatcher.UIThread.RunJobs();

        Assert.True(maker.IsFocused, "the row has the focus again");
        Assert.Equal(before, scroll.Offset.Y, 1);
        other.Close();
        w.Close();
    }

    [AvaloniaFact]
    public void TheArrowKeysAndClicks_StillScrollTheFocusedRowIntoView()
    {
        using var db = ReloadingDb.Open(GrtTestDb.Create(_tmp, Rows()));
        var (w, _, scroll, maker) = Open(db);
        maker.Focus(NavigationMethod.Directional);   // the list keeps a focused row, so it is still there below
        Dispatcher.UIThread.RunJobs();
        scroll.Offset = new Vector(0, scroll.Extent.Height - scroll.Viewport.Height);
        Dispatcher.UIThread.RunJobs();
        w.FindControl<TextBox>("SearchBox")!.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        maker.Focus(NavigationMethod.Directional);   // Shift+Tab or an arrow key back to the row
        Dispatcher.UIThread.RunJobs();
        Assert.True(scroll.Offset.Y < 1, $"offset {scroll.Offset.Y}");
        w.Close();
    }
}
