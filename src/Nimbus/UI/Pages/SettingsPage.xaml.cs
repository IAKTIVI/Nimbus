using System.Windows;
using System.Windows.Controls;

namespace Nimbus.UI.Pages;

/// <summary>Nimbus itself: look, launching, clean-up, updates and the rarely needed options.</summary>
public partial class SettingsPage : UserControl, IPage
{
    public SettingsPage() => InitializeComponent();

    public void OnShown()
    {
        Appearance.OnShown();
        if (CleanupFold.IsExpanded)
            Cleanup.OnShown();
    }

    /// <summary>Folder sizes are only measured once someone looks: the asset cache can be thousands of files.</summary>
    private void Cleanup_Expanded(object sender, RoutedEventArgs e) => Cleanup.OnShown();
}
