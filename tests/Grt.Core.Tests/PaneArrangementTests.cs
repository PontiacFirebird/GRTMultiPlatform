// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Text.Json;
using Xunit;

namespace Grt.Core.Tests;

public sealed class PaneArrangementTests
{
    [Theory]
    [InlineData("C|AD|PF|R", PaneArrangement.Drawing, PaneArrangement.Caliber, PaneArrangement.Side.Left, "C|D|A|PF|R")]
    [InlineData("C|D|A|PF|R", PaneArrangement.Projectile, PaneArrangement.Caliber, PaneArrangement.Side.Below, "C|D|AP|F|R")]
    [InlineData("C|D|AP|F|R", PaneArrangement.Propellant, PaneArrangement.Projectile, PaneArrangement.Side.Below, "C|D|APF|R")]
    [InlineData("C|AD|PF|R", PaneArrangement.Results, PaneArrangement.Caliber, PaneArrangement.Side.Above, "C|RAD|PF")]
    [InlineData("C|AD|PF|R", PaneArrangement.Compact, PaneArrangement.Results, PaneArrangement.Side.Right, "AD|PF|R|C")]
    public void Move_RepositionsExactlyOnePanel(string before, char panel, char target, PaneArrangement.Side side, string expected)
    {
        var after = PaneArrangement.Move(before, panel, target, side);
        Assert.Equal(expected, after);
        Assert.True(PaneArrangement.IsValid(after));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C|AD|PF|RR")]
    [InlineData("C||AD|PF|R")]
    [InlineData("C|AD|PF|X")]
    public void InvalidArrangement_IsRejectedWithoutLosingSizes(string? value)
    {
        var saved = PaneSplits.Default with { Left = 35, Arrangement = value };
        Assert.False(PaneArrangement.IsValid(value));
        Assert.Equal(saved with { Arrangement = null }, PaneSplits.Checked(saved));
    }

    [Fact]
    public void SessionRoundTrip_PreservesArrangementAndOlderSessionsDefaultToNull()
    {
        var saved = PaneSplits.Default with { Arrangement = "D|APF|CR" };
        var json = JsonSerializer.Serialize(saved);
        Assert.Equal(saved, PaneSplits.Checked(JsonSerializer.Deserialize<PaneSplits>(json)));
        var old = JsonSerializer.Serialize(PaneSplits.Default).Replace(",\"Arrangement\":null", "");
        Assert.Null(JsonSerializer.Deserialize<PaneSplits>(old)!.Arrangement);
    }

    [Fact]
    public void SessionJson_RestoresCustomColumnAndRowWeights()
    {
        var splits = PaneSplits.Default with
        {
            Arrangement = "D|APF|C|R",
            PanelWidths = new Dictionary<string, double> { ["D"] = 25.5, ["A"] = 31 },
            PanelHeights = new Dictionary<string, double> { ["A"] = 0.75, ["P"] = 1.25 },
        };
        var json = JsonSerializer.Serialize(LastOpen.None with { ExpertSplits = splits });
        var restored = PaneSplits.Checked(JsonSerializer.Deserialize<LastOpen>(json)!.ExpertSplits);
        Assert.Equal(splits.Arrangement, restored.Arrangement);
        Assert.Equal(25.5, restored.PanelWidths!["D"]);
        Assert.Equal(31, restored.PanelWidths["A"]);
        Assert.Equal(0.75, restored.PanelHeights!["A"]);
        Assert.Equal(1.25, restored.PanelHeights["P"]);
    }

    [Fact]
    public void Move_RejectsInvalidInputsAndIgnoresSelfDrops()
    {
        var arrangement = PaneArrangement.Default(PaneSplits.ResultsRight);
        Assert.Equal(arrangement, PaneArrangement.Move(arrangement, 'A', 'A', PaneArrangement.Side.Left));
        Assert.Throws<ArgumentException>(() => PaneArrangement.Move("invalid", 'A', 'D', PaneArrangement.Side.Left));
        Assert.Throws<ArgumentOutOfRangeException>(() => PaneArrangement.Move(arrangement, 'X', 'D', PaneArrangement.Side.Left));
        Assert.Throws<ArgumentOutOfRangeException>(() => PaneArrangement.Move(arrangement, 'A', 'D', (PaneArrangement.Side)99));
    }

    [Theory]
    [InlineData(PaneSplits.ResultsLeft, "R|C|AD|PF")]
    [InlineData(PaneSplits.ResultsMiddle, "C|AD|R|PF")]
    [InlineData(PaneSplits.ResultsRight, "C|AD|PF|R")]
    public void Default_RespectsExistingResultsPosition(int at, string expected) =>
        Assert.Equal(expected, PaneArrangement.Default(at));

    [Theory]
    [InlineData("C|D|APF|R")]
    [InlineData("D|C|APF|R")]
    public void RequestedLayouts_CanRetainHiddenPanels(string arrangement)
    {
        Assert.True(PaneArrangement.IsValid(arrangement));
        Assert.Equal(arrangement, PaneSplits.Checked(PaneSplits.Default with { Arrangement = arrangement }).Arrangement);
    }

    [Theory]
    [InlineData(PaneSplits.ResultsLeft, "R|C|AD|PF")]
    [InlineData(PaneSplits.ResultsMiddle, "C|AD|R|PF")]
    [InlineData(PaneSplits.ResultsRight, "C|AD|PF|R")]
    public void PlaceResults_ExtractsResultsWithoutMovingOtherPanels(int at, string expected) =>
        Assert.Equal(expected, PaneArrangement.PlaceResults("C|ARD|PF", at));

    [Fact]
    public void BadCustomWeights_AreDiscardedWithoutLosingGoodOnes()
    {
        var saved = PaneSplits.Default with
        {
            Arrangement = "D|APF|C|R",
            PanelWidths = new Dictionary<string, double> { ["A"] = 23, ["R"] = -1, ["bad"] = 42, ["C"] = double.NaN },
        };
        var checkedSizes = PaneSplits.Checked(saved);
        Assert.Equal("D|APF|C|R", checkedSizes.Arrangement);
        Assert.Equal(23, Assert.Single(checkedSizes.PanelWidths!).Value);
    }
}
