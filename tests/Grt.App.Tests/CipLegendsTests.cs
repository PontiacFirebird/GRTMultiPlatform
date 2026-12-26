// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Text.RegularExpressions;
using Grt.App.Reports;
using Grt.App.ViewModels;
using Grt.Core.Report;
using Xunit;

namespace Grt.App.Tests;

/// <summary>A tester's two CIP legends as built-in reports: the same rows as the symbol-reference pages (which stay as
/// they are), every section the same widths so the meaning column lines up, read-only but copyable.</summary>
public sealed class CipLegendsTests : IDisposable
{
    readonly string _folder = Path.Combine(Path.GetTempPath(), "gmp-legends-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    /// <summary>The page's groups and rows: <c>=====heading=====</c>, then <c>|  symbol  |  meaning  |</c>.</summary>
    static List<(string Heading, List<(string Symbol, string Meaning)> Rows)> Page(string file)
    {
        var groups = new List<(string, List<(string, string)>)>();
        foreach (var line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "doku", "en", "report", file)))
        {
            var h = Regex.Match(line, "^=====([^=].*[^=])=====$");   // not the ====== page title
            if (h.Success) { groups.Add((h.Groups[1].Value.Trim(), [])); continue; }
            var r = Regex.Match(line, @"^\|\s+(.+?)\s+\|\s+(.+?)\s+\|$");
            if (r.Success) groups[^1].Item2.Add((r.Groups[1].Value, r.Groups[2].Value));
        }
        return groups;
    }

    [Theory]
    [InlineData(CipLegends.CartridgeName, "cartridge_drawing.txt")]
    [InlineData(CipLegends.ChamberName, "chamber_drawing.txt")]
    public void Legend_HasThePagesRows_AtUniformWidths(string name, string file)
    {
        var design = new ReportDesigns(_folder).Load(name)!;
        var page = Page(file);
        Assert.Equal(page.Select(g => g.Heading), design.Sections.Select(s => s.Heading));
        for (int i = 0; i < page.Count; i++)
        {
            var items = design.Sections[i].Items;
            Assert.All(items, it => Assert.Equal(ReportItem.TextKey, it.Key));
            Assert.Equal(page[i].Rows, items.Select(it => (it.Label!, it.Text!)));
        }
        Assert.All(design.Sections, s =>
        {
            Assert.Equal(1, s.Columns);
            Assert.Equal(CipLegends.SymbolWidth, s.LabelWidth);
            Assert.Equal(CipLegends.MeaningWidth, s.ValueWidth);
        });
    }

    [Fact]
    public void Legend_PrintsAsAFixedWidthTable_WithBoldItalicReferences()
    {
        var text = ReportDesignMarkup.Build(CipLegends.Cartridge(), new ReportItemCatalog());
        Assert.Contains("| %%L1%%  | %%Position of diameter %%**//%%P2%%//**  |\n", text);
        Assert.Contains("~~~ 15 85", text);
        var blocks = DokuParser.Parse(text);
        var table = blocks.OfType<DokuTable>().First();
        Assert.Equal(2, table.Columns);
        var meaning = table.Cells.Single(c => c.Row == 0 && c.Column == 1).Inlines.OfType<DokuText>().ToList();
        Assert.Contains(meaning, t => t.Text == "P2" && t.Style == (InlineStyle.Bold | InlineStyle.Italic));
        Assert.Contains(meaning, t => t.Text.StartsWith("Position of diameter", StringComparison.Ordinal) && t.Style == InlineStyle.None);
    }

    [Fact]
    public void TextMarkup_KeepsEverythingElseAsWritten()
    {
        Assert.Equal("%%a | b ~%%%%~%%%% c%%", ReportDesignMarkup.TextMarkup("a | b ~~ c"));
        Assert.Equal(" ", ReportDesignMarkup.TextMarkup(""));
        Assert.Equal("**//%%x%%//**%% and %%**//%%y%%//**", ReportDesignMarkup.TextMarkup("**//x//** and **//y//**"));
    }

    [Fact]
    public void Legends_AreBuiltIn_ReadOnly_ButCopyable()
    {
        var s = new ReportDesigns(_folder);
        Assert.Equal([ReportDesigns.BuiltInName, CipLegends.CartridgeName, CipLegends.ChamberName], s.List());
        foreach (var name in new[] { CipLegends.CartridgeName, CipLegends.ChamberName })
        {
            Assert.True(ReportDesigns.IsBuiltInName(name.ToUpperInvariant()));
            Assert.Throws<InvalidOperationException>(() => s.Save(s.Load(name)!));
            Assert.Throws<InvalidOperationException>(() => s.Delete(name));
            var copy = s.Duplicate(name);
            Assert.Equal(name + " copy", copy);
            Assert.False(ReportDesigns.IsBuiltInName(copy));
            Assert.Equal(s.Load(name)!.Sections.Sum(x => x.Items.Count), s.Load(copy)!.Sections.Sum(x => x.Items.Count));
            Assert.Equal("Length of one full twist" == s.Load(copy)!.Sections[^1].Items[^1].Text, name == CipLegends.ChamberName);
        }
    }

    [Fact]
    public async Task Designer_OpensALegendReadOnly_AndACopyKeepsItsText()
    {
        var store = new ReportDesigns(_folder);
        var dialogs = new FakeDialogs();
        var vm = new ReportDesignerViewModel(store, dialogs, () => null, CipLegends.ChamberName);
        Assert.Equal(CipLegends.ChamberName, vm.Current);
        Assert.True(vm.IsReadOnly);
        await vm.DuplicateCommand.ExecuteAsync(null);
        Assert.False(vm.IsReadOnly);
        var item = vm.Sections[0].Items[0];
        Assert.True(item.IsText);
        item.Text = "Changed **//here//**";
        await vm.SaveCommand.ExecuteAsync(null);
        var saved = store.Load(vm.Current)!.Sections[0].Items[0];
        Assert.Equal(ReportItem.TextKey, saved.Key);
        Assert.Equal("Changed **//here//**", saved.Text);
        Assert.Equal(CipLegends.Chamber().Sections[0].Items[0].Label, saved.Label);
    }

    [Theory]
    [InlineData(ReportDesigns.BuiltInName, true)]
    [InlineData(CipLegends.CartridgeName, true)]
    [InlineData("My report", false)]
    [InlineData(null, false)]
    public void ListButton_IsBlueForBuiltIns_OrangeForYourOwn(string? name, bool builtIn) =>
        Assert.Equal(builtIn, Grt.App.Views.ReportDesignerWindow.IsBuiltIn.Convert(name, typeof(bool), null, System.Globalization.CultureInfo.InvariantCulture));
}
