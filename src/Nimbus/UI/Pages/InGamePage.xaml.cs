using System.Windows.Controls;

namespace Nimbus.UI.Pages;

/// <summary>Everything that happens while you play, with a preview of what shows up over the game.</summary>
public partial class InGamePage : UserControl, IPage, IPreviewPage
{
    public InGamePage()
    {
        InitializeComponent();
        Widgets.Changed += () => RefreshPreview();
        Widgets.MenuChanged += () => RefreshPreview(menuOpen: true);
        Integrations.Changed += () => RefreshPreview(menuOpen: false);
        RefreshPreview();
    }

    public void OnShown()
    {
        Widgets.OnShown();
        Integrations.OnShown();
        RefreshPreview();
    }

    /// <summary>Held until the server location row, the last one it shows, is about to scroll away.</summary>
    bool IPreviewPage.HoldPreview(double offset, double viewport)
    {
        (Preview.FullHeight, _, bool held) = HeldPreview.Hold(PreviewSpace, Preview, Rows, Widgets.ActualHeight + 30, offset, viewport);
        return held;
    }

    /// <param name="menuOpen">Switches the preview to the view where the clicked setting shows; null keeps the current one.</param>
    private void RefreshPreview(bool? menuOpen = null)
    {
        Preview.Show(Widgets.Current, App.Settings.Integrations.ServerLocation);
        if (menuOpen is { } open)
            Preview.MenuOpen = open;
    }
}
