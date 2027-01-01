// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Xml.Linq;

namespace Grt.Core.Import;

/// <summary>Caldwell chronograph CSV, in either of two layouts.
/// <para>The older one: a "#",unit row starts a series (fps, ft/s, mps or m/s; any
/// other unit starts none), an AVG row ends it; a row with field 1 &gt; 0 and field 2 &gt; 100 is a shot. Rows with fewer
/// than 3 fields are skipped. A series with no shots is kept, as in GRT.</para>
/// <para>The newer app export (ours; GRT predates it): the first line is a header naming its columns ("String Name",
/// "Shot Number", "Velocity (FPS)", "Velocity (MPS)", "Exclude Shot", "Time", "Device Type", "Firearm Name", …), found
/// by name. One series per String Name in file order, named after it; shots in Shot Number order (the app writes the
/// newest first). Velocity is the MPS column, else FPS converted; a row with neither is skipped. Exclude Shot true keeps
/// the shot but leaves it out of the summary.</para></summary>
public static class CaldwellImport
{
    const string Source = "Caldwell";

    public static ImportResult Read(string text, string fileName)
    {
        text = text.Replace("\uFEFF", "");
        var first = ImportText.Lines(text).FirstOrDefault();
        return first is not null && Header(first) is { } col ? ReadApp(text, fileName, col) : ReadClassic(text, fileName);
    }

    static ImportResult ReadClassic(string text, string fileName)
    {
        var charges = new List<XElement>();
        XElement? series = null;
        double factor = 1;
        foreach (var line in ImportText.Lines(text))
        {
            var f = ImportText.Fields(line, ',');
            if (f.Count < 3) continue;
            if (f[0] == "#")
            {
                series = null;
                factor = f[1].ToLowerInvariant() switch { "fps" or "ft/s" => ImportText.FtToM, "mps" or "m/s" => 1, _ => 0 };
                if (factor == 0) continue;
                series = MeasurementEdit.NewCharge($"Caldwell {charges.Count + 1}", Source, $"Caldwell \"{fileName}\"");
                charges.Add(series);
            }
            else if (ImportText.Is(f[0], "AVG")) series = null;
            else if (series != null && ImportText.TryNumber(f[0], ',', out var n) && n > 0
                     && ImportText.TryNumber(f[1], ',', out var v) && v > 100)
                series.Add(MeasurementEdit.NewShot("", v * factor, ""));
        }
        return new(charges);
    }

    // Column name → index, or null when the line is not the app's header: Shot Number, with Velocity (FPS) or (MPS).
    static Dictionary<string, int>? Header(string line)
    {
        var cols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var fields = ImportText.Fields(line, ',');
        for (var i = 0; i < fields.Count; i++) cols.TryAdd(fields[i].Trim(), i);
        return cols.ContainsKey("Shot Number") && (cols.ContainsKey("Velocity (FPS)") || cols.ContainsKey("Velocity (MPS)")) ? cols : null;
    }

    static ImportResult ReadApp(string text, string fileName, Dictionary<string, int> col)
    {
        var groups = new List<(string Name, List<List<string>> Rows)>();
        foreach (var line in ImportText.Lines(text).Skip(1))
        {
            var f = ImportText.Fields(line, ',');
            if (Velocity(f, col) is null) continue;
            var name = Get(f, col, "String Name").Trim();
            var g = groups.FindIndex(x => x.Name == name);
            if (g < 0) groups.Add((name, [f]));
            else groups[g].Rows.Add(f);
        }

        var charges = new List<XElement>();
        foreach (var (name, rows) in groups)
        {
            var firstRow = rows[0];
            var note = string.Join(" – ", new[] { $"Caldwell \"{fileName}\"", Get(firstRow, col, "Firearm Name").Trim(),
                Get(firstRow, col, "Device Type").Trim() }.Where(s => s.Length > 0));
            var charge = MeasurementEdit.NewCharge(name.Length > 0 ? name : $"Caldwell {charges.Count + 1}", Source, note);
            // Stable: rows without a shot number keep their file order, after the numbered ones.
            foreach (var f in rows.OrderBy(f => ImportText.TryInt(Get(f, col, "Shot Number"), out var n) ? n : int.MaxValue))
            {
                var excluded = ImportText.Is(Get(f, col, "Exclude Shot"), "true");
                var shotNote = string.Join(", ", new[] { Get(f, col, "Time").Trim(), excluded ? "excluded" : "",
                    Get(f, col, "Shot Notes").Trim() }.Where(s => s.Length > 0));
                var shot = MeasurementEdit.NewShot("", Velocity(f, col)!.Value, shotNote);
                if (excluded) shot.SetAttributeValue("excludefromsummary", "true");
                charge.Add(shot);
            }
            charges.Add(charge);
        }
        return new(charges);
    }

    static string Get(List<string> f, Dictionary<string, int> col, string name) =>
        col.TryGetValue(name, out var i) && i < f.Count ? f[i] : "";

    static double? Velocity(List<string> f, Dictionary<string, int> col) =>
        ImportText.TryNumber(Get(f, col, "Velocity (MPS)"), ',', out var ms) && ms > 0 ? ms
        : ImportText.TryNumber(Get(f, col, "Velocity (FPS)"), ',', out var fps) && fps > 0 ? fps * ImportText.FtToM
        : null;
}
