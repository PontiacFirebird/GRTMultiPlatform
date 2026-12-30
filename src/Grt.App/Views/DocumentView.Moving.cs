// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Grt.App.ViewModels;
using Grt.Core;

namespace Grt.App.Views;

public partial class DocumentView
{
    public static readonly StyledProperty<bool> MoveWindowsProperty =
        AvaloniaProperty.Register<DocumentView, bool>(nameof(MoveWindows));

    public bool MoveWindows
    {
        get => GetValue(MoveWindowsProperty);
        set => SetValue(MoveWindowsProperty, value);
    }

    sealed record Pane(char Id, Panels Flag, Control Control, string Label);
    sealed record CustomColumn(string Panels, Grid Grid, char[] Visible);
    Pane[] _movablePanes = [];
    readonly Dictionary<char, Border> _handles = new();
    readonly List<CustomColumn> _customColumns = [];
    Grid? _customGrid;
    Border? _dropMarker;
    char? _dragging;
    IPointer? _dragPointer;
    Point _dragStart;
    (char Target, PaneArrangement.Side Side)? _drop;

    void InitializeMoving()
    {
        _movablePanes =
        [
            new(PaneArrangement.Compact, Panels.Compact, CompactGrid, "Panel_Compact"),
            new(PaneArrangement.Caliber, Panels.Caliber, LeftGrid, "Panel_Caliber"),
            new(PaneArrangement.Drawing, Panels.Drawing, DrawingPane, "Panel_CartridgeDrawing"),
            new(PaneArrangement.Projectile, Panels.Projectile, ProjectileGrid, "Panel_Projectile"),
            new(PaneArrangement.Propellant, Panels.Propellant, PropellantGrid, "Panel_Propellant"),
            new(PaneArrangement.Results, Panels.Results, ResultsColumn, "Panel_ResultsDiagram"),
        ];
        _dropMarker = new Border { IsVisible = false, Opacity = 0.45, IsHitTestVisible = false };
        _dropMarker[!Border.BackgroundProperty] = new DynamicResourceExtension("GrtAccent");
        MoveOverlay.Children.Add(_dropMarker);
        foreach (var pane in _movablePanes)
        {
            var label = new TextBlock { Text = Strings.Plain(pane.Label), Margin = new Thickness(8, 2), VerticalAlignment = VerticalAlignment.Center };
            label[!TextBlock.ForegroundProperty] = new DynamicResourceExtension("GrtText");
            var handle = new Border { Name = "MoveHandle" + pane.Id, Child = label, Height = 25, Cursor = new Cursor(StandardCursorType.SizeAll) };
            handle[!Border.BackgroundProperty] = new DynamicResourceExtension("GrtSelectedBg");
            ToolTip.SetTip(handle, Strings.Get("MoveWindows_Tip"));
            AutomationProperties.SetName(handle, Strings.Plain(pane.Label));
            handle.PointerPressed += OnMovePressed;
            handle.PointerMoved += OnMovePointer;
            handle.PointerReleased += OnMoveReleased;
            handle.PointerCaptureLost += OnMoveCaptureLost;
            _handles.Add(pane.Id, handle);
            MoveOverlay.Children.Add(handle);
        }
        var inspectorHandle = new Border
        {
            Name = "MoveHandleI", Height = 25, Cursor = new Cursor(StandardCursorType.SizeAll),
            Child = new TextBlock { Text = Strings.Plain("Cmd_Inspector"), Margin = new Thickness(8, 2), VerticalAlignment = VerticalAlignment.Center },
        };
        inspectorHandle[!Border.BackgroundProperty] = new DynamicResourceExtension("GrtSelectedBg");
        ToolTip.SetTip(inspectorHandle, Strings.Get("InspectorMove_Tip"));
        AutomationProperties.SetName(inspectorHandle, Strings.Plain("Cmd_Inspector"));
        inspectorHandle.PointerPressed += OnMovePressed;
        inspectorHandle.PointerMoved += OnMovePointer;
        inspectorHandle.PointerReleased += OnMoveReleased;
        inspectorHandle.PointerCaptureLost += OnMoveCaptureLost;
        _handles.Add('I', inspectorHandle);
        MoveOverlay.Children.Add(inspectorHandle);
        MoveOverlay.IsVisible = MoveWindows;
        LayoutUpdated += (_, _) => PositionHandles();
    }

    internal Control InspectorControl => InfoBar;
    internal Control InspectorReturnDropTarget => InspectorReturnTarget;

    internal void ReturnInspector()
    {
        if (InfoBar.Parent is Panel parent) parent.Children.Remove(InfoBar);
        InfoBar.ClearValue(DataContextProperty);
        InfoBar.ClearValue(WidthProperty);
        DocumentBody.Children.Insert(1, InfoBar);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MoveWindowsProperty && MoveOverlay is not null)
        {
            MoveOverlay.IsVisible = MoveWindows;
            if (!MoveWindows) CancelMove();
            PositionHandles();
        }
    }

    Rect? VisiblePaneBounds(Pane pane)
    {
        if (!pane.Control.IsEffectivelyVisible || pane.Control.TranslatePoint(default, MoveOverlay) is not { } origin) return null;
        var rect = new Rect(origin, pane.Control.Bounds.Size);
        if (pane.Control.Parent != DocumentBody)
        {
            if (PanelScroll.TranslatePoint(default, MoveOverlay) is not { } scrollOrigin) return null;
            var viewport = new Rect(scrollOrigin, PanelScroll.Viewport);
            rect = rect.Intersect(viewport);
        }
        return rect.Width > 0 && rect.Height > 0 ? rect : null;
    }

    void PositionHandles()
    {
        if (!MoveWindows || !IsEffectivelyVisible) return;
        foreach (var pane in _movablePanes)
        {
            var handle = _handles[pane.Id];
            var rect = VisiblePaneBounds(pane);
            handle.IsVisible = rect.HasValue;
            if (rect is not { } bounds) continue;
            Canvas.SetLeft(handle, bounds.X);
            Canvas.SetTop(handle, bounds.Y);
            handle.Width = bounds.Width;
        }
        var inspector = _handles['I'];
        var origin = InfoBar.TranslatePoint(default, MoveOverlay);
        inspector.IsVisible = InfoBar.Parent == DocumentBody && InfoBar.IsEffectivelyVisible && origin.HasValue;
        if (inspector.IsVisible && origin is { } at)
        {
            Canvas.SetLeft(inspector, at.X);
            Canvas.SetTop(inspector, at.Y);
            inspector.Width = InfoBar.Bounds.Width;
        }
    }

    void OnMovePressed(object? sender, PointerPressedEventArgs e)
    {
        if (!MoveWindows || sender is not Border handle || !e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed) return;
        _dragging = _handles.Single(p => p.Value == handle).Key;
        _dragStart = e.GetPosition(MoveOverlay);
        _drop = null;
        _dragPointer = e.Pointer;
        e.Pointer.Capture(handle);
        e.Handled = true;
    }

    void OnMovePointer(object? sender, PointerEventArgs e)
    {
        if (_dragging is not { } moving) return;
        if (moving == 'I')
        {
            if (TopLevel.GetTopLevel(this) is MainWindow main) main.PreviewInspectorDrop(e.GetPosition(main));
            return;
        }
        var point = e.GetPosition(MoveOverlay);
        if (Math.Abs(point.X - _dragStart.X) < 6 && Math.Abs(point.Y - _dragStart.Y) < 6) { ShowDrop(null); return; }
        foreach (var pane in _movablePanes)
        {
            if (pane.Id == moving || VisiblePaneBounds(pane) is not { } rect || !rect.Contains(point)) continue;
            var x = (point.X - rect.X) / rect.Width;
            var y = (point.Y - rect.Y) / rect.Height;
            var nearest = new[] { x, 1 - x, y, 1 - y };
            var edge = Array.IndexOf(nearest, nearest.Min());
            var side = edge switch { 0 => PaneArrangement.Side.Left, 1 => PaneArrangement.Side.Right, 2 => PaneArrangement.Side.Above, _ => PaneArrangement.Side.Below };
            var highlight = side switch
            {
                PaneArrangement.Side.Left => new Rect(rect.X, rect.Y, rect.Width / 2, rect.Height),
                PaneArrangement.Side.Right => new Rect(rect.Center.X, rect.Y, rect.Width / 2, rect.Height),
                PaneArrangement.Side.Above => new Rect(rect.X, rect.Y, rect.Width, rect.Height / 2),
                _ => new Rect(rect.X, rect.Center.Y, rect.Width, rect.Height / 2),
            };
            _drop = (pane.Id, side);
            ShowDrop(highlight);
            e.Handled = true;
            return;
        }
        ShowDrop(null);
    }

    void ShowDrop(Rect? rect)
    {
        if (_dropMarker is null) return;
        _dropMarker.IsVisible = rect.HasValue;
        if (rect is not { } r) { _drop = null; return; }
        Canvas.SetLeft(_dropMarker, r.X);
        Canvas.SetTop(_dropMarker, r.Y);
        _dropMarker.Width = r.Width;
        _dropMarker.Height = r.Height;
    }

    void OnMoveReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragging is not { } moving) return;
        if (moving == 'I')
        {
            var main = TopLevel.GetTopLevel(this) as MainWindow;
            var point = main is null ? default : e.GetPosition(main);
            CancelMove();
            main?.DropInspector(point);
            e.Handled = true;
            return;
        }
        OnMovePointer(sender, e);
        var drop = _drop;
        CancelMove();
        if (drop is { } destination && _vm is { } tab && TopLevel.GetTopLevel(this)?.DataContext is MainWindowViewModel window)
        {
            var sizes = tab.Splits;
            var arrangement = sizes.Arrangement ?? PaneArrangement.Default(sizes.ResultsAt);
            var moved = PaneArrangement.Move(arrangement, moving, destination.Target, destination.Side);
            if (moved != arrangement)
            {
                window.CommitPendingEdit?.Invoke();
                window.KeepSplits(sizes with { Arrangement = moved });
            }
        }
        e.Handled = true;
    }

    void OnMoveCaptureLost(object? sender, PointerCaptureLostEventArgs e) => CancelMove();

    void OnMoveKey(object? sender, KeyEventArgs e)
    {
        if (_dragging is null || e.Key != Key.Escape) return;
        CancelMove();
        e.Handled = true;
    }

    void CancelMove()
    {
        if (_dragging == 'I' && TopLevel.GetTopLevel(this) is MainWindow main) main.ClearInspectorDrop();
        _dragging = null;
        ShowDrop(null);
        var pointer = _dragPointer;
        _dragPointer = null;
        pointer?.Capture(null);
    }

    void RestoreOriginalPanels()
    {
        if (_customGrid is null) return;
        foreach (var pane in _movablePanes)
            if (pane.Control.Parent is Panel parent) parent.Children.Remove(pane.Control);
        PanelGrid.Children.Remove(_customGrid);
        _customGrid = null;
        _customColumns.Clear();
        Grid.SetRow(CompactGrid, 0); Grid.SetColumn(CompactGrid, 0); PanelGrid.Children.Add(CompactGrid);
        Grid.SetRow(LeftGrid, 0); Grid.SetColumn(LeftGrid, 0); LeftColumn.Children.Add(LeftGrid);
        Grid.SetRow(DrawingPane, 2); Grid.SetColumn(DrawingPane, 0); LeftColumn.Children.Add(DrawingPane);
        Grid.SetRow(ProjectileGrid, 0); Grid.SetColumn(ProjectileGrid, 0); MiddleColumn.Children.Add(ProjectileGrid);
        Grid.SetRow(PropellantGrid, 2); Grid.SetColumn(PropellantGrid, 0); MiddleColumn.Children.Add(PropellantGrid);
        Grid.SetRow(ResultsColumn, 0); Grid.SetColumn(ResultsColumn, 0); PanelGrid.Children.Add(ResultsColumn);
    }

    void ApplyCustomPanels(Panels shown, PaneSplits sizes, string arrangement, double gui)
    {
        foreach (var pane in _movablePanes)
        {
            if (pane.Control.Parent is Panel parent) parent.Children.Remove(pane.Control);
            pane.Control.IsVisible = shown.HasFlag(pane.Flag);
        }
        LeftColumn.IsVisible = MiddleColumn.IsVisible = Split1.IsVisible = Split2.IsVisible = Split3.IsVisible = false;
        PanelGrid.ColumnDefinitions = new ColumnDefinitions("*");
        var grid = _customGrid = new Grid { Name = "CustomPanelGrid" };
        void FirstLayout(object? sender, EventArgs e)
        {
            grid.LayoutUpdated -= FirstLayout;
            grid.InvalidateMeasure();
        }
        grid.LayoutUpdated += FirstLayout;
        PanelGrid.Children.Add(grid);
        foreach (var column in arrangement.Split('|'))
        {
            var visible = column.Where(id => shown.HasFlag(PaneFor(id).Flag)).ToArray();
            if (visible.Length == 0) continue;
            if (grid.ColumnDefinitions.Count > 0)
            {
                var split = NewSplitter(false);
                Grid.SetColumn(split, grid.ColumnDefinitions.Count);
                grid.ColumnDefinitions.Add(new ColumnDefinition(Gutter, GridUnitType.Pixel));
                grid.Children.Add(split);
            }
            var columnGrid = new Grid();
            Grid.SetColumn(columnGrid, grid.ColumnDefinitions.Count);
            var width = visible.Select(id => Weight(sizes.PanelWidths, id, DefaultWidth(sizes, id))).Max();
            grid.ColumnDefinitions.Add(new ColumnDefinition(width, GridUnitType.Star)
                { MinWidth = (visible.Contains(PaneArrangement.Results) ? 420 : 240) * gui });
            grid.Children.Add(columnGrid);
            _customColumns.Add(new CustomColumn(column, columnGrid, visible));
            foreach (var id in visible)
            {
                if (columnGrid.RowDefinitions.Count > 0)
                {
                    var split = NewSplitter(true);
                    Grid.SetRow(split, columnGrid.RowDefinitions.Count);
                    columnGrid.RowDefinitions.Add(new RowDefinition(Gutter, GridUnitType.Pixel));
                    columnGrid.Children.Add(split);
                }
                var pane = PaneFor(id).Control;
                Grid.SetColumn(pane, 0);
                Grid.SetRow(pane, columnGrid.RowDefinitions.Count);
                columnGrid.RowDefinitions.Add(new RowDefinition(Weight(sizes.PanelHeights, id, DefaultHeight(sizes, id)), GridUnitType.Star));
                columnGrid.Children.Add(pane);
            }
        }
        _panelsMinWidth = grid.ColumnDefinitions.Sum(c => c.Width.IsAbsolute ? c.Width.Value : c.MinWidth);
        FitPanels();
    }

    Pane PaneFor(char id) => _movablePanes.Single(p => p.Id == id);

    static double Weight(IReadOnlyDictionary<string, double>? values, char id, double fallback) =>
        values is not null && values.TryGetValue(id.ToString(), out var value) && double.IsFinite(value) && value > 0 ? value : fallback;

    static double DefaultWidth(PaneSplits s, char id) => id switch
    {
        PaneArrangement.Compact => s.Compact,
        PaneArrangement.Caliber or PaneArrangement.Drawing => s.Left,
        PaneArrangement.Projectile or PaneArrangement.Propellant => s.Middle,
        _ => s.Results,
    };

    static double DefaultHeight(PaneSplits s, char id) => id switch
    {
        PaneArrangement.Caliber => s.LeftTop,
        PaneArrangement.Drawing => s.LeftBottom,
        PaneArrangement.Projectile => s.MiddleTop,
        PaneArrangement.Propellant => s.MiddleBottom,
        _ => 1,
    };

    static GridSplitter NewSplitter(bool row)
    {
        var splitter = new GridSplitter { ResizeDirection = row ? GridResizeDirection.Rows : GridResizeDirection.Columns };
        splitter[!GridSplitter.BackgroundProperty] = new DynamicResourceExtension("GrtWindowBg");
        return splitter;
    }

    void KeepCustomSizes(PaneSplits sizes)
    {
        if (TopLevel.GetTopLevel(this)?.DataContext is not MainWindowViewModel window) return;
        var widths = sizes.PanelWidths is null ? new Dictionary<string, double>() : new Dictionary<string, double>(sizes.PanelWidths);
        var heights = sizes.PanelHeights is null ? new Dictionary<string, double>() : new Dictionary<string, double>(sizes.PanelHeights);
        if (_customColumns.Count > 1 && _customColumns.Sum(c => c.Grid.Bounds.Width) > 0)
        {
            var old = _customColumns.Select(c => c.Visible.Select(id => Weight(sizes.PanelWidths, id, DefaultWidth(sizes, id))).Max()).ToArray();
            var updated = PaneSplits.Rescale(old, _customColumns.Select(c => c.Grid.Bounds.Width).ToArray());
            for (int i = 0; i < _customColumns.Count; i++)
                foreach (var id in _customColumns[i].Panels) widths[id.ToString()] = updated[i];
        }
        foreach (var column in _customColumns.Where(c => c.Visible.Length > 1))
        {
            var actual = column.Visible.Select(id => PaneFor(id).Control.Bounds.Height).ToArray();
            if (actual.Sum() <= 0) continue;
            var old = column.Visible.Select(id => Weight(sizes.PanelHeights, id, DefaultHeight(sizes, id))).ToArray();
            var updated = PaneSplits.Rescale(old, actual);
            for (int i = 0; i < column.Visible.Length; i++) heights[column.Visible[i].ToString()] = updated[i];
        }
        window.KeepSplits(sizes with { PanelWidths = widths, PanelHeights = heights });
    }
}
