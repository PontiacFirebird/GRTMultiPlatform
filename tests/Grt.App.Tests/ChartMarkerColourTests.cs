// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.ComponentModel;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Grt.App.ViewModels;
using Grt.App.Views;
using Grt.Core;
using Grt.Engine;
using Xunit;
using ChartMarker = Grt.App.ViewModels.ChartMarker;

namespace Grt.App.Tests;

/// <summary>The readout's v, p and e in their curve's colour (t and x plain), and the z1, z2 and 95 %
/// marker lines in their own colours, as they often sit close to Pmax's gray line.</summary>
public class ChartMarkerColourTests
{
    static readonly ChartCurve Full = new ChartCurve("Load", true, [0, 10, 20], [0, 100, 50], [0, 200, 400])
        { Energy = [0, 1000, 3000], Time = [0, 0.5, 1.5], Travel = [0, 10, 20] };

    [Fact]
    public void Readout_PartsInOrder_TextIsThemJoined()
    {
        var r = ChartSeries.ReadoutAt(Full, 15, UnitSet.Metric, ChartAxis.Travel)!;
        Assert.Equal(["v", "p", "e", "t", "x"], r.Parts.Select(p => p.Quantity));
        Assert.Equal(["v = 300.0 m/s", "p = 75 bar", "e = 2000 J", "t = 1 ms", "x = 15 mm"], r.Parts.Select(p => p.Text));
        Assert.Equal(string.Join(ChartSeries.ReadoutGap, r.Parts.Select(p => p.Text)), r.Text);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadoutRuns_VPE_InTheCurveColours_TAndX_Plain(bool light)
    {
        var c = light ? ChartPainter.Light : ChartPainter.Dark;
        var r = ChartSeries.ReadoutAt(Full, 15, UnitSet.Metric, ChartAxis.Travel)!;
        var runs = ChartView.ReadoutRuns(r, c);
        Assert.Equal(r.Text, string.Concat(runs.Select(x => x.Text)));
        Color? Ink(string start) => runs.Single(x => x.Text!.StartsWith(start)) is var run
            && run.IsSet(Avalonia.Controls.Documents.TextElement.ForegroundProperty) ? (run.Foreground as ISolidColorBrush)?.Color : null;
        static Color Of(ScottPlot.Color k) => Color.FromArgb(k.A, k.R, k.G, k.B);
        Assert.Equal(Of(c.VelocityColor), Ink("v ="));
        Assert.Equal(Of(c.PressureColor), Ink("p ="));
        Assert.Equal(Of(c.EnergyColor), Ink("e ="));
        Assert.Null(Ink("t ="));
        Assert.Null(Ink("x ="));
    }

    [SampleFact]
    public void Markers_Z1Z2And95_HaveTheirKinds_TheRestPlain()
    {
        var o = LadderDriver.Compute(System.Xml.Linq.XDocument.Load(Samples.First), new Settings());
        var marks = ChartSeries.Markers(o.Main, UnitSet.Metric, ChartAxis.Travel);
        ChartMarkerKind KindOf(string key) => marks.Single(m => m.Label == Strings.Get(key)).Kind;
        Assert.Equal(ChartMarkerKind.Z1, KindOf("Chart_MarkZ1"));
        Assert.Equal(ChartMarkerKind.Z2, KindOf("Chart_MarkZ2"));
        Assert.Equal(ChartMarkerKind.Burned95, KindOf("Chart_Mark95"));
        Assert.Equal(ChartMarkerKind.Plain, KindOf("Chart_MarkPmax"));
        Assert.Equal(3, marks.Count(m => m.Kind != ChartMarkerKind.Plain));
    }

    public static TheoryData<string> Presets() => new(PresetColours.ShippedNames);

    /// <summary>In every shipped theme the three colours differ from each other, from the gray, from the curves and
    /// from the chart's background.</summary>
    [Theory]
    [MemberData(nameof(Presets))]
    public void MarkerColours_StandApart_InEveryTheme(string name)
    {
        var c = ChartPainter.PaletteFor(PresetColours.Of(Grt.PluginHost.ColorPresets.Default().All.First(p => p.Name == name)));
        ScottPlot.Color[] own = [c.Z1Color, c.Z2Color, c.Mark95Color];
        Assert.Equal(3, own.Distinct().Count());
        Assert.All(own, k =>
        {
            Assert.Equal(255, k.A);
            Assert.DoesNotContain(k, new[] { c.Derived, c.PressureColor, c.VelocityColor, c.EnergyColor, c.DataBg, c.Fg });
        });
        Assert.Equal(c.Derived, c.MarkerColor(ChartMarkerKind.Plain));
        Assert.Equal(c.Z1Color, c.MarkerColor(ChartMarkerKind.Z1));
        Assert.Equal(c.Z2Color, c.MarkerColor(ChartMarkerKind.Z2));
        Assert.Equal(c.Mark95Color, c.MarkerColor(ChartMarkerKind.Burned95));
    }

    sealed class Source : IChartSource
    {
#pragma warning disable CS0067
        public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore CS0067
        public IReadOnlyList<ChartCurve> Curves { get; init; } = [];
        public IReadOnlyList<ChartMarker> Markers { get; init; } = [];
        public IReadOnlyList<ChartBand> Bands => [];
        public ChartAxis Axis { get; set; }
        public string XLabel => "x";
        public string PressureLabel => "p";
        public string VelocityLabel => "v";
        public string EnergyLabel => "e";
        public UnitSet Units => UnitSet.Metric;
        public void NextLadderRow() { }
    }

    [AvaloniaFact]
    public void Chart_DrawsZ1Z2And95_InTheirColours_PmaxGray()
    {
        var source = new Source
        {
            Curves = [new ChartCurve("Load", true, [0, 1, 2], [100, 3000, 1500], [10, 500, 800])],
            Markers =
            [
                new ChartMarker("Pmax", 1), new ChartMarker("z1", 1.1, Kind: ChartMarkerKind.Z1),
                new ChartMarker("z2", 1.4, Kind: ChartMarkerKind.Z2), new ChartMarker("95%", 1.7, Kind: ChartMarkerKind.Burned95),
            ],
        };
        var plot = new ScottPlot.Plot();
        var painter = new ChartPainter(plot) { Colors = ChartPainter.Dark };
        painter.Draw(source, 800, 400);
        var lines = plot.GetPlottables().OfType<ScottPlot.Plottables.VerticalLine>().ToDictionary(l => l.Text);
        var c = ChartPainter.Dark;
        Assert.Equal(c.Derived, lines["Pmax"].LineColor);
        Assert.Equal(c.Fg, lines["Pmax"].LabelFontColor);
        Assert.Equal((c.Z1Color, c.Z1Color), (lines["z1"].LineColor, lines["z1"].LabelFontColor));
        Assert.Equal((c.Z2Color, c.Z2Color), (lines["z2"].LineColor, lines["z2"].LabelFontColor));
        Assert.Equal((c.Mark95Color, c.Mark95Color), (lines["95%"].LineColor, lines["95%"].LabelFontColor));
    }
}
