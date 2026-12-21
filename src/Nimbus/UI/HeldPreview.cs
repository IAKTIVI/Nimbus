using System.Windows;
using System.Windows.Media;

namespace Nimbus.UI;

/// <summary>A page with a preview at the top that folds in to a strip and stays in view while the settings it shows scroll by.</summary>
internal interface IPreviewPage
{
    /// <summary>Called on every scroll. Returns whether the preview is held at the top right now.</summary>
    bool HoldPreview(double offset, double viewport);
}

internal static class HeldPreview
{
    private const double FoldedShare = 0.56; // of the full height: the whole music card still fits
    private const double Gap = 12;

    /// <param name="space">Keeps its full height, so the rows below scroll normally while the picture folds in.</param>
    /// <param name="picture">What's inside it: as tall as there's room for, but never less than the strip.</param>
    /// <param name="furthest">How far the rows can scroll before the preview scrolls away with them.</param>
    /// <returns>The preview's full height, how far it's folded in (0 to 1), and whether it's held at the top right now.</returns>
    public static (double FullHeight, double Folded, bool Held) Hold(FrameworkElement space, FrameworkElement picture, FrameworkElement rows, double furthest, double offset, double viewport)
    {
        double full = Math.Clamp(viewport * 0.55, 170, 320);
        double height = Math.Max(full - offset, full * FoldedShare);
        double shift = Math.Min(offset, Math.Max(0, furthest));
        space.Height = full;
        picture.Height = height;
        space.RenderTransform = new TranslateTransform(0, shift);

        // Rows that have scrolled up end a little below the picture instead of showing through its round corners
        double cut = shift - (full - height) + Gap - space.Margin.Bottom;
        rows.Clip = offset > 0 && cut > 0 ? new RectangleGeometry(new Rect(-20, cut, rows.ActualWidth + 40, rows.ActualHeight + 100)) : null;
        return (full, (full - height) / (full * (1 - FoldedShare)), offset <= furthest);
    }
}
