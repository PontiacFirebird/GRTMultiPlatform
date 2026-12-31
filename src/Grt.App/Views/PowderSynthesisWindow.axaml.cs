// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Grt.App.ViewModels;

namespace Grt.App.Views;

/// <summary>GRT's PropellantSynthesisWin: modeless, one per call (GRT opens a new one each time), on the load tab
/// chosen when it opened. It can be resized and maximized (GRT's has a fixed size). Closing cancels a running
/// search.</summary>
public partial class PowderSynthesisWindow : Window
{
    public PowderSynthesisWindow()
    {
        InitializeComponent();
        Closing += (_, _) => Vm?.Cancel();
        Closed += (_, _) => Vm?.Closed();
        // nothing can be used without an inventory: start where it is filled
        DataContextChanged += (_, _) =>
        {
            if (Vm is not { } vm) return;
            if (vm.Inventory.IsEmpty) Tabs.SelectedItem = InventoryTab;
            // a synthesis that starts (not one refused, e.g. for a missing target) shows its results as they come
            vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.Busy) && vm.Busy) Tabs.SelectedItem = ResultsTab; };
        };
    }

    void OnClose(object? sender, RoutedEventArgs e) => Close();

    PowderSynthesisViewModel? Vm => DataContext as PowderSynthesisViewModel;

    static List<PowderItem> Selected(ListBox list) =>
        (list.SelectedItems ?? Array.Empty<object>()).Cast<object>().Select(i => i as PowderItem ?? ((PowderChoice)i).Item).ToList();

    void Add() => _ = Vm?.Inventory.AddAsync(Selected(AllList));
    void Remove(ListBox from) => _ = Vm?.Inventory.RemoveAsync(Selected(from));

    void OnAddToInventory(object? sender, RoutedEventArgs e) => Add();
    void OnRemoveFromInventory(object? sender, RoutedEventArgs e) => Remove(InventoryList);
    void OnRemoveMine(object? sender, RoutedEventArgs e) => Remove(MyList);

    /// <summary>A double click on a powder adds it, as the Add button (not one on the scroll bar).</summary>
    void OnAllDoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) != null) Add();
    }

    /// <summary>Del takes the selected powders off the inventory.</summary>
    void OnInventoryKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || sender is not ListBox list) return;
        Remove(list);
        e.Handled = true;
    }
}
