// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Globalization;
using Grt.App.Fields;
using Grt.App.ViewModels;
using Grt.Core;
using Grt.Core.Report;
using Xunit;
using static Grt.Core.UnitCatalog;

namespace Grt.App.Tests;

/// <summary>Qex in J/g, pc/pcd in g/cm³ and gr/in³, Aeff in cm². Display only: the load file keeps
/// Gordon's Reloading Tool's units (Qex kJ/kg, pc/pcd kg/m³, Aeff mm²), and a value typed in a new unit stores the
/// number typing it in the file's unit stores.</summary>
public class DisplayUnitChoicesTests
{
    static FieldDef Def(string section, string name) =>
        FieldCatalog.Groups.SelectMany(g => g.Fields).Single(f => f.Section == section && f.Name == name);

    static FieldViewModel Field(LoadDocument doc, string section, string name, UnitDef shown) =>
        new(doc, Def(section, name), () => UnitSet.Metric.With(name, shown));

    static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("propellant", "Qex", "J/g", "3900", 3900, "kJ/kg")]
    [InlineData("propellant", "Qex", "J/g", "3925.5", 3925.5, "kJ/kg")]
    [InlineData("propellant", "pc", "g/cm3", "1.6", 1600, "kg/m3")]
    [InlineData("propellant", "pc", "g/cm3", "1.005", 1005, "kg/m3")]
    [InlineData("propellant", "pcd", "g/cm3", "0.9543", 954.3, "kg/m3")]
    [InlineData("caliber", "Aeff", "cm2", "0.40123", 40.123, "mm2")]
    [InlineData("caliber", "Aeff", "cm2", "0.3", 30, "mm2")]
    public void Typed_InANewUnit_StoresTheFileUnitsNumber(string section, string name, string unit, string typed, double stored, string fileUnit)
    {
        var doc = LoadDocument.CreateNew();
        var vm = Field(doc, section, name, Find(unit)!);
        vm.Text = typed;
        Assert.False(vm.IsInvalid, vm.Problem);
        Assert.Equal(stored, doc.GetNumber(section, name));     // exact: the same number as typing it in the file unit
        Assert.Equal(fileUnit, doc.UnitOf(section, name));       // never the new unit

        var direct = LoadDocument.CreateNew();                   // typed in the file's own unit
        Field(direct, section, name, Find(fileUnit)!).Text = stored.ToString("R", CultureInfo.InvariantCulture);
        Assert.Equal(direct.GetNumber(section, name), doc.GetNumber(section, name));
        Assert.Equal(typed, vm.Text);                            // shown back as typed
    }

    /// <summary>gr/in³ is no power of ten from kg/m³: the stored number is the exact conversion, and shows back as typed.</summary>
    [Theory]
    [InlineData("pc", "404.625")]
    [InlineData("pcd", "241.3")]
    public void Typed_InGrainPerCubicInch_StoresKilogramPerCubicMetre(string name, string typed)
    {
        var doc = LoadDocument.CreateNew();
        var vm = Field(doc, "propellant", name, GrainPerCubicInch);
        vm.Text = typed;
        Assert.False(vm.IsInvalid, vm.Problem);
        Assert.Equal(Num(typed) * (0.06479891e-3 / (0.0254 * 0.0254 * 0.0254)), doc.GetNumber("propellant", name), 1e-9);
        Assert.Equal("kg/m3", doc.UnitOf("propellant", name));
        Assert.Equal(typed, vm.Text);
    }

    /// <summary>Stored → shown in every unit → typed back (as shown) → stored: the file number is unchanged, as
    /// re-typing the shown text never writes (round-trip for all new units).</summary>
    [Theory]
    [InlineData("propellant", "Qex", 3925.0194591699865, "kJ/kg")]
    [InlineData("propellant", "pc", 1612.3456, "kg/m3")]
    [InlineData("propellant", "pcd", 954.3, "kg/m3")]
    [InlineData("caliber", "Aeff", 40.1234, "mm2")]
    public void RoundTrip_StoredShownTyped_KeepsTheFileNumber(string section, string name, double stored, string fileUnit)
    {
        foreach (var unit in For(Find(fileUnit)!.Quantity))
        {
            var doc = LoadDocument.CreateNew();
            doc.SetNumber(section, name, stored, fileUnit);
            var vm = Field(doc, section, name, unit);
            Assert.Equal(FileUnits.Pretty(unit.Symbol), vm.UnitLabel);
            var shown = vm.Text;
            Assert.Equal(Convert(stored, Find(fileUnit)!, unit), Num(shown), Math.Pow(10, -CaliberRowViewModel.Decimals(unit)) / 2 + 1e-12);
            vm.Text = shown;
            Assert.Equal(stored, doc.GetNumber(section, name));
            Assert.Equal(fileUnit, doc.UnitOf(section, name));
        }
    }

    /// <summary>A value typed in the file unit, switched to each new unit and typed there as shown, stores the same number.</summary>
    [Theory]
    [InlineData("propellant", "pc", "1600", new[] { "g/cm3", "gr/in3", "lb/ft3" })]
    [InlineData("caliber", "Aeff", "40.123", new[] { "cm2", "in2" })]
    [InlineData("propellant", "Qex", "3900", new[] { "J/g" })]
    public void SwitchingUnits_NeverChangesTheStoredValue(string section, string name, string typed, string[] units)
    {
        var doc = LoadDocument.CreateNew();
        var set = UnitSet.Metric;
        var vm = new FieldViewModel(doc, Def(section, name), () => set);
        vm.Text = typed;
        var stored = doc.Get(section, name);
        foreach (var u in units)
        {
            set = set.With(name, Find(u)!);
            vm.Refresh(keepRefused: true);
            vm.Text = vm.Text;
            Assert.Equal(stored, doc.Get(section, name));
        }
    }

    [Fact]
    public void AeffAssistant_InSquareCentimetres_StoresMillimetresExactly()
    {
        var doc = LoadDocument.CreateNew();
        var aeff = Field(doc, "caliber", "Aeff", SquareCentimetre);
        aeff.SetShown(0.40123);
        Assert.Equal(40.123, doc.GetNumber("caliber", "Aeff"));
        Assert.Equal("mm2", doc.UnitOf("caliber", "Aeff"));
        Assert.Equal("0.40123", aeff.Text);
    }

    /// <summary>Labels as shown: superscripts, and GRT's file spellings still pass through.</summary>
    [Theory]
    [InlineData("cm2", "cm²")]
    [InlineData("g/cm3", "g/cm³")]
    [InlineData("gr/in3", "gr/in³")]
    [InlineData("kJ/kg", "kJ/kg")]
    [InlineData("J/g", "J/g")]
    [InlineData("mm2", "mm²")]
    [InlineData("kg/m3", "kg/m³")]
    public void Pretty_ShowsSuperscripts(string symbol, string shown) => Assert.Equal(shown, FileUnits.Pretty(symbol));

    /// <summary>Qex now has a unit, with the ruler: kJ/kg (the default, as Gordon's) ↔ J/g.</summary>
    [Fact]
    public void Qex_HasTheRuler_AndDefaultsToKilojoulePerKilogram()
    {
        Assert.Equal(Quantity.SpecificEnergy, Def("propellant", "Qex").Quantity);
        foreach (var u in new[] { UnitSet.Metric, UnitSet.Imperial, UnitSet.Default })
            Assert.Same(KilojoulePerKilogram, new FieldViewModel(LoadDocument.CreateNew(), Def("propellant", "Qex"), () => u).DisplayUnit);
        Assert.Same(JoulePerGram, UnitSet.Metric.Cycle("Qex", Quantity.SpecificEnergy)["Qex", Quantity.SpecificEnergy]);
    }

    [Fact]
    public void ReportMasks_ForTheNewUnits()
    {
        Assert.Equal("-#.000", ReportMask.For(GramPerCubicCentimetre));
        Assert.Equal("-#.00", ReportMask.For(GrainPerCubicInch));
        Assert.Equal("-#.0000", ReportMask.For(SquareCentimetre));
        Assert.Equal("-#", ReportMask.For(JoulePerGram));
    }
}
