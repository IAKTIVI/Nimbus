using System.Windows;
using System.Windows.Media;

namespace Nimbus.UI;

/// <summary>A page with a preview at the top that stays in view while the settings it shows scroll by.</summary>
internal interface IPreviewPage
{
    /// <summary>Called on every scroll. Returns whether the preview is held at the top right now.</summary>
    bool HoldPreview(double offset, double viewport);
}

internal static class HeldPreview
{
    /// <param name="furthest">How far the rows can scroll before the preview scrolls away with them.</param>
    public static bool Hold(FrameworkElement preview, FrameworkElement rows, double furthest, double offset, double viewport)
    {
        preview.Height = Math.Clamp(viewport * 0.55, 170, 320);
        furthest = Math.Max(0, furthest);
        double shift = Math.Min(offset, furthest);
        preview.RenderTransform = new TranslateTransform(0, shift);
        // The rows end a little below the picture instead of touching it or showing through its round corners
        double cut = shift + Math.Min(shift, Math.Max(0, 12 - preview.Margin.Bottom));
        rows.Clip = shift > 0 ? new RectangleGeometry(new Rect(-20, cut, rows.ActualWidth + 40, rows.ActualHeight + 100)) : null;
        return offset <= furthest;
    }
}
