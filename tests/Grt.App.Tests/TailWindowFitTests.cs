// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Grt.App.ViewModels;
using Grt.App.Views;
using Grt.App.Services;
using Grt.Core;
using Grt.Engine;
using Xunit;

namespace Grt.App.Tests;

/// <summary>The tail assistant's four cards (Flatbase, Hollowbase, Hollowbase semi-spherical, Boattail) all show at
/// every View ▸ Text and Toolbar size. The window's width followed the text size, but the cards stayed 195 px, so
/// below 100 % the last card was cut off.</summary>
[Collection("IconSet")]   // ViewLook.Current is app-wide
public sealed class TailWindowFitTests : IDisposable
{
    public void Dispose() => ViewLook.Current.Sizes = ViewSizes.Standard;

    [SampleAvaloniaTheory]
    [InlineData(0.8)]
    [InlineData(0.9)]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void EveryCardFitsInTheWindow(double size)
    {
        ViewLook.Current.Sizes = new ViewSizes(size, 1, size);
        var dir = Directory.CreateTempSubdirectory("grttail-").FullName;
        using var ws = new Workspace(new Settings(), TimeSpan.FromMilliseconds(20));
        using var db = ReloadingDb.Open(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "no-such-grt.db"));
        using var vm = new MainWindowViewModel(ws, db, TestUserDb.Unused(), new FakeDialogs(), a => Dispatcher.UIThread.Post(a));
        var main = new MainWindow(vm, host: null);
        main.Show();
        try
        {
            var path = System.IO.Path.Combine(dir, "x.grtload");
            File.Copy(Samples.Load(Samples.Ladder), path);
            ws.Open(path);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while ((vm.Selected?.Summary.Count ?? 0) == 0 && DateTime.UtcNow < deadline) Dispatcher.UIThread.RunJobs();
            FieldViewModel F(string n) => vm.Selected!.Groups.SelectMany(g => g.Fields).Single(f => f.Def.Section == "projectile" && f.Def.Name == n);
            var w = new TailWindow { DataContext = new TailViewModel(F("gTailType"), F("gtailh"), F("gTailDiaA"), F("gTailDiaB")) };
            w.Show();
            Dispatcher.UIThread.RunJobs();
            w.UpdateLayout();
            var cards = w.GetVisualDescendants().OfType<ListBoxItem>().ToList();
            Assert.Equal(4, cards.Count);
            foreach (var card in cards)
            {
                var right = card.TranslatePoint(new Point(card.Bounds.Width, card.Bounds.Height), w)!.Value;
                Assert.True(right.X <= w.ClientSize.Width + 0.5 && right.Y <= w.ClientSize.Height + 0.5,
                    $"text size {size:P0}: card {cards.IndexOf(card) + 1} ends at {right}, window {w.ClientSize}");
            }
            w.Close();
        }
        finally { main.Close(); Directory.Delete(dir, true); }
    }
}
