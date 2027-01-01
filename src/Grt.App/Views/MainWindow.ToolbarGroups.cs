// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Grt.App.ViewModels;

namespace Grt.App.Views;

public partial class MainWindow
{
    sealed class ToolbarGroup(string id, List<Control> controls, Border grip)
    {
        public string Id { get; } = id;
        public List<Control> Controls { get; } = controls;
        public Border Grip { get; } = grip;
    }

    readonly List<ToolbarGroup> _toolbarGroups = [];
    readonly List<Control> _toolbarSeparators = [];
    Control? _modelSeparator;
    readonly Canvas _toolbarGripOverlay = new();
    readonly Border _toolbarGroupMarker = new() { Width = 4, IsVisible = false, IsHitTestVisible = false };
    readonly Dictionary<Control, IDisposable> _toolbarGripMargins = [];
    MainWindowViewModel? _toolbarGroupsVm;
    IPointer? _toolbarGroupPointer;
    ToolbarGroup? _draggedToolbarGroup;
    Point _toolbarGroupDragStart;
    bool _updatingToolbarGrips;

    void InitializeToolbarGroups()
    {
        var entries = MenuModel.Toolbar;
        var controls = Toolbar.Children.ToArray();
        var group = new List<Control>();
        string? id = null, labelKey = null;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            id ??= entry.Name ?? entry.Key;
            if (!entry.IsSeparator) labelKey ??= entry.Key ?? (entry.Kind == MenuKind.ModelPanel ? "Label_Bnp1Model" : null);
            if (entry.IsSeparator)
            {
                if (entry.Bnp1) _modelSeparator = controls[i];
                else _toolbarSeparators.Add(controls[i]);
            }
            else group.Add(controls[i]);
            if (entry.IsSeparator || i == entries.Count - 1)
            {
                var grip = new Border
                {
                    Name = "ToolbarGroupGrip" + id,
                    Width = 16,
                    IsVisible = false,
                    Cursor = new Cursor(StandardCursorType.SizeAll),
                    Child = new TextBlock { Text = "⋮⋮", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                };
                grip[!Border.BackgroundProperty] = new DynamicResourceExtension("GrtSelectedBg");
                AutomationProperties.SetName(grip, Strings.Format("ToolbarGroup_Name", Strings.Plain(labelKey ?? "Cmd_MoveWindows")));
                ToolTip.SetTip(grip, Strings.Get("ToolbarGroup_Tip"));
                var section = new ToolbarGroup(id!, group, grip);
                _toolbarGroups.Add(section);
                _toolbarGripOverlay.Children.Add(grip);
                grip.PointerPressed += (_, e) => BeginToolbarGroupDrag(section, e);
                grip.PointerMoved += OnToolbarGroupPointerMoved;
                grip.PointerReleased += OnToolbarGroupPointerReleased;
                grip.PointerCaptureLost += (_, _) => CancelToolbarGroupDrag();
                group = [];
                id = null;
                labelKey = null;
            }
        }
        _toolbarGroupMarker[!Border.BackgroundProperty] = new DynamicResourceExtension("GrtAccent");
        _toolbarGripOverlay.Children.Add(_toolbarGroupMarker);
        ((Grid)ToolbarArea.Parent!).Children.Add(_toolbarGripOverlay);
        LayoutUpdated += (_, _) => PositionToolbarGrips();
        DataContextChanged += (_, _) => AttachToolbarGroups(DataContext as MainWindowViewModel);
        Closed += (_, _) => AttachToolbarGroups(null);
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || _toolbarGroupPointer is null) return;
            CancelToolbarGroupDrag();
            e.Handled = true;
        };
    }

    void AttachToolbarGroups(MainWindowViewModel? vm)
    {
        if (_toolbarGroupsVm is { } old)
        {
            old.PropertyChanged -= ToolbarGroupsVmChanged;
            old.Shell.PropertyChanged -= ToolbarGroupsShellChanged;
        }
        CancelToolbarGroupDrag();
        _toolbarGroupsVm = vm;
        if (vm is not null)
        {
            vm.PropertyChanged += ToolbarGroupsVmChanged;
            vm.Shell.PropertyChanged += ToolbarGroupsShellChanged;
        }
        ApplyToolbarGroupOrder();
        PositionToolbarGrips();
    }

    void ToolbarGroupsVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainWindowViewModel.MoveWindows)) return;
        if (_toolbarGroupsVm?.MoveWindows != true) CancelToolbarGroupDrag();
        PositionToolbarGrips();
    }

    void ToolbarGroupsShellChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AppShell.ToolbarGroupOrder)) return;
        CancelToolbarGroupDrag();
        ApplyToolbarGroupOrder();
    }

    internal static string[] NormalizeToolbarGroupOrder(IEnumerable<string>? order, IEnumerable<string> defaults)
    {
        var known = defaults.ToArray();
        var result = new List<string>();
        foreach (var id in order ?? [])
            if (known.Contains(id, StringComparer.Ordinal) && !result.Contains(id, StringComparer.Ordinal)) result.Add(id);
        foreach (var id in known)
            if (!result.Contains(id, StringComparer.Ordinal)) result.Add(id);
        return [.. result];
    }

    List<ToolbarGroup> OrderedToolbarGroups() => NormalizeToolbarGroupOrder(_toolbarGroupsVm?.Shell.ToolbarGroupOrder, _toolbarGroups.Select(g => g.Id))
        .Select(id => _toolbarGroups.Single(g => g.Id == id)).ToList();

    static int ToolbarBoundary(List<ToolbarGroup> sections, int index) =>
        sections.Take(index).Sum(g => g.Controls.Count) + Math.Min(index, sections.Count - 1);

    void ApplyToolbarGroupOrder()
    {
        var sections = OrderedToolbarGroups();
        Toolbar.Children.Clear();
        var ordinarySeparator = 0;
        var modelIndex = sections.FindIndex(g => g.Id == "ModelButton");
        var modelSeparatorIndex = modelIndex == sections.Count - 1 ? modelIndex - 1 : modelIndex;
        for (var i = 0; i < sections.Count; i++)
        {
            foreach (var control in sections[i].Controls) Toolbar.Children.Add(control);
            if (i < sections.Count - 1)
                Toolbar.Children.Add(i == modelSeparatorIndex && _modelSeparator is not null ? _modelSeparator : _toolbarSeparators[ordinarySeparator++]);
        }
        RefreshInspectorToolbar();
        PositionToolbarGrips();
    }

    void PositionToolbarGrips()
    {
        if (_updatingToolbarGrips) return;
        _updatingToolbarGrips = true;
        try
        {
            var enabled = _toolbarGroupsVm?.MoveWindows == true;
            var firsts = enabled ? _toolbarGroups.Select(g => g.Controls.FirstOrDefault(c => c is not Separator && c.IsVisible)).Where(c => c is not null).ToHashSet() : [];
            foreach (var control in _toolbarGripMargins.Keys.Where(c => !firsts.Contains(c)).ToArray())
            {
                _toolbarGripMargins[control].Dispose();
                _toolbarGripMargins.Remove(control);
            }
            foreach (var control in firsts)
            {
                if (control is null || _toolbarGripMargins.ContainsKey(control)) continue;
                var margin = control.Margin;
                _toolbarGripMargins.Add(control, control.SetValue(MarginProperty,
                    new Thickness(margin.Left + 16, margin.Top, margin.Right, margin.Bottom), BindingPriority.Animation)!);
            }
            foreach (var section in _toolbarGroups)
            {
                var control = enabled ? section.Controls.FirstOrDefault(c => c is not Separator && c.IsVisible) : null;
                var grip = section.Grip;
                if (control?.TranslatePoint(default, _toolbarGripOverlay) is not { } at || control.Bounds.Height <= 0)
                {
                    grip.IsVisible = false;
                    continue;
                }
                Canvas.SetLeft(grip, at.X - 16);
                Canvas.SetTop(grip, at.Y);
                grip.Height = control.Bounds.Height;
                grip.IsVisible = true;
            }
        }
        finally { _updatingToolbarGrips = false; }
    }

    void BeginToolbarGroupDrag(ToolbarGroup group, PointerPressedEventArgs e)
    {
        if (_toolbarGroupsVm?.MoveWindows != true || !e.GetCurrentPoint(group.Grip).Properties.IsLeftButtonPressed) return;
        _draggedToolbarGroup = group;
        _toolbarGroupPointer = e.Pointer;
        _toolbarGroupDragStart = e.GetPosition(this);
        e.Pointer.Capture(group.Grip);
        e.Handled = true;
    }

    // The sections in display order, with null standing for the docked Inspector
    List<ToolbarGroup?> ToolbarSlotItems()
    {
        var sections = OrderedToolbarGroups();
        var items = sections.ToList<ToolbarGroup?>();
        if (_toolbarGroupsVm?.InspectorToolbarPosition is { } position)
            items.Insert(Enumerable.Range(0, sections.Count + 1).MinBy(i => Math.Abs(ToolbarBoundary(sections, i) - position)), null);
        return items;
    }

    (int Index, Point Point, double Height)? ToolbarGroupSlot(Point point)
    {
        if (ToolbarArea.TranslatePoint(default, this) is not { } origin || !new Rect(origin, ToolbarArea.Bounds.Size).Contains(point)) return null;
        var items = ToolbarSlotItems();
        var slots = new List<(int Index, Point Point, double Height)>();
        for (var i = 0; i < items.Count; i++)
        {
            IEnumerable<Control> controls = items[i]?.Controls ?? [_inspectorSection];
            var visible = controls.Where(c => c.IsEffectivelyVisible && c.Bounds.Width > 0 && c.TranslatePoint(default, this).HasValue).ToArray();
            if (visible.Length == 0) continue;
            var first = visible[0];
            var last = visible[^1];
            var start = first.TranslatePoint(default, this)!.Value;
            var end = last.TranslatePoint(default, this)!.Value;
            var before = (i, new Point(start.X - (items[i]?.Grip.IsVisible == true ? 16 : 0), start.Y + first.Bounds.Height / 2), first.Bounds.Height);
            var after = (i + 1, new Point(end.X + last.Bounds.Width, end.Y + last.Bounds.Height / 2), last.Bounds.Height);
            // The Inspector can be very wide: anywhere over it picks its nearer side, not a closer edge in another row
            if (items[i] is null && new Rect(start, first.Bounds.Size).Contains(point))
                return point.X < start.X + first.Bounds.Width / 2 ? before : after;
            slots.Add(before);
            slots.Add(after);
        }
        return slots.Count == 0 ? null : slots.MinBy(s => Math.Pow(s.Point.X - point.X, 2) + Math.Pow(s.Point.Y - point.Y, 2));
    }

    void OnToolbarGroupPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.Pointer != _toolbarGroupPointer) return;
        var point = e.GetPosition(this);
        var moved = Math.Abs(point.X - _toolbarGroupDragStart.X) >= 6 || Math.Abs(point.Y - _toolbarGroupDragStart.Y) >= 6;
        var slot = moved ? ToolbarGroupSlot(point) : null;
        if (slot is not { } target || this.TranslatePoint(target.Point, _toolbarGripOverlay) is not { } at)
        {
            _toolbarGroupMarker.IsVisible = false;
            return;
        }
        Canvas.SetLeft(_toolbarGroupMarker, at.X - 2);
        Canvas.SetTop(_toolbarGroupMarker, at.Y - target.Height / 2);
        _toolbarGroupMarker.Height = target.Height;
        _toolbarGroupMarker.IsVisible = true;
        e.Handled = true;
    }

    void OnToolbarGroupPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _toolbarGroupPointer) return;
        var point = e.GetPosition(this);
        var moved = Math.Abs(point.X - _toolbarGroupDragStart.X) >= 6 || Math.Abs(point.Y - _toolbarGroupDragStart.Y) >= 6;
        var slot = moved ? ToolbarGroupSlot(point) : null;
        var group = _draggedToolbarGroup;
        CancelToolbarGroupDrag();
        if (slot is { } target && group is not null && _toolbarGroupsVm is { } vm)
        {
            var items = ToolbarSlotItems();
            var from = items.IndexOf(group);
            var index = Math.Clamp(target.Index - (from < target.Index ? 1 : 0), 0, items.Count - 1);
            if (from != index)
            {
                items.RemoveAt(from);
                items.Insert(index, group);
                var sections = items.OfType<ToolbarGroup>().ToList();
                var boundary = items.IndexOf(null);
                vm.Shell.ToolbarGroupOrder = sections.Select(g => g.Id).ToArray();
                if (boundary >= 0) vm.InspectorToolbarPosition = ToolbarBoundary(sections, boundary);
            }
        }
        e.Handled = true;
    }

    void CancelToolbarGroupDrag()
    {
        var pointer = _toolbarGroupPointer;
        _toolbarGroupPointer = null;
        _draggedToolbarGroup = null;
        _toolbarGroupMarker.IsVisible = false;
        pointer?.Capture(null);
    }
}
