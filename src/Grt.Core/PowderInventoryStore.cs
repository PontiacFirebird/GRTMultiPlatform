// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Text;
using System.Text.Json;

namespace Grt.Core;

/// <summary>A powder on an inventory, by its names; User tells the user's own entry from a database one of the same
/// names.</summary>
public sealed record InventoryPowder(string Maker, string Name, string LotId, bool User = false)
{
    public static InventoryPowder Of(PowderRow r) => new(r.Info.Maker, r.Info.Name, r.Info.LotId, r.User);

    /// <summary>The powder's row: the one from the same source first, else the other of the same names; null when
    /// neither database has it.</summary>
    public PowderRow? FindIn(IEnumerable<PowderRow> rows)
    {
        PowderRow? other = null;
        foreach (var r in rows)
        {
            if (r.Info.Maker != Maker || r.Info.Name != Name || r.Info.LotId != LotId) continue;
            if (r.User == User) return r;
            other ??= r;
        }
        return other;
    }
}

/// <summary>A named list of powders the user has.</summary>
public sealed record PowderInventory(string Name, IReadOnlyList<InventoryPowder> Powders);

/// <summary>Parametric powder search's inventories, in powder-inventories.json in the user folder. Each change is
/// written at once, and counts only when the file has it. There is always at least one inventory: with none saved, an
/// empty one of the default name.</summary>
public sealed class PowderInventoryStore
{
    sealed record FileModel(string? Selected, IReadOnlyList<PowderInventory>? Inventories);

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    readonly string? _path;
    readonly string _defaultName;
    // the file exists but could not be read (locked, no access): saving would wipe it, so a change reads it first
    bool _unread;

    /// <summary>A store kept in memory only.</summary>
    public PowderInventoryStore(string defaultName) : this(null, defaultName) { }

    PowderInventoryStore(string? path, string defaultName)
    {
        (_path, _defaultName) = (path, defaultName);
        All = [new(defaultName, [])];
        Selected = defaultName;
    }

    public static string DefaultFile() => Path.Combine(UserDb.DefaultFolder(), "powder-inventories.json");

    /// <summary>Reads the file. Missing = empty. Damaged = a copy is kept as ".bad" and the store starts empty.</summary>
    public static PowderInventoryStore Load(string path, string defaultName)
    {
        var store = new PowderInventoryStore(path, defaultName);
        try { store.ReadFile(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { store._unread = true; }
        return store;
    }

    /// <summary>Every inventory, by name; never empty.</summary>
    public IReadOnlyList<PowderInventory> All { get; private set; }

    /// <summary>The name of the inventory chosen last, always one of <see cref="All"/>.</summary>
    public string Selected { get; private set; }

    /// <summary>Raised after a change.</summary>
    public event Action? Changed;

    public static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    public PowderInventory? Find(string name) => All.FirstOrDefault(i => SameName(i.Name, name));

    /// <summary>The name, or with " (2)", " (3)" … when an inventory has it already.</summary>
    public string FreeName(string name)
    {
        var free = name;
        for (int n = 2; Find(free) != null; n++) free = $"{name} ({n})";
        return free;
    }

    // The changes below throw IOException or UnauthorizedAccessException, with nothing changed, when the file can't be written.

    public void Select(string name)
    {
        if (Find(name) is { } i && i.Name != Selected) Change(() => (All, i.Name));
    }

    /// <summary>Adds the inventory, or replaces the one of its name, and selects it.</summary>
    public void Put(PowderInventory inventory) =>
        Change(() => ([.. All.Where(i => !SameName(i.Name, inventory.Name)), inventory], inventory.Name));

    public void Rename(string from, string to) =>
        Change(() => (All.Select(i => SameName(i.Name, from) ? i with { Name = to } : i).ToList(), SameName(Selected, from) ? to : Selected));

    public void Delete(string name) => Change(() => (All.Where(i => !SameName(i.Name, name)).ToList(), Selected));

    void Change(Func<(IReadOnlyList<PowderInventory> All, string Selected)> change)
    {
        if (_unread)
        {
            ReadFile();
            _unread = false;
        }
        var (all, selected) = Valid(change());
        if (_path != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            AtomicFile.WriteAllText(_path, JsonSerializer.Serialize(new FileModel(selected, all), Json), new UTF8Encoding(false));
        }
        (All, Selected) = (all, selected);
        Changed?.Invoke();
    }

    (IReadOnlyList<PowderInventory>, string) Valid((IReadOnlyList<PowderInventory> All, string Selected) s)
    {
        var all = s.All.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (all.Count == 0) all.Add(new(_defaultName, []));
        return (all, all.Find(i => SameName(i.Name, s.Selected))?.Name ?? all[0].Name);
    }

    void ReadFile()
    {
        if (_path == null || !File.Exists(_path)) return;
        var text = BoundedFile.ReadAllText(_path);
        try
        {
            var read = JsonSerializer.Deserialize<FileModel>(text);
            // a hand edit may leave out anything
            var all = (read?.Inventories ?? []).Where(i => !string.IsNullOrWhiteSpace(i?.Name))
                .DistinctBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .Select(i => i with
                {
                    Powders = (i.Powders ?? []).Where(p => p is { Maker: not null, Name: not null, LotId: not null }).Distinct().ToList(),
                }).ToList();
            (All, Selected) = Valid((all, read?.Selected ?? ""));
        }
        catch (JsonException)
        {
            try { File.Copy(_path, _path + ".bad", overwrite: true); }
            catch (Exception c) when (c is IOException or UnauthorizedAccessException) { }
        }
    }
}
