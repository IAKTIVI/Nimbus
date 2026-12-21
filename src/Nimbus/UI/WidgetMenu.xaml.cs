using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Nimbus.Core;

namespace Nimbus.UI;

/// <summary>
/// The in-game widget menu (Right Ctrl by default): switch widgets on and off, drag them, done.
/// It's used with the mouse only and never becomes the active window, so Roblox keeps the keyboard the whole time
/// (taking it away left keys like Shift stuck in Roblox, so you couldn't run afterwards).
/// </summary>
public partial class WidgetMenu : Window
{
    private static readonly Brush Dim = Frozen(new SolidColorBrush(Color.FromArgb(0x73, 0, 0, 0)));
    private static readonly Brush Clear = Frozen(new SolidColorBrush(Color.FromArgb(0x01, 0, 0, 0))); // still catches clicks

    private bool _wantSnow;

    /// <summary>A widget was switched on or off.</summary>
    internal event Action<WidgetKind, bool>? Toggled;

    internal event Action? ResetRequested;

    internal event Action? CloseRequested;

    internal WidgetMenu()
    {
        InitializeComponent();
        // It opens off screen and is then stretched over Roblox; the snow starts once it has that size.
        SizeChanged += (_, _) =>
        {
            if (_wantSnow && ActualWidth > 200)
                Snow.Start();
        };
        SourceInitialized += (_, _) =>
        {
            nint hwnd = Handle;
            SetWindowLongPtr(hwnd, GwlExStyle, GetWindowLongPtr(hwnd, GwlExStyle) | WsExNoActivate | WsExToolWindow);
            HwndSource.FromHwnd(hwnd)?.AddHook(NoActivate);
        };
        GlowStop.Color = Color.FromArgb(0x47, Accent.R, Accent.G, Accent.B);
    }

    private static Color Accent => Application.Current?.TryFindResource("AccentColor") is Color color ? color : Color.FromRgb(0x8B, 0x5C, 0xF6);

    /// <summary>Clicks never activate the menu (see the class summary).</summary>
    private static nint NoActivate(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WmMouseActivate)
        {
            handled = true;
            return MaNoActivate;
        }
        return 0;
    }

    internal void Fill(WidgetSettings widgets)
    {
        Root.Background = widgets.DimGame ? Dim : Clear;

        Toggles.Children.Clear();
        foreach (var kind in WidgetHost.Choices)
        {
            if (Toggles.Children.Count > 0)
                Toggles.Children.Add(new Border { Style = (Style)FindResource("MenuSeparator") });

            var toggle = new CheckBox { Style = (Style)FindResource("Switch"), IsChecked = widgets.Shown.Contains(kind), Focusable = false, VerticalAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(toggle, Loc.T("Widgets." + kind));
            toggle.Click += (_, _) => Toggled?.Invoke(kind, toggle.IsChecked == true);

            // The whole row switches it, like the settings rows
            var row = new DockPanel { Margin = new Thickness(18, 10, 16, 10), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            DockPanel.SetDock(toggle, Dock.Right);
            row.Children.Add(toggle);
            row.Children.Add(new TextBlock { Text = Loc.T("Widgets." + kind), FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center });
            row.MouseLeftButtonUp += (_, e) =>
            {
                if (e.OriginalSource is DependencyObject source && IsInside(source, toggle))
                    return;
                toggle.IsChecked = toggle.IsChecked != true;
                Toggled?.Invoke(kind, toggle.IsChecked == true);
            };
            Toggles.Children.Add(row);
        }

        _wantSnow = widgets.Snow;
    }

    internal nint Handle => new System.Windows.Interop.WindowInteropHelper(this).Handle;

    private void Reset_Click(object sender, RoutedEventArgs e) => ResetRequested?.Invoke();

    private void Done_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();

    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => CloseRequested?.Invoke();

    /// <summary>Clicks on the list itself don't count as "outside".</summary>
    private void Panel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

    private static bool IsInside(DependencyObject element, DependencyObject container)
    {
        for (var current = element; current is not null; current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
        {
            if (current == container)
                return true;
        }
        return false;
    }

    protected override void OnClosed(EventArgs e)
    {
        Snow.Stop();
        base.OnClosed(e);
    }

    /// <summary>Freezes the flakes while the music card is dragged, and lets them fall again.</summary>
    internal void PauseSnow(bool pause) => Snow.Pause(pause);

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }

    // ---------- Win32 ----------

    private const int GwlExStyle = -20;
    private const nint WsExNoActivate = 0x08000000;
    private const nint WsExToolWindow = 0x80;
    private const int WmMouseActivate = 0x0021;
    private const nint MaNoActivate = 3;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint hwnd, int index, nint value);
}
