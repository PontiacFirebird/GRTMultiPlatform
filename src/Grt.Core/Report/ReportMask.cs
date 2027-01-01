// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

namespace Grt.Core.Report;

/// <summary>GRT's default report mask for a display unit: a value printed
/// without a format keeps this many decimals, trailing zeros included.</summary>
public static class ReportMask
{
    public static string For(UnitDef unit) => unit.Symbol switch
    {
        "m/s" or "ft/s" or "mm3" => "-#.0",
        // GMP's display-only units: gr/in³ as lb/ft³, g/cm³ as GRT's g/ml, cm² as GRT's cm²; J/g as kJ/kg
        "mm" or "grain" or "grain H2O" or "lb/ft3" or "gr/in3" => "-#.00",
        "g" or "mm2" or "g/cm3" => "-#.000",
        "in" or "in2" or "in3" or "cm3" or "g H2O" or "kg" or "lb" or "cm2" => "-#.0000",
        _ => "-#",
    };
}
