// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

namespace Grt.Core;

/// <summary>Panel order as columns separated by '|', each containing panel identifiers from top to bottom.
/// Hidden panels remain in the arrangement so they return to their place when shown again.</summary>
public static class PaneArrangement
{
    public const char Compact = 'C', Caliber = 'A', Drawing = 'D', Projectile = 'P', Propellant = 'F', Results = 'R';
    const string All = "CADPFR";

    public enum Side { Left, Right, Above, Below }

    public static bool IsValid(string? arrangement)
    {
        if (string.IsNullOrEmpty(arrangement)) return false;
        var columns = arrangement.Split('|');
        var panels = string.Concat(columns);
        return columns.All(c => c.Length > 0) && panels.Length == All.Length &&
            All.All(c => panels.Count(p => p == c) == 1);
    }

    public static string Default(int resultsAt) => resultsAt switch
    {
        PaneSplits.ResultsLeft => "R|C|AD|PF",
        PaneSplits.ResultsMiddle => "C|AD|R|PF",
        _ => "C|AD|PF|R",
    };

    /// <summary>Place results as its own column, without disturbing other panels.</summary>
    public static string PlaceResults(string arrangement, int at)
    {
        if (!IsValid(arrangement)) throw new ArgumentException("Invalid panel arrangement.", nameof(arrangement));
        if (at is < PaneSplits.ResultsLeft or > PaneSplits.ResultsRight) throw new ArgumentOutOfRangeException(nameof(at));
        var columns = arrangement.Split('|').Select(c => c.Replace("R", "", StringComparison.Ordinal))
            .Where(c => c.Length > 0).ToList();
        int index = at switch
        {
            PaneSplits.ResultsLeft => 0,
            PaneSplits.ResultsMiddle => columns.FindIndex(c => c.Contains(Caliber)) + 1,
            _ => columns.Count,
        };
        columns.Insert(index, "R");
        return string.Join('|', columns);
    }

    /// <summary>Move a panel next to a target, adding a column for left/right and a row for above/below.</summary>
    public static string Move(string arrangement, char panel, char target, Side side)
    {
        if (!IsValid(arrangement)) throw new ArgumentException("Invalid panel arrangement.", nameof(arrangement));
        if (!All.Contains(panel)) throw new ArgumentOutOfRangeException(nameof(panel));
        if (!All.Contains(target)) throw new ArgumentOutOfRangeException(nameof(target));
        if (!Enum.IsDefined(side)) throw new ArgumentOutOfRangeException(nameof(side));
        if (panel == target) return arrangement;
        var columns = arrangement.Split('|').Select(c => c.ToList()).ToList();
        var source = columns.Single(c => c.Contains(panel));
        source.Remove(panel);
        if (source.Count == 0) columns.Remove(source);
        var destination = columns.Single(c => c.Contains(target));
        int col = columns.IndexOf(destination), row = destination.IndexOf(target);
        switch (side)
        {
            case Side.Left: columns.Insert(col, [panel]); break;
            case Side.Right: columns.Insert(col + 1, [panel]); break;
            case Side.Above: destination.Insert(row, panel); break;
            case Side.Below: destination.Insert(row + 1, panel); break;
        }
        return string.Join('|', columns.Select(c => new string(c.ToArray())));
    }
}
