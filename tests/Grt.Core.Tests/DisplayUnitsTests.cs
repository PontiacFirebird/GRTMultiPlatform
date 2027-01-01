// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Xunit;
using static Grt.Core.UnitCatalog;

namespace Grt.Core.Tests;

public class DisplayUnitsTests
{
    static void Near(double want, double got) =>
        Assert.True(Math.Abs(want - got) <= 1e-9 * Math.Abs(want), $"want {want:R}, got {got:R}");

    [Fact]
    public void Grain_MatchesGrtStoredProjectileMass()
    {
        // validation load 000: ProjectileName says 168.00 grain, mp is stored as 10.886216879958685 g
        Near(10.886216879958685, Gram.FromBase(Grain.ToBase(168)));
    }

    [Fact]
    public void Psi_MatchesGrtStoredPressures()
    {
        // GRT stores bar; these loads were entered as whole psi
        Near(63817, Psi.FromBase(Bar.ToBase(4400.027261780926)));
        Near(3626, Psi.FromBase(Bar.ToBase(250.00389945026618)));
    }

    [Fact]
    public void OtherFactors()
    {
        Near(25.4, Millimetre.FromBase(Inch.ToBase(1)));
        Near(3000 * 0.3048, MetrePerSecond.FromBase(FootPerSecond.ToBase(3000)));
        Near(1.3558179483314004, Joule.FromBase(FootPound.ToBase(1)));
    }

    [Fact]
    public void ImpulseAndForce_Factors()   // 1 lbf = 0.45359237 kg × 9.80665 m/s²; GRT's converter: N → lbf ×0.22480894387096
    {
        Near(4.4482216152605, NewtonSecond.FromBase(PoundForceSecond.ToBase(1)));
        Near(1 / 4.4482216152605, PoundForceSecond.FromBase(NewtonSecond.ToBase(1)));
        Near(1000, Newton.FromBase(Kilonewton.ToBase(1)));
        Near(4.4482216152605, Newton.FromBase(PoundForce.ToBase(1)));
        Assert.InRange(PoundForce.FromBase(Newton.ToBase(1)), 0.22480894387096 * (1 - 1e-8), 0.22480894387096 * (1 + 1e-8));   // GRT's literal is off in the 10th digit
        Near(0.0044482216152605, Kilonewton.FromBase(PoundForce.ToBase(1)));
    }

    /// <summary>The Max. allowed pressure field and the results' pressure follow each other's ruler; other pressure
    /// fields keep their own unit.</summary>
    [Fact]
    public void MaxAllowedPressure_AndResultPressure_ShareTheirUnit()
    {
        var u = UnitSet.Metric;
        Assert.Same(Bar, u.Result(Quantity.Pressure));
        u = u.Cycle("pMaxZul", Quantity.Pressure);
        Assert.Same(Psi, u["pMaxZul", Quantity.Pressure]);
        Assert.Same(Psi, u.Result(Quantity.Pressure));
        Assert.Same(Bar, u["gpressure", Quantity.Pressure]);
        u = u.CycleResult(Quantity.Pressure);
        Assert.Same(Bar, u.Result(Quantity.Pressure));
        Assert.Same(Bar, u["pMaxZul", Quantity.Pressure]);
        var v = UnitSet.Metric.Cycle("velocity", Quantity.Velocity);   // unlinked keys change alone
        Assert.Same(Bar, v["pMaxZul", Quantity.Pressure]);
    }

    [Fact]
    public void ImpulseAndForce_GrtsSymbolsMasksAndCycle()   // Ns↔lbsec, N→kN→lbf→N; masks
    {
        Assert.Equal(("Ns", 2), (NewtonSecond.Symbol, NewtonSecond.Decimals));
        Assert.Equal(("lbsec", 2), (PoundForceSecond.Symbol, PoundForceSecond.Decimals));
        Assert.Equal(("N", 0), (Newton.Symbol, Newton.Decimals));
        Assert.Equal(("kN", 2), (Kilonewton.Symbol, Kilonewton.Decimals));
        Assert.Equal(("lbf", 0), (PoundForce.Symbol, PoundForce.Decimals));
        Assert.Equal("lbf·s", PoundForceSecond.Label);
        Assert.Equal([NewtonSecond, PoundForceSecond], For(Quantity.Impulse));
        Assert.Equal([Newton, Kilonewton, PoundForce], For(Quantity.Force));

        var u = UnitSet.Metric;
        Assert.Same(NewtonSecond, u["impulse", Quantity.Impulse]);
        u = u.Cycle("impulse", Quantity.Impulse);
        Assert.Same(PoundForceSecond, u["impulse", Quantity.Impulse]);
        Assert.Same(NewtonSecond, u.Cycle("impulse", Quantity.Impulse)["impulse", Quantity.Impulse]);
        Assert.Same(Newton, u["force", Quantity.Force]);
        u = u.Cycle("force", Quantity.Force);
        Assert.Same(Kilonewton, u["force", Quantity.Force]);
        u = u.Cycle("force", Quantity.Force);
        Assert.Same(PoundForce, u["force", Quantity.Force]);
        Assert.Same(Newton, u.Cycle("force", Quantity.Force)["force", Quantity.Force]);

        var back = UnitSet.Parse(u.ToCfg());
        Assert.Same(PoundForceSecond, back["impulse", Quantity.Impulse]);
        Assert.Same(PoundForce, back["force", Quantity.Force]);
    }

    [Theory]
    [InlineData("Ns", "Ns")]
    [InlineData("N·s", "Ns")]
    [InlineData("lbsec", "lbsec")]
    [InlineData("lbf·s", "lbsec")]
    [InlineData("lbf-s", "lbsec")]
    [InlineData("KN", "kN")]
    [InlineData("lbf", "lbf")]
    public void ImpulseAndForce_Find(string written, string symbol) => Assert.Equal(symbol, Find(written)!.Symbol);

    [Fact]
    public void ImpulseAndForce_SystemUnits()
    {
        Assert.Same(NewtonSecond, UnitSet.Metric[Quantity.Impulse]);
        Assert.Same(Newton, UnitSet.Metric[Quantity.Force]);
        Assert.Same(PoundForceSecond, UnitSet.Imperial[Quantity.Impulse]);
        Assert.Same(PoundForce, UnitSet.Imperial[Quantity.Force]);
    }

    [Fact]
    public void GrainH2O_MatchesWhatGrtSaves()
    {
        // GRT saved casevol 3.408791037300658 cm3 for a case entered as 52.5 grain H2O (the Windows PC's loads).
        Near(3.408791037300658, CubicCentimetre.FromBase(GrainH2O.ToBase(52.5)));
        Near(34.9, GrainH2O.FromBase(CubicCentimetre.ToBase(2.266034422891294)));
    }

    [Fact]
    public void Presets_CoverEveryQuantity_AndWithReplacesOne()
    {
        foreach (var q in Enum.GetValues<Quantity>())
        {
            Assert.Equal(q, UnitSet.Metric[q].Quantity);
            Assert.Equal(q, UnitSet.Imperial[q].Quantity);
            Assert.True(For(q).Count() >= 2, $"{q} needs a metric and an imperial unit");
        }
        Assert.Equal("grain", UnitSet.Imperial[Quantity.Mass].Symbol);
        Assert.Same(Gram, UnitSet.Metric[Quantity.Mass]);   // presets are not mutated
    }

    [Fact]
    public void Key_FallsBackToTheSystemDefault()
    {
        Assert.Same(Millimetre, UnitSet.Metric["oal", Quantity.Length]);
        Assert.Same(Inch, UnitSet.Imperial["oal", Quantity.Length]);
    }

    [Fact]
    public void With_SetsOneKey_AndLeavesOthersOnTheSystem()
    {
        var u = UnitSet.Metric.With("mc", Grain);
        Assert.Same(Grain, u["mc", Quantity.Mass]);
        Assert.Same(Gram, u["mp", Quantity.Mass]);
        Assert.Same(Gram, u[Quantity.Mass]);   // results: the system default
        Assert.Same(Gram, UnitSet.Metric["mc", Quantity.Mass]);   // immutable
    }

    [Fact]
    public void Keys_AreCaseInsensitive_AsGrtFieldNames() =>
        Assert.Same(Inch, UnitSet.Metric.With("Dbul", Inch)["dbul", Quantity.Length]);

    [Fact]
    public void WrongQuantity_IsIgnored() =>
        Assert.Same(Gram, UnitSet.Parse("system=metric;mc=mm")["mc", Quantity.Mass]);

    [Fact]
    public void Cycle_GoesThroughTheCatalogOrder_AndWraps()
    {
        var u = UnitSet.Metric.Cycle("oal", Quantity.Length);
        Assert.Same(Inch, u["oal", Quantity.Length]);
        Assert.Same(Millimetre, u.Cycle("oal", Quantity.Length)["oal", Quantity.Length]);
    }

    [Fact]
    public void VolumeUnits_Convert()
    {
        Near(1000, CubicMillimetre.FromBase(CubicCentimetre.ToBase(1)));
        Near(16.387064, CubicCentimetre.FromBase(CubicInch.ToBase(1)));
        Near(1 / 0.06479891, GrainH2O.FromBase(GramH2O.ToBase(1)));   // GRT's water density for both
    }

    [Fact]
    public void Cycle_Volume_GoesThroughAllFiveUnits()
    {
        var seen = new List<UnitDef>();
        var u = UnitSet.Metric;
        for (int i = 0; i < 5; i++)
        {
            u = u.Cycle("casevol", Quantity.Volume);
            seen.Add(u["casevol", Quantity.Volume]);
        }
        Assert.Equal(new[] { GramH2O, CubicMillimetre, CubicInch, CubicCentimetre, GrainH2O }, seen);   // from grain H2O, casevol's default
    }

    [Fact]
    public void Chosen_IsTheKeysOwnUnit_OrNull()
    {
        Assert.Null(UnitSet.Metric.Chosen("Vb", Quantity.Volume));
        Assert.Same(CubicMillimetre, UnitSet.Metric.With("Vb", CubicMillimetre).Chosen("Vb", Quantity.Volume));
        Assert.Same(CubicCentimetre, UnitSet.Parse("Vb=cm³").Chosen("Vb", Quantity.Volume));
        Assert.Null(UnitSet.Parse("Vb=mm").Chosen("Vb", Quantity.Volume));
    }

    [Fact]
    public void Next_WrapsWithinTheQuantity()
    {
        Assert.Same(CubicCentimetre, UnitCatalog.Next(CubicInch));
        Assert.Same(Inch, UnitCatalog.Next(Millimetre));
    }

    [Fact]
    public void Is_HoldsOnlyWhenEveryKeyIsTheSystemUnit()
    {
        Assert.True(UnitSet.Metric.Is(UnitSet.Metric));
        Assert.False(UnitSet.Metric.Is(UnitSet.Imperial));
        var mixed = UnitSet.Metric.With("Dbul", Inch);
        Assert.False(mixed.Is(UnitSet.Metric));
        Assert.False(mixed.Is(UnitSet.Imperial));
        Assert.True(UnitSet.Metric.With("Dbul", Millimetre).Is(UnitSet.Metric));
        Assert.True(UnitSet.Parse("system=metric;po=hPa").Is(UnitSet.Metric));   // unknown symbols don't count
    }

    [Fact]
    public void ToCfg_ThenParse_RoundTrips()
    {
        var u = UnitSet.Imperial.With("caselen", Millimetre).With("pt", Celsius);
        var back = UnitSet.Parse(u.ToCfg());
        Assert.Equal(u.ToCfg(), back.ToCfg());
        Assert.Same(Millimetre, back["caselen", Quantity.Length]);
        Assert.Same(Inch, back["oal", Quantity.Length]);
        Assert.StartsWith("system=imperial;", u.ToCfg());
        Assert.Equal("system=metric", UnitSet.Metric.ToCfg());
    }

    /// <summary>GRT's fixed default: case volume shows grain H2O in either system;
    /// other volumes follow the system.</summary>
    [Fact]
    public void CaseVolume_DefaultsToGrainH2O_InBothSystems()
    {
        Assert.Same(GrainH2O, UnitSet.Metric["casevol", Quantity.Volume]);
        Assert.Same(GrainH2O, UnitSet.Imperial["casevol", Quantity.Volume]);
        Assert.Same(GrainH2O, UnitSet.Metric["Vb", Quantity.Volume]);   // eff. case volume too
        Assert.Same(GrainH2O, UnitSet.Default["Vb", Quantity.Volume]);        Assert.Same(GramH2O, UnitSet.Metric.Cycle("casevol", Quantity.Volume)["casevol", Quantity.Volume]);
        Assert.True(UnitSet.Metric.With("casevol", GrainH2O).Is(UnitSet.Metric));
        Assert.False(UnitSet.Metric.With("casevol", CubicInch).Is(UnitSet.Metric));
    }

    /// <summary>GRT's own cfg line (sample GordonsReloadingTool.cfg:243, abridged).</summary>
    [Fact]
    public void Parse_GrtValueUnits_KeepsUnknownSymbols()
    {
        const string grt = "mc=grain;caselen=mm;pressure=bar;Aeff=mm²;casevol=grain H2O;Vb=cm³;po=hPa;Dbul=in;"
            + "gsd=g/mm²;pc=kg/m³;pt=°C;time=ms;L01=1/bar*s;;junk";
        var u = UnitSet.Parse(grt);
        Assert.Same(Grain, u["mc", Quantity.Mass]);
        Assert.Same(Inch, u["Dbul", Quantity.Length]);
        Assert.Same(GrainH2O, u["casevol", Quantity.Volume]);
        Assert.Same(SquareMillimetre, u["Aeff", Quantity.Area]);
        Assert.Same(Celsius, u["pt", Quantity.Temperature]);
        Assert.Same(KilogramPerCubicMetre, u["pc", Quantity.Density]);
        var cfg = u.ToCfg();
        Assert.Contains("po=hPa", cfg);
        Assert.Contains("gsd=g/mm²", cfg);
        Assert.Contains("L01=1/bar*s", cfg);
        Assert.DoesNotContain("junk", cfg);
        Assert.StartsWith("system=metric;", cfg);   // no system part: metric
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("system=klingon")]
    public void Parse_NothingUsable_IsMetric(string? cfg) => Assert.True(UnitSet.Parse(cfg).Is(UnitSet.Metric));

    [Theory]
    [InlineData("mm²", "mm2")]
    [InlineData("cm³", "cm3")]
    [InlineData("°C", "Cel")]
    [InlineData("kg/m³", "kg/m3")]
    [InlineData("in²", "in2")]
    [InlineData("lb/ft³", "lb/ft3")]
    [InlineData("cm²", "cm2")]
    [InlineData("g/cm³", "g/cm3")]
    [InlineData("gr/in³", "gr/in3")]
    [InlineData("grain/in3", "gr/in3")]
    [InlineData("grain/in³", "gr/in3")]
    [InlineData("kJ/kg", "kJ/kg")]
    [InlineData("J/g", "J/g")]
    public void Find_TakesGrtSpellings(string grt, string ours) => Assert.Equal(ours, Find(grt)!.Symbol);

    /// <summary>Grains show as "gr" (and "gr H2O"); the stored symbol, the cfg and the file unit
    /// attributes keep GRT's "grain", and "grain" still parses.</summary>
    [Fact]
    public void Grain_LabelIsGr_SymbolStaysGrain()
    {
        Assert.Equal(("gr", "grain"), (Grain.Label, Grain.Symbol));
        Assert.Equal(("gr H2O", "grain H2O"), (GrainH2O.Label, GrainH2O.Symbol));
        Assert.Equal(("g", "mm", "g H2O"), (Gram.Label, Millimetre.Label, GramH2O.Label));
        Assert.Same(Grain, Find("grain"));
        Assert.Same(GrainH2O, Find("grain H2O"));
        Assert.Contains("mc=grain", UnitSet.Metric.With("mc", Grain).ToCfg());
    }

    [Fact]
    public void Result_ReadsGrtsResultKeys_OverTheSystem()   // Change Units ▸ cycles these keys
    {
        var u = UnitSet.Metric;
        Assert.Same(Bar, u.Result(Quantity.Pressure));
        u = u.CycleResult(Quantity.Pressure).CycleResult(Quantity.Velocity).CycleResult(Quantity.Energy)
            .CycleResult(Quantity.Length).CycleResult(Quantity.Impulse).CycleResult(Quantity.Force);
        Assert.Same(Psi, u["pressure", Quantity.Pressure]);
        Assert.Same(FootPerSecond, u["velocity", Quantity.Velocity]);
        Assert.Same(FootPound, u["energy", Quantity.Energy]);
        Assert.Same(Inch, u["xe", Quantity.Length]);
        Assert.Same(PoundForceSecond, u["impulse", Quantity.Impulse]);
        Assert.Same(Kilonewton, u["force", Quantity.Force]);
        Assert.Equal([Psi, FootPerSecond, FootPound, Inch, PoundForceSecond, Kilonewton],
            new[] { Quantity.Pressure, Quantity.Velocity, Quantity.Energy, Quantity.Length, Quantity.Impulse, Quantity.Force }
                .Select(u.Result));
        Assert.Same(Bar, u[Quantity.Pressure]);   // the system unit stays
        Assert.Same(Gram, u.Result(Quantity.Mass));   // no result key: the system unit
        Assert.Same(Psi, UnitSet.Parse("system=metric;pressure=psi").Result(Quantity.Pressure));   // GRT's cfg
    }

    /// <summary>View ▸ Change all units to ▸ default: GRT's per-key default units, a mixed set.</summary>
    [Fact]
    public void Default_IsGrtsPerKeyDefaults()
    {
        var u = UnitSet.Default;
        Assert.Same(Grain, u["mc", Quantity.Mass]);
        Assert.Same(Grain, u["charge", Quantity.Mass]);
        Assert.Same(Grain, u["mp", Quantity.Mass]);
        Assert.Same(Grain, u["laddermc", Quantity.Mass]);
        Assert.Same(GrainH2O, u["casevol", Quantity.Volume]);
        Assert.Same(GrainH2O, u["Vb", Quantity.Volume]);   // GRT's is cm³; GMP grain H2O like casevol
        Assert.Same(Millimetre, u["oal", Quantity.Length]);
        Assert.Same(Millimetre, u["gTailDiaA", Quantity.Length]);   // GRT's gtaildiaA, case aside
        Assert.Same(Bar, u["pMaxZul", Quantity.Pressure]);
        Assert.Same(Kilogram, u["mgun", Quantity.GunMass]);
        Assert.Same(Celsius, u["pt", Quantity.Temperature]);
        Assert.Same(SquareMillimetre, u["Aeff", Quantity.Area]);
        Assert.Same(KilogramPerCubicMetre, u["pc", Quantity.Density]);
        Assert.Equal([Bar, MetrePerSecond, Joule, Millimetre, NewtonSecond, Kilonewton],
            new[] { Quantity.Pressure, Quantity.Velocity, Quantity.Energy, Quantity.Length, Quantity.Impulse, Quantity.Force }
                .Select(u.Result));
        Assert.Same(Gram, u["notAGrtKey", Quantity.Mass]);   // GRT has no default: the stored (metric) unit
        Assert.Same(Grain, u["mc:1", Quantity.Mass]);   // GRT looks up the part before ':'
        Assert.Same(Gram, UnitSet.Metric["mc", Quantity.Mass]);   // metric keeps g
    }

    [Fact]
    public void Default_Is_AndCfgRoundTrip()
    {
        var u = UnitSet.Default;
        Assert.True(u.Is(UnitSet.Default));
        Assert.False(u.Is(UnitSet.Metric));
        Assert.False(u.Is(UnitSet.Imperial));
        Assert.False(UnitSet.Metric.Is(UnitSet.Default));
        Assert.True(u.With("mc", Grain).Is(UnitSet.Default));   // its own default
        Assert.False(u.With("mc", Gram).Is(UnitSet.Default));
        Assert.Equal("system=default", u.ToCfg());
        Assert.True(UnitSet.Parse("system=default").Is(UnitSet.Default));
        Assert.Same(Gram, UnitSet.Parse("system=default;mc=g")["mc", Quantity.Mass]);
    }
    [Fact]
    public void PerQuantity_PicksEachQuantitysUnit()   // a sister app's per-unit switches; GMP itself never calls it
    {
        Assert.Same(UnitSet.Imperial, UnitSet.PerQuantity(_ => true));
        Assert.Same(UnitSet.Metric, UnitSet.PerQuantity(_ => false));

        var u = UnitSet.PerQuantity(q => q != Quantity.Length);
        Assert.Same(Millimetre, u[Quantity.Length]);
        Assert.Same(Grain, u[Quantity.Mass]);
        Assert.Same(FootPerSecond, u[Quantity.Velocity]);
        Assert.Same(Psi, u[Quantity.Pressure]);
        Assert.Same(Millimetre, u.Result(Quantity.Length));
        Assert.Same(Psi, u.Result(Quantity.Pressure));
        Assert.Same(GrainH2O, u["casevol", Quantity.Volume]);   // the fixed key defaults still hold
        Assert.Same(Gram, u.With("mc", Gram)["mc", Quantity.Mass]);

        Assert.False(u.Is(UnitSet.Imperial));
        Assert.False(u.Is(UnitSet.Metric));
        Assert.True(u.Is(UnitSet.PerQuantity(q => q != Quantity.Length)));
        Assert.False(u.Is(UnitSet.PerQuantity(q => q != Quantity.Mass)));
        Assert.True(UnitSet.Metric.Is(UnitSet.Metric));
        Assert.True(UnitSet.Imperial.Is(UnitSet.Imperial));
        Assert.Equal("system=mixed", u.ToCfg());
        Assert.True(UnitSet.Parse(u.ToCfg()).Is(UnitSet.Metric));   // the cfg has no per-quantity system
    }

    // The display-only units: the factors against hand values.
    [Fact]
    public void NewUnits_FactorsAgainstHandValues()
    {
        Assert.Equal(1000.0, KilogramPerCubicMetre.FromBase(GramPerCubicCentimetre.ToBase(1)));            // 1 g/cm³ = 1000 kg/m³
        Near(3.9542721014575886, KilogramPerCubicMetre.FromBase(GrainPerCubicInch.ToBase(1)));            // 0.06479891 g / 16.387064 cm³
        Near(0.06479891 / 16.387064 * 1000, GrainPerCubicInch.Factor);
        Near(7000.0 / 1728, GrainPerCubicInch.FromBase(PoundPerCubicFoot.ToBase(1)));                     // 1 lb/ft³ = 7000 gr / 1728 in³
        Near(100, SquareMillimetre.FromBase(SquareCentimetre.ToBase(1)));                                 // 1 cm² = 100 mm²
        Near(1 / 6.4516, SquareInch.FromBase(SquareCentimetre.ToBase(1)));                                // 1 in² = 6.4516 cm²
        Assert.Equal(1.0, KilojoulePerKilogram.FromBase(JoulePerGram.ToBase(1)));                         // 1 J/g = 1 kJ/kg
        Assert.Equal(("cm2", "g/cm3", "gr/in3", "kJ/kg", "J/g"),
            (SquareCentimetre.Label, GramPerCubicCentimetre.Label, GrainPerCubicInch.Label, KilojoulePerKilogram.Label, JoulePerGram.Label));
    }

    /// <summary>The ruler cycles in catalog order: metric units together, then the imperial ones.</summary>
    [Fact]
    public void NewUnits_CycleOrder()
    {
        Assert.Equal(["mm2", "cm2", "in2"], For(Quantity.Area).Select(u => u.Symbol));
        Assert.Equal(["kg/m3", "g/cm3", "lb/ft3", "gr/in3"], For(Quantity.Density).Select(u => u.Symbol));
        Assert.Equal(["kJ/kg", "J/g"], For(Quantity.SpecificEnergy).Select(u => u.Symbol));
        Assert.Same(SquareCentimetre, Next(SquareMillimetre));
        Assert.Same(SquareMillimetre, Next(SquareInch));
        Assert.Same(GramPerCubicCentimetre, Next(KilogramPerCubicMetre));
        Assert.Same(KilogramPerCubicMetre, Next(GrainPerCubicInch));
        Assert.Same(KilojoulePerKilogram, Next(JoulePerGram));
    }

    /// <summary>GRT's defaults stay: Qex kJ/kg, pc/pcd kg/m³, Aeff mm², in both systems (no imperial Qex unit: J/gr
    /// would mix metric and imperial units).</summary>
    [Fact]
    public void NewUnits_DefaultsUnchanged()
    {
        foreach (var u in new[] { UnitSet.Metric, UnitSet.Imperial, UnitSet.Default, UnitSet.PerQuantity(_ => true), UnitSet.PerQuantity(_ => false) })
        {
            Assert.Same(KilojoulePerKilogram, u["Qex", Quantity.SpecificEnergy]);
            Assert.Same(KilojoulePerKilogram, u[Quantity.SpecificEnergy]);
        }
        Assert.Same(KilogramPerCubicMetre, UnitSet.Default["pc", Quantity.Density]);
        Assert.Same(SquareMillimetre, UnitSet.Default["Aeff", Quantity.Area]);
        var c = UnitSet.Default.With("Qex", JoulePerGram).With("pc", GrainPerCubicInch).With("Aeff", SquareCentimetre);
        var back = UnitSet.Parse(c.ToCfg());
        Assert.Same(JoulePerGram, back["Qex", Quantity.SpecificEnergy]);
        Assert.Same(GrainPerCubicInch, back["pc", Quantity.Density]);
        Assert.Same(SquareCentimetre, back["Aeff", Quantity.Area]);
    }

    /// <summary>Units a power of ten apart move the decimal point: no binary rounding from the unit change.</summary>
    [Theory]
    [InlineData(1.005, "g/cm3", "kg/m3", 1005)]
    [InlineData(1.6035, "g/cm3", "kg/m3", 1603.5)]
    [InlineData(1603.5, "kg/m3", "g/cm3", 1.6035)]
    [InlineData(0.40123, "cm2", "mm2", 40.123)]
    [InlineData(40.123, "mm2", "cm2", 0.40123)]
    [InlineData(1e-300, "cm2", "mm2", 1e-298)]
    [InlineData(-2.5, "g/cm3", "kg/m3", -2500)]
    [InlineData(3730, "J/g", "kJ/kg", 3730)]
    [InlineData(0.1, "mm", "mm", 0.1)]
    public void Convert_PowerOfTen_IsExact(double value, string from, string to, double want) =>
        Assert.Equal(want, UnitCatalog.Convert(value, Find(from)!, Find(to)!));

    [Fact]
    public void Convert_OtherUnits_GoThroughTheBase()
    {
        Assert.Equal(GrainPerCubicInch.FromBase(1600), UnitCatalog.Convert(1600, KilogramPerCubicMetre, GrainPerCubicInch));
        Assert.Equal(Fahrenheit.FromBase(21.1), UnitCatalog.Convert(21.1, Celsius, Fahrenheit));
        Assert.Equal(double.PositiveInfinity, UnitCatalog.Convert(double.PositiveInfinity, SquareCentimetre, SquareMillimetre));
        Assert.True(double.IsNaN(UnitCatalog.Convert(double.NaN, GramPerCubicCentimetre, KilogramPerCubicMetre)));
        Assert.Equal(0.0, UnitCatalog.Convert(0, GramPerCubicCentimetre, KilogramPerCubicMetre));
    }
}
