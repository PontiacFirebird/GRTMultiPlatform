// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Grt.Core.Import;
using TestSupport;
using Xunit;
using static Grt.Core.Tests.Import.ImportXml;

namespace Grt.Core.Tests.Import;

public class CaldwellImportTests
{
    static IReadOnlyList<System.Xml.Linq.XElement> Read(string text) => CaldwellImport.Read(text, "caldwell.csv").Charges;

    [Fact]
    public void Fixture_TwoSeries_InMs()
    {
        var charges = Read(ImportFixtures.Caldwell);
        Assert.Equal(["Caldwell 1", "Caldwell 2"], charges.Select(c => Attr(c, "name")));
        Assert.All(charges, c =>
        {
            Assert.Equal("Caldwell \"caldwell.csv\"", Attr(c, "note"));
            Assert.Equal("Caldwell", Attr(c, "source"));
            Assert.Equal("true", Attr(c, "expanded"));   // Imports show shots and summary
            Assert.Equal("0", Attr(c, "value"));
        });
        Near([838.29144, 841.5528], Velocities(charges[0]));   // 95 ft/s and the row after AVG skipped
        Near([840.2], Velocities(charges[1]));
        Assert.All(Shots(charges[0]), s => Assert.Equal(("", "0"), (Attr(s, "name"), Attr(s, "pressure"))));
    }

    [Theory]
    [InlineData("FPS", 838.29144)]
    [InlineData("ft/s", 838.29144)]
    [InlineData("mps", 2750.3)]
    [InlineData("M/S", 2750.3)]
    public void Units(string unit, double ms)
    {
        var charges = Read($"\"#\",\"{unit}\",\"Time\"\n\"1\",\"2750.3\",\"\"");
        Near([ms], Velocities(Assert.Single(charges)));
    }

    [Fact]
    public void UnknownUnit_NoSeries()
    {
        Assert.Empty(Read("\"#\",\"km/h\",\"Time\"\n\"1\",\"2750.3\",\"\""));
    }

    [Fact]
    public void BadRowsAndShortRows_Skipped()
    {
        var charges = Read("\"#\",\"FPS\",\"Time\"\n\"x\",\"2750.3\",\"\"\n\"2\",\"abc\",\"\"\n\"3\",\"2700\"\n\"4\",\"2700\",\"\"");
        Near([822.96], Velocities(Assert.Single(charges)));
    }

    [Fact]
    public void Bom_BeforeTheFirstHeader_StillImports()
    {
        var charges = Read("﻿\"#\",\"FPS\",\"Time\"\n\"1\",\"2750.3\",\"\"");
        Near([838.29144], Velocities(Assert.Single(charges)));
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void AnyLineEnd(string end)
    {
        var charges = Read(ImportFixtures.Caldwell.ReplaceLineEndings(end));
        Assert.Equal([2, 1], charges.Select(c => Shots(c).Count));
    }

    [Fact]
    public void NothingImportable_Empty()
    {
        Assert.Empty(Read("a,b,c\n1,2,3\n"));
    }

    // The Caldwell app's newer export: a header naming its columns, no "#" rows. Made-up values.
    const string AppHeader = "\"String Name\",\"Shot ID\",\"Shot Timestamp\",\"Device Type\",\"Shot Number\",\"Time\",\"Velocity (FPS)\",\"Velocity (MPS)\",\"Exclude Shot\",\"G1 BC\",\"Shot Notes\",\"Firearm Name\"";
    static string AppRow(string str, int n, string fps, string mps, bool excluded = false, string notes = "") =>
        $"\"{str}\",\"id{n}\",\"1.7E9\",\"Velociradar\",\"{n}\",\"01/02/2027 10:0{n} AM\",\"{fps}\",\"{mps}\",\"{(excluded ? "true" : "false")}\",\"0.3\",\"{notes}\",\"Test Rifle \"";

    [Fact]
    public void AppExport_OneSeriesPerString_InShotOrder_Ms()
    {
        var text = string.Join("\n", AppHeader,
            AppRow("STRING - A | 10:00 AM", 3, "2800", "853.4"),
            AppRow("STRING - A | 10:00 AM", 2, "2790", "850.4", excluded: true),
            AppRow("STRING - A | 10:00 AM", 1, "2810", "856.5", notes: "cold bore, first"),
            AppRow("Load B", 1, "2700", ""));
        var charges = CaldwellImport.Read(text, "app.csv").Charges;
        Assert.Equal(["STRING - A | 10:00 AM", "Load B"], charges.Select(c => Attr(c, "name")));
        Assert.All(charges, c => Assert.Equal("Caldwell", Attr(c, "source")));
        Assert.Equal("Caldwell \"app.csv\" – Test Rifle – Velociradar", Attr(charges[0], "note"));
        Near([856.5, 850.4, 853.4], Velocities(charges[0]));     // shot 1, 2, 3; the MPS column
        Near([2700 * 0.3048], Velocities(charges[1]));           // no MPS: FPS converted
        var shots = Shots(charges[0]);
        Assert.Equal([null, "true", null], shots.Select(s => s.Attribute("excludefromsummary")?.Value));
        Assert.Equal("01/02/2027 10:01 AM, cold bore, first", Attr(shots[0], "note"));
        Assert.Equal("01/02/2027 10:02 AM, excluded", Attr(shots[1], "note"));
    }

    [Fact]
    public void AppExport_BomAndCrLf_RowsWithoutVelocitySkipped()
    {
        var text = "\uFEFF" + string.Join("\r\n", AppHeader, AppRow("S", 1, "", ""), AppRow("S", 2, "2750", "838.2"));
        var charge = Assert.Single(CaldwellImport.Read(text, "app.csv").Charges);
        Near([838.2], Velocities(charge));
    }
}
