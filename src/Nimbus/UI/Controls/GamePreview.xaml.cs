using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nimbus.Core;

namespace Nimbus.UI.Controls;

/// <summary>What Nimbus puts over Roblox with the current settings, on the picture of the example scene.</summary>
public partial class GamePreview : UserControl
{
    private WidgetSettings _widgets = new();
    private bool _location;

    public GamePreview()
    {
        InitializeComponent();
        Backdrop.Background = new ImageBrush(PreviewPicture.Load("s0w0g1q21")) { Stretch = Stretch.UniformToFill };
        Loaded += (_, _) => Refresh();
        Card.SizeChanged += (_, _) => PlaceCard();
        CardArea.SizeChanged += (_, _) => PlaceCard();
        Snow.SizeChanged += (_, _) => RefreshSnow(restart: true);
    }

    /// <summary>How tall it is when it isn't folded in; the cards keep the size that goes with it.</summary>
    public double FullHeight
    {
        get => Screen.Height * ScreenScale.ScaleY;
        set => ScreenScale.ScaleX = ScreenScale.ScaleY = value / Screen.Height;
    }

    public bool MenuOpen
    {
        get => ViewPicker.SelectedIndex == 1;
        set => ViewPicker.SelectedIndex = value ? 1 : 0;
    }

    internal void Show(WidgetSettings widgets, bool location)
    {
        _widgets = widgets;
        _location = location;
        Refresh();
    }

    private void ViewPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsInitialized)
            Refresh();
    }

    private void Refresh()
    {
        bool music = _widgets.Shown.Contains(WidgetKind.Music);
        string? stats = WidgetHost.StatsLine(_widgets.Shown, Sample);
        bool card = music || stats is not null;

        MenuItem.Content = Loc.T("InGame.MenuOpen", WidgetStore.KeyName(_widgets.MenuKey));
        Show(Toast, _location && !MenuOpen);
        Show(Card, card);
        Show(MusicPart, music);
        Show(StatsPart, stats is not null);
        StatsText.Text = stats ?? "";
        StatsPart.BorderThickness = new Thickness(0, music ? 1 : 0, 0, 0);
        StatsPart.Margin = new Thickness(0, music ? 6 : 0, 0, 0);
        StatsPart.Padding = music ? new Thickness(0, 6, 0, 1) : new Thickness(0, 0, 0, 4);
        Show(Nothing, !card && !_location && !MenuOpen);

        Show(Menu, MenuOpen);
        Show(Dim, MenuOpen && _widgets.DimGame);
        FillMenu();
        PlaceCard();
        RefreshSnow();
    }

    private void FillMenu()
    {
        Toggles.Children.Clear();
        foreach (var kind in WidgetHost.Choices)
        {
            if (Toggles.Children.Count > 0)
                Toggles.Children.Add(new Border { Height = 1, Margin = new Thickness(18, 0, 18, 0), Background = (Brush)FindResource("MenuLine") });

            var toggle = new CheckBox { Style = (Style)FindResource("Switch"), IsChecked = _widgets.Shown.Contains(kind), Focusable = false, VerticalAlignment = VerticalAlignment.Center };
            var row = new DockPanel { Margin = new Thickness(18, 9, 16, 9) };
            DockPanel.SetDock(toggle, Dock.Right);
            row.Children.Add(toggle);
            row.Children.Add(new TextBlock { Text = Loc.T("Widgets." + kind), FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center });
            Toggles.Children.Add(row);
        }
    }

    /// <summary>The spot the player dragged the card to, or the top right.</summary>
    private void PlaceCard()
    {
        var (x, y) = CardPlacement.Load() ?? (1, 0);
        Canvas.SetLeft(Card, Math.Clamp(x, 0, 1) * Math.Max(0, CardArea.ActualWidth - Card.ActualWidth));
        Canvas.SetTop(Card, Math.Clamp(y, 0, 1) * Math.Max(0, CardArea.ActualHeight - Card.ActualHeight));
    }

    private void RefreshSnow(bool restart = false)
    {
        bool snow = MenuOpen && _widgets.Snow;
        if (restart || !snow)
            Snow.Stop();
        if (snow && IsLoaded)
            Snow.Start();
    }

    private void Root_SizeChanged(object sender, SizeChangedEventArgs e) =>
        Root.Clip = new RectangleGeometry(new Rect(e.NewSize), 18, 18);

    private static void Show(UIElement element, bool visible) => element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private static string? Sample(WidgetKind kind) => kind switch
    {
        WidgetKind.Cpu => "CPU 23%",
        WidgetKind.Gpu => "GPU 61%",
        WidgetKind.Clock => new DateTime(2026, 1, 1, 20, 14, 0).ToString("t", CultureInfo.CurrentUICulture),
        WidgetKind.Session => Loc.T("Widgets.LabelSession") + " 42:10",
        WidgetKind.Server => Loc.T("InGame.SampleLocation"),
        _ => null,
    };
}
