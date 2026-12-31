// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Grt.App.Services;
using Grt.Core;

namespace Grt.App.ViewModels;

/// <summary>A powder on the "All powders" list, ticked while the shown inventory has it.</summary>
public sealed partial class PowderChoice(PowderItem item) : ObservableObject
{
    public PowderItem Item { get; } = item;
    [ObservableProperty] bool _inInventory;
}

/// <summary>Parametric powder search's "Powder inventory" tab: every powder on one side, the chosen inventory on the
/// other, both by manufacturer. The inventories are shared by the open windows; each window has its own choice of one.</summary>
public sealed partial class PowderInventoryViewModel : ObservableObject
{
    readonly IReadOnlyList<PowderRow> _rows;
    readonly PowderInventoryStore _store;
    readonly IDialogs _dialogs;
    readonly IReadOnlyList<PowderChoice> _choices;
    readonly IReadOnlyList<string> _makers;
    string _name;

    public PowderInventoryViewModel(IReadOnlyList<PowderRow> rows, PowderInventoryStore store, IDialogs dialogs)
    {
        (_rows, _store, _dialogs, _name) = (rows, store, dialogs, store.Selected);
        _choices = ByMaker(rows).Select(r => new PowderChoice(new(r))).ToList();
        _makers = _choices.Select(c => c.Item.Row.Info.Maker).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        Makers = [Strings.Get("Db_FilterAll"), .. _makers];
        _listed = _choices;
        Names = new(store.All.Select(i => i.Name));
        store.Changed += Reload;
        Reload();
    }

    /// <summary>By manufacturer, then name and lot.</summary>
    public static IEnumerable<PowderRow> ByMaker(IEnumerable<PowderRow> rows) =>
        rows.OrderBy(r => r.Info.Maker, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.Info.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.Info.LotId, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>The window closed: the shared inventories no longer hold on to it.</summary>
    public void Detach() => _store.Changed -= Reload;

    // ---- all powders ----

    /// <summary>"all" and each manufacturer.</summary>
    public IReadOnlyList<string> Makers { get; }
    [ObservableProperty] int _makerIndex;
    /// <summary>All, GMP (the program's database) and User (the user's own powders).</summary>
    public IReadOnlyList<string> Databases { get; } = [Strings.Get("Db_FilterAll"), PowderItem.DatabaseName(false), PowderItem.DatabaseName(true)];
    [ObservableProperty] int _databaseIndex;
    [ObservableProperty] string _search = "";
    [ObservableProperty] IReadOnlyList<PowderChoice> _listed;

    partial void OnMakerIndexChanged(int value) => List();
    partial void OnDatabaseIndexChanged(int value) => List();
    partial void OnSearchChanged(string value) => List();

    void List()
    {
        var maker = MakerIndex > 0 ? _makers[MakerIndex - 1] : null;
        Listed = _choices.Where(c => (maker == null || string.Equals(c.Item.Row.Info.Maker, maker, StringComparison.OrdinalIgnoreCase))
            && (DatabaseIndex <= 0 || c.Item.Row.User == (DatabaseIndex == 2))
            && BurnRateRanking.Matches(c.Item.Row.Info, Search ?? "")).ToList();
    }

    // ---- the inventory ----

    /// <summary>The inventories' names.</summary>
    public ObservableCollection<string> Names { get; }

    /// <summary>The inventory this window shows; a new window starts with the one chosen last.</summary>
    public string? SelectedName
    {
        get => _name;
        set
        {
            if (value == null || value == _name || _store.Find(value) == null) return;   // null: the box while its list changes
            _name = value;
            Reload();
            _ = TryAsync(() => _store.Select(value));
        }
    }

    /// <summary>The inventory's powders that the databases have, by manufacturer.</summary>
    public ObservableCollection<PowderItem> Items { get; } = new();

    /// <summary>"3 not found in the databases" for the powders <see cref="Items"/> can't show; else empty.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasMissing))] string _missingText = "";
    public bool HasMissing => MissingText.Length > 0;
    public bool IsEmpty => Items.Count == 0;

    /// <summary><see cref="Items"/> changed.</summary>
    public event Action? ItemsChanged;

    PowderInventory Current => _store.Find(_name) ?? _store.Find(_store.Selected)!;

    void Reload()
    {
        var current = Current;
        _name = current.Name;
        // a box drops its choice when that leaves its list: the new names come first, then the choice, then the old ones go
        var names = _store.All.Select(i => i.Name).ToList();
        for (int i = 0, at = 0; i < names.Count; i++, at++)
        {
            int old = Names.IndexOf(names[i]);
            if (old < 0) Names.Insert(at, names[i]); else at = old;
        }
        OnPropertyChanged(nameof(SelectedName));
        for (int i = Names.Count - 1; i >= 0; i--)
            if (!names.Contains(Names[i])) Names.RemoveAt(i);

        var found = current.Powders.Select(p => p.FindIn(_rows)).ToList();
        int missing = found.Count(r => r == null);
        MissingText = missing > 0 ? Strings.Format("Synth_InvMissing", missing) : "";
        var rows = ByMaker(found.OfType<PowderRow>().Distinct(ReferenceEqualityComparer.Instance).Cast<PowderRow>()).ToList();
        if (rows.SequenceEqual(Items.Select(i => i.Row), ReferenceEqualityComparer.Instance)) return;
        Items.Clear();
        foreach (var r in rows) Items.Add(new(r));
        var have = rows.ToHashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var c in _choices) c.InInventory = have.Contains(c.Item.Row);
        OnPropertyChanged(nameof(IsEmpty));
        ItemsChanged?.Invoke();
    }

    public Task AddAsync(IEnumerable<PowderItem> powders)
    {
        var current = Current;
        var add = powders.Where(p => Items.All(i => !ReferenceEquals(i.Row, p.Row))).Select(p => InventoryPowder.Of(p.Row))
            .Distinct().ToList();
        return add.Count == 0 ? Task.CompletedTask : PutAsync(current with { Powders = [.. current.Powders, .. add] });
    }

    public Task RemoveAsync(IEnumerable<PowderItem> powders)
    {
        var current = Current;
        var off = powders.Select(p => p.Row).ToHashSet<object>(ReferenceEqualityComparer.Instance);
        return off.Count == 0 ? Task.CompletedTask
            : PutAsync(current with { Powders = current.Powders.Where(p => p.FindIn(_rows) is not { } r || !off.Contains(r)).ToList() });
    }

    [RelayCommand]
    async Task NewAsync()
    {
        if (await AskNameAsync(_store.FreeName(Strings.Get("Synth_MyInventory"))) is { } name) await PutAsync(new(name, []));
    }

    [RelayCommand]
    async Task CopyAsync()
    {
        if (await AskNameAsync(_store.FreeName(_name)) is { } name) await PutAsync(Current with { Name = name });
    }

    [RelayCommand]
    async Task RenameAsync()
    {
        var from = _name;
        if (await AskNameAsync(from, from) is not { } name || name == from) return;
        if (await TryAsync(() => _store.Rename(from, name))) SelectedName = name;
    }

    [RelayCommand]
    async Task DeleteAsync()
    {
        var name = _name;
        if (await _dialogs.ConfirmAsync(Strings.Format("Leak_DeleteConfirm", $"\"{name}\""), Strings.Get("Leak_DeleteYes")))
            await TryAsync(() => _store.Delete(name));
    }

    /// <summary>A name no other inventory has; null when canceled, left empty or taken (which it says).</summary>
    async Task<string?> AskNameAsync(string suggested, string? own = null)
    {
        if ((await _dialogs.AskTextAsync(Strings.Get("Synth_InvName"), suggested))?.Trim() is not { Length: > 0 } name) return null;
        if (_store.Find(name) == null || own != null && PowderInventoryStore.SameName(name, own)) return name;
        await _dialogs.ShowErrorAsync(Strings.Format("Synth_InvNameTaken", name));
        return null;
    }

    /// <summary>Shows an inventory with just these powders: one that has them already, else a new one of this name.
    /// False when it could not be saved.</summary>
    public async Task<bool> UseAsync(string name, IReadOnlyList<PowderKey> keys)
    {
        static PowderKey Key(InventoryPowder p) => new(p.Maker, p.Name, p.LotId);
        var want = keys.ToHashSet();
        if (_store.All.FirstOrDefault(i => want.SetEquals(i.Powders.Select(Key))) is { } same)
        {
            SelectedName = same.Name;
            return true;
        }
        return await PutAsync(new(_store.FreeName(name), want.Select(k => new InventoryPowder(k.Maker, k.Name, k.LotId)).ToList()));
    }

    async Task<bool> PutAsync(PowderInventory inventory)
    {
        if (!await TryAsync(() => _store.Put(inventory))) return false;
        SelectedName = inventory.Name;
        return true;
    }

    /// <summary>A change of the saved inventories; says so when the file can't be written.</summary>
    async Task<bool> TryAsync(Action change)
    {
        try { change(); return true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await _dialogs.ShowErrorAsync(Strings.Format("Error_SaveFailed", Strings.Get("Synth_TabInventory"), e.Message));
            return false;
        }
    }
}
