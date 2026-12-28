// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia.Controls;
using Grt.App.ViewModels;

namespace Grt.App.Views;

/// <summary>OBT ▸ Auto Fit…: modal over the OBT window, opened by Dialogs.ShowObtAutoFitAsync. The view model's
/// three steps swap in place; closing stops a running check or fit and changes nothing.</summary>
public partial class ObtAutoFitWindow : Window
{
    public ObtAutoFitWindow()
    {
        InitializeComponent();
        DialogFrame.CloseOnly(this);
        CanResize = true;
        Closing += (_, _) => (DataContext as ObtAutoFitViewModel)?.Cancel();
        Middle.SizeChanged += (_, _) => ShareTheMiddle();
        Head.SizeChanged += (_, _) => ShareTheMiddle();
    }

    const double ChartMin = 200, TableMin = 56;

    /// <summary>The chart, the table header and the table share what the step's text leaves in the middle. With a
    /// long result (a caution, several changes) on a small window there was less room than the chart's least height
    /// plus the table, and the table was drawn over the chart. The table now gives way first (down to about two rows,
    /// then it scrolls), and only then the chart shrinks, so neither is ever drawn over the other.</summary>
    void ShareTheMiddle()
    {
        double room = Middle.Bounds.Height - Head.Bounds.Height - Head.Margin.Top - Head.Margin.Bottom;
        if (room <= 0) return;
        double table = Math.Max(Math.Min(TableMin, room), room - ChartMin);
        RowBox.MaxHeight = table;
        Chart.MinHeight = Math.Clamp(room - table, 0, ChartMin);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is ObtAutoFitViewModel vm) vm.CloseRequested += (_, _) => Close();
    }
}
