// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

namespace Grt.App.ViewModels;

public sealed partial class AppShell
{
    string[] _toolbarGroupOrder = [];

    /// <summary>Toolbar section IDs in display order. An empty array restores the default order.</summary>
    public string[] ToolbarGroupOrder
    {
        get => (string[])_toolbarGroupOrder.Clone();
        set
        {
            var order = value ?? [];
            if (_toolbarGroupOrder.SequenceEqual(order)) return;
            _toolbarGroupOrder = (string[])order.Clone();
            OnPropertyChanged();
        }
    }
}
