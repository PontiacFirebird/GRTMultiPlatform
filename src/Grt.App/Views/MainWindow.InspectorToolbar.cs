// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Grt.App.ViewModels;

namespace Grt.App.Views;

public partial class MainWindow
{
    readonly StackPanel _inspectorSection = new() { Name = "InspectorToolbarSection", Orientation = Orientation.Horizontal, Width = AppShell.DefaultInspectorToolbarWidth };
    readonly Border _inspectorToolbarHandle = new() { Name = "InspectorToolbarHandle", Width = 18, Cursor = new Cursor(StandardCursorType.SizeAll) };
    readonly Border _inspectorResizeGrip = new() { Name = "InspectorResizeGrip", Width = 10, Cursor = new Cursor(StandardCursorType.SizeWestEast), Background = Avalonia.Media.Brushes.Transparent };
    readonly Separator _inspectorSeparatorBefore = new() { Name = "InspectorSeparatorBefore" };
    readonly Separator _inspectorSeparatorAfter = new() { Name = "InspectorSeparatorAfter" };
    DocumentView? _toolbarInspectorView;
    IPointer? _inspectorPointer, _inspectorResizePointer;
    Point _inspectorDragStart;
    double _resizeStartX, _resizeStartWidth, _resizePreviousWidth;

    void InitializeInspectorToolbar()
    {
        _inspectorToolbarHandle.Child = new TextBlock { Text = "⋮⋮", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        _inspectorToolbarHandle[!Border.BackgroundProperty] = new DynamicResourceExtension("GrtSelectedBg");
        AutomationProperties.SetName(_inspectorToolbarHandle, Strings.Plain("Cmd_Inspector"));
        ToolTip.SetTip(_inspectorToolbarHandle, Strings.Get("InspectorMove_Tip"));
        _inspectorToolbarHandle.PointerPressed += (_, e) =>
        {
            if (DataContext is not MainWindowViewModel { MoveWindows: true } || !e.GetCurrentPoint(_inspectorToolbarHandle).Properties.IsLeftButtonPressed) return;
            _inspectorPointer = e.Pointer;
            _inspectorDragStart = e.GetPosition(this);
            if (_toolbarInspectorView is { } view) view.InspectorReturnDropTarget.IsVisible = true;
            e.Pointer.Capture(_inspectorToolbarHandle);
            e.Handled = true;
        };
        _inspectorToolbarHandle.PointerMoved += (_, e) =>
        {
            if (_inspectorPointer is not null) PreviewInspectorDrop(e.GetPosition(this));
        };
        _inspectorToolbarHandle.PointerReleased += (_, e) =>
        {
            if (_inspectorPointer is null) return;
            var point = e.GetPosition(this);
            var moved = Math.Abs(point.X - _inspectorDragStart.X) >= 6 || Math.Abs(point.Y - _inspectorDragStart.Y) >= 6;
            var returnToDocument = IsInspectorReturnTarget(point);
            CancelInspectorDrag();
            if (moved && returnToDocument && DataContext is MainWindowViewModel vm) vm.InspectorToolbarPosition = null;
            else if (moved) DropInspector(point);
            e.Handled = true;
        };
        _inspectorToolbarHandle.PointerCaptureLost += (_, _) =>
        {
            _inspectorPointer = null;
            HideInspectorReturnTarget();
            ClearInspectorDrop();
        };
        _inspectorResizeGrip.Child = new Border { Width = 2, Background = Avalonia.Media.Brushes.Gray, VerticalAlignment = VerticalAlignment.Stretch, Margin = new Thickness(0, 4) };
        AutomationProperties.SetName(_inspectorResizeGrip, Strings.Get("InspectorResize_Tip"));
        ToolTip.SetTip(_inspectorResizeGrip, Strings.Get("InspectorResize_Tip"));
        _inspectorResizeGrip.PointerPressed += (_, e) =>
        {
            if (DataContext is not MainWindowViewModel { MoveWindows: true } vm || !e.GetCurrentPoint(_inspectorResizeGrip).Properties.IsLeftButtonPressed) return;
            _inspectorResizePointer = e.Pointer;
            _resizeStartX = e.GetPosition(this).X;
            _resizeStartWidth = _inspectorSection.Bounds.Width;
            _resizePreviousWidth = vm.InspectorToolbarWidth;
            e.Pointer.Capture(_inspectorResizeGrip);
            e.Handled = true;
        };
        _inspectorResizeGrip.PointerMoved += (_, e) =>
        {
            if (_inspectorResizePointer is null || DataContext is not MainWindowViewModel vm) return;
            var x = e.GetPosition(this).X;
            var max = Math.Max(AppShell.MinInspectorToolbarWidth, ToolbarArea.Bounds.Width);
            var right = ToolbarArea.TranslatePoint(default, this)?.X + ToolbarArea.Bounds.Width;
            var requested = right is { } edge && x >= edge - 8 ? max : _resizeStartWidth + x - _resizeStartX;
            vm.InspectorToolbarWidth = Math.Clamp(requested, AppShell.MinInspectorToolbarWidth, max);
            e.Handled = true;
        };
        _inspectorResizeGrip.PointerReleased += (_, e) =>
        {
            if (_inspectorResizePointer is null) return;
            CancelInspectorResize();
            e.Handled = true;
        };
        _inspectorResizeGrip.PointerCaptureLost += (_, _) => _inspectorResizePointer = null;
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            if (_inspectorPointer is not null) CancelInspectorDrag();
            else if (_inspectorResizePointer is not null)
            {
                if (DataContext is MainWindowViewModel vm) vm.InspectorToolbarWidth = _resizePreviousWidth;
                CancelInspectorResize();
            }
            else return;
            e.Handled = true;
        };
        _inspectorSection.Children.Add(_inspectorToolbarHandle);
        _inspectorSection.Children.Add(_inspectorResizeGrip);
        Documents.SelectedViewChanged += RefreshInspectorToolbar;
        ToolbarArea.SizeChanged += (_, _) => UpdateInspectorWidth();
    }

    void CancelInspectorDrag()
    {
        var pointer = _inspectorPointer;
        _inspectorPointer = null;
        HideInspectorReturnTarget();
        ClearInspectorDrop();
        pointer?.Capture(null);
    }

    void HideInspectorReturnTarget()
    {
        if (_toolbarInspectorView is { } view) view.InspectorReturnDropTarget.IsVisible = false;
    }

    void CancelInspectorResize()
    {
        var pointer = _inspectorResizePointer;
        _inspectorResizePointer = null;
        pointer?.Capture(null);
    }

    bool IsInspectorReturnTarget(Point point) => _toolbarInspectorView?.InspectorReturnDropTarget is { IsVisible: true } target &&
        target.TranslatePoint(default, this) is { } origin && new Rect(origin, target.Bounds.Size).Contains(point);

    void InspectorToolbarChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.InspectorToolbarWidth)) UpdateInspectorWidth();
        else if (e.PropertyName is nameof(MainWindowViewModel.InspectorToolbarPosition) or nameof(MainWindowViewModel.Inspector) or nameof(MainWindowViewModel.MoveWindows))
            RefreshInspectorToolbar();
    }

    void UpdateInspectorWidth()
    {
        if (DataContext is not MainWindowViewModel vm) return;
        var room = ToolbarArea.Bounds.Width > 0 ? Math.Max(AppShell.MinInspectorToolbarWidth, ToolbarArea.Bounds.Width) : vm.InspectorToolbarWidth;
        var width = Math.Min(vm.InspectorToolbarWidth, room);
        _inspectorSection.Width = width;
        if (_toolbarInspectorView is { } view)
        {
            var inspector = view.InspectorControl;
            inspector.Width = Math.Max(0, width - (_inspectorResizeGrip.IsVisible ? _inspectorResizeGrip.Width : 0) -
                (_inspectorToolbarHandle.IsVisible ? _inspectorToolbarHandle.Width : 0) - inspector.Margin.Left - inspector.Margin.Right);
        }
    }

    void RefreshInspectorToolbar()
    {
        if (DataContext is not MainWindowViewModel vm) return;
        var selected = Documents.SelectedView;
        if (vm.InspectorToolbarPosition is null || selected != _toolbarInspectorView)
        {
            CancelInspectorDrag();
            CancelInspectorResize();
            if (_toolbarInspectorView is { } previous)
            {
                previous.ReturnInspector();
                _toolbarInspectorView = null;
            }
        }
        RemoveInspectorFromToolbar();
        if (vm.InspectorToolbarPosition is not { } position || selected is null)
        {
            CancelInspectorDrag();
            return;
        }
        if (_toolbarInspectorView is null)
        {
            var inspector = selected.InspectorControl;
            if (inspector.Parent is Panel parent) parent.Children.Remove(inspector);
            inspector.DataContext = selected.DataContext;
            _inspectorSection.Children.Insert(1, inspector);
            _toolbarInspectorView = selected;
        }
        _inspectorToolbarHandle.IsVisible = _inspectorResizeGrip.IsVisible = vm.MoveWindows;
        UpdateInspectorWidth();
        _inspectorSection.IsVisible = vm.Inspector;
        if (!vm.MoveWindows || !vm.Inspector)
        {
            CancelInspectorDrag();
            CancelInspectorResize();
        }
        InsertInspectorIntoToolbar(position, vm.Inspector);
    }

    void RemoveInspectorFromToolbar()
    {
        Toolbar.Children.Remove(_inspectorSeparatorBefore);
        Toolbar.Children.Remove(_inspectorSection);
        Toolbar.Children.Remove(_inspectorSeparatorAfter);
    }

    // The Inspector is a toolbar section of its own: a separator stands between it and each neighbouring section
    void InsertInspectorIntoToolbar(int position, bool shown)
    {
        var index = Math.Clamp(position, 0, Toolbar.Children.Count);
        var previous = Toolbar.Children.Take(index).LastOrDefault(c => c.IsVisible);
        var next = Toolbar.Children.Skip(index).FirstOrDefault(c => c.IsVisible);
        if (shown && previous is not (null or Separator)) Toolbar.Children.Insert(index++, _inspectorSeparatorBefore);
        Toolbar.Children.Insert(index++, _inspectorSection);
        if (shown && next is not (null or Separator)) Toolbar.Children.Insert(index, _inspectorSeparatorAfter);
    }

    (int Index, Point Point, double Height)? InspectorSlot(Point point)
    {
        if (DataContext is not MainWindowViewModel { MoveWindows: true } ||
            ToolbarArea.TranslatePoint(default, this) is not { } origin || !new Rect(origin, ToolbarArea.Bounds.Size).Contains(point)) return null;
        var children = Toolbar.Children
            .Where(c => c != _inspectorSection && c != _inspectorSeparatorBefore && c != _inspectorSeparatorAfter).ToArray();
        var slots = new List<(int Index, Point Point, double Height)>();
        (int Index, Point Point, double Height)? last = null;
        for (var i = 0; i < children.Length; i++)
        {
            var child = children[i];
            if (!child.IsEffectivelyVisible || child.TranslatePoint(default, this) is not { } at) continue;
            if (last is null) slots.Add((i, new Point(at.X, at.Y + child.Bounds.Height / 2), child.Bounds.Height));
            last = (i + 1, new Point(at.X + child.Bounds.Width, at.Y + child.Bounds.Height / 2), child.Bounds.Height);
            if (child is Separator) slots.Add(last.Value);
        }
        if (last is { } end) slots.Add(end);
        return slots.Count == 0 ? null : slots.MinBy(s => Math.Pow(s.Point.X - point.X, 2) + Math.Pow(s.Point.Y - point.Y, 2));
    }

    internal void PreviewInspectorDrop(Point point)
    {
        var slot = InspectorSlot(point);
        if (slot is not { } target || ToolbarArea.TranslatePoint(default, this) is not { } origin)
        {
            ClearInspectorDrop();
            return;
        }
        Canvas.SetLeft(InspectorDropMarker, target.Point.X - origin.X - InspectorDropMarker.Width / 2);
        Canvas.SetTop(InspectorDropMarker, target.Point.Y - origin.Y - target.Height / 2);
        InspectorDropMarker.Height = target.Height;
        InspectorDropMarker.IsVisible = true;
    }

    internal void ClearInspectorDrop() => InspectorDropMarker.IsVisible = false;

    internal void DropInspector(Point point)
    {
        if (DataContext is MainWindowViewModel vm && InspectorSlot(point) is { } target)
            vm.InspectorToolbarPosition = target.Index;
    }
}
