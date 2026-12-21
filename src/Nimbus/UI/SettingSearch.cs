using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Nimbus.UI.Controls;

namespace Nimbus.UI;

/// <summary>One setting the search can jump to.</summary>
internal sealed record SettingHit(ListBoxItem Tab, SettingRow Row)
{
    public string Title => Row.Title ?? "";
}

/// <summary>Finds settings by reading the rows of the pages themselves, so new settings are searchable by default.</summary>
internal static class SettingSearch
{
    public const int MaxHits = 6;

    public static List<SettingHit> Find(IEnumerable<(ListBoxItem Tab, DependencyObject Page)> pages, string query)
    {
        query = query.Trim();
        if (query.Length == 0)
            return [];

        return pages
            .SelectMany(p => Rows(p.Page).Select(row => new SettingHit(p.Tab, row)))
            .Select(hit => (Hit: hit, Rank: Rank(hit.Row, query)))
            .Where(r => r.Rank > 0)
            .OrderByDescending(r => r.Rank)
            .Select(r => r.Hit)
            .Take(MaxHits)
            .ToList();
    }

    /// <summary>3: the title starts with it, 2: it's in the title, 1: it's in the description.</summary>
    private static int Rank(SettingRow row, string query) =>
        row.Title is not { Length: > 0 } title ? 0
        : title.StartsWith(query, StringComparison.CurrentCultureIgnoreCase) ? 3
        : title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ? 2
        : row.Description?.Contains(query, StringComparison.CurrentCultureIgnoreCase) == true ? 1
        : 0;

    private static IEnumerable<SettingRow> Rows(DependencyObject parent)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            if (child is UIElement { Visibility: not Visibility.Visible })
                continue;
            if (child is SettingRow row)
                yield return row;
            foreach (var inner in Rows(child))
                yield return inner;
        }
    }

    /// <summary>Opens the folds around the row, scrolls to it and lights it up for a moment.</summary>
    public static void Reveal(SettingRow row)
    {
        for (var parent = LogicalTreeHelper.GetParent(row); parent is not null; parent = LogicalTreeHelper.GetParent(parent))
        {
            if (parent is Expander fold)
                fold.IsExpanded = true;
        }

        // Once the page and the folds have their layout
        row.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            row.BringIntoView(new Rect(0, -120, row.ActualWidth, row.ActualHeight + 240));
            row.SetResourceReference(Control.BackgroundProperty, "AccentSoftBrush");
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                row.ClearValue(Control.BackgroundProperty);
            };
            timer.Start();
        });
    }
}
