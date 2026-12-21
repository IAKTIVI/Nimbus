using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Nimbus.Core;
using Nimbus.Roblox;
using Nimbus.UI.Pages;

namespace Nimbus.UI;

public partial class MainWindow : Window
{
    private const string LogIdent = "MainWindow";

    private readonly Dictionary<ListBoxItem, UserControl> _pages = [];
    private readonly DispatcherTimer _popupCloser = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private string? _checkedChannel;
    private DateTime _lastRobloxCheck = DateTime.MinValue;
    private bool _robloxUpdateWaiting;
    private string? _latestRoblox; // newest version hash from the last check, null if unknown or pinned

    public MainWindow()
    {
        InitializeComponent();
        Glass.Attach(this);

        VersionText.Text = AppInfo.Version;
        StateChanged += (_, _) => UpdateForWindowState();
        Closed += (_, _) => App.SaveSettings(); // flush anything still waiting on a debounce
        _popupCloser.Tick += (_, _) => ClosePopupIfLeft();
        PlayPopup.CustomPopupPlacementCallback = CenterUnderPlay;
        // Popups don't follow their window, so the results close when it moves or loses focus.
        Deactivated += (_, _) => SearchPopup.IsOpen = false;
        LocationChanged += (_, _) => SearchPopup.IsOpen = false;
        SizeChanged += (_, _) => SearchPopup.IsOpen = false;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
                SearchBox.Focus();
        };
        Nav.SelectedIndex = 0;
    }

    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        Activate();
        Topmost = true;
        Topmost = false;
    }

    // ---------- Pages ----------

    private void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedItem is not ListBoxItem tab)
            return;

        bool known = _pages.ContainsKey(tab);
        var page = Page(tab);
        if (known && page is IPage shown)
            shown.OnShown();

        PageHost.Content = page;
        PageScroller.ScrollToTop();
    }

    /// <summary>The page behind a tab, made the first time it's needed.</summary>
    private UserControl Page(ListBoxItem tab)
    {
        if (!_pages.TryGetValue(tab, out var page))
        {
            _pages[tab] = page = tab == HomeTab ? new HomePage()
                : tab == GraphicsTab ? new GraphicsPage()
                : tab == ModsTab ? new ModsPage()
                : tab == InGameTab ? new InGamePage()
                : new SettingsPage();
        }
        return page;
    }

    // ---------- Search ----------

    private void Search_TextChanged(object sender, RoutedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        SearchHits.Children.Clear();
        if (string.IsNullOrWhiteSpace(SearchBox.Text))
        {
            SearchPopup.IsOpen = false;
            return;
        }

        foreach (var hit in FindSettings())
        {
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = hit.Title, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis });
            text.Children.Add(new TextBlock { Text = (string)hit.Tab.Content, Style = (Style)FindResource("CaptionText") });
            var button = new Button { Style = (Style)FindResource("SearchHit"), Content = text };
            System.Windows.Automation.AutomationProperties.SetName(button, hit.Title);
            button.Click += (_, _) => Open(hit);
            SearchHits.Children.Add(button);
        }
        if (SearchHits.Children.Count == 0)
            SearchHits.Children.Add(new TextBlock { Text = Loc.T("Main.NothingFound"), Style = (Style)FindResource("CaptionText"), Margin = new Thickness(11, 8, 11, 8) });
        SearchPopup.IsOpen = true;
    }

    private List<SettingHit> FindSettings() =>
        SettingSearch.Find(Nav.Items.OfType<ListBoxItem>().Select(tab => (tab, (DependencyObject)Page(tab))), SearchBox.Text);

    private void Search_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            SearchBox.Clear();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && FindSettings().FirstOrDefault() is { } first)
        {
            Open(first);
            e.Handled = true;
        }
    }

    private void Search_LostFocus(object sender, KeyboardFocusChangedEventArgs e) => SearchPopup.IsOpen = false;

    private void Open(SettingHit hit)
    {
        SearchBox.Clear();
        Nav.SelectedItem = hit.Tab;
        PageScroller.ScrollToTop(); // a row above could end up behind the preview
        SettingSearch.Reveal(hit.Row);
    }

    /// <summary>Once the page is scrolled, its top edge fades out so rows don't run hard into the page title.</summary>
    private void PageScroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        bool held = PageHost.Content is IPreviewPage page && page.HoldPreview(PageScroller.VerticalOffset, PageScroller.ViewportHeight);
        PageScroller.OpacityMask = PageScroller.VerticalOffset > 0 && !held ? TopFade : null;
    }

    private static readonly Brush TopFade = CreateTopFade();

    private static Brush CreateTopFade()
    {
        var brush = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 22),
            GradientStops = { new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.Black, 1) },
        };
        brush.Freeze();
        return brush;
    }

    private void UpdateForWindowState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        MaximizeButton.Content = maximized ? "" : "";
        MaximizeButton.ToolTip = maximized ? Loc.T("Main.Restore") : Loc.T("Main.Maximize");

        // A maximized borderless window hangs a few pixels off-screen on every side.
        Root.Margin = maximized ? new Thickness(7) : new Thickness(0);
    }

    // ---------- Play ----------

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        PlayPopup.IsOpen = false;
        Process.Start(new ProcessStartInfo(Paths.CurrentExe, "-player") { UseShellExecute = false })?.Dispose();
    }

    private async void Play_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _popupCloser.Start();
        await RefreshRobloxStatusAsync();
        if (_robloxUpdateWaiting && PlayButton.IsMouseOver)
            PlayPopup.IsOpen = true;
    }

    /// <summary>Centers the panel a little below Play (sizes here are in device pixels).</summary>
    private CustomPopupPlacement[] CenterUnderPlay(Size popup, Size target, Point offset)
    {
        double gap = 10 * VisualTreeHelper.GetDpi(this).DpiScaleY;
        return [new CustomPopupPlacement(new Point((target.Width - popup.Width) / 2, target.Height + gap), PopupPrimaryAxis.Horizontal)];
    }

    private void Play_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) => _popupCloser.Start();

    /// <summary>Closes the panel once the mouse is on neither Play nor the panel (there's a small gap between them).</summary>
    private void ClosePopupIfLeft()
    {
        if (PlayButton.IsMouseOver || PlayPanel.IsMouseOver)
            return;
        PlayPopup.IsOpen = false;
        _popupCloser.Stop();
    }

    /// <summary>Installed Roblox version and whether an update is waiting (it installs on the next launch anyway).</summary>
    private async Task RefreshRobloxStatusAsync()
    {
        var state = App.StateStore.Value;
        var deployment = RobloxDeployment.CreateDefault();
        string? installed = state.InstalledVersion is { } hash && RobloxDeployment.IsValidVersionHash(hash) && deployment.IsInstalled(hash) ? hash : null;
        _robloxUpdateWaiting = installed is null || (_latestRoblox is not null && !string.Equals(installed, _latestRoblox, StringComparison.OrdinalIgnoreCase));
        PlayVersionText.Text = installed is null
            ? "Roblox - " + Loc.T("LaunchPage.NotInstalled")
            : "Roblox " + (state.InstalledVersionNumber ?? installed);

        if (DateTime.UtcNow - _lastRobloxCheck < TimeSpan.FromMinutes(2) && _checkedChannel == App.Settings.Channel)
            return;
        _checkedChannel = App.Settings.Channel;
        _lastRobloxCheck = DateTime.UtcNow;

        if (RobloxDeployment.IsValidVersionHash(App.Settings.PinnedVersion))
        {
            SetPlayStatus(Loc.T("LaunchPage.StayingPinned"), "TextTertiaryBrush");
            _latestRoblox = null;
            _robloxUpdateWaiting = installed is null;
            return;
        }

        SetPlayStatus(Loc.T("LaunchPage.Checking"), "TextTertiaryBrush");
        try
        {
            var (latest, _) = await deployment.GetLatestOrLiveAsync(App.Settings.Channel, CancellationToken.None);
            _latestRoblox = latest.ClientVersionUpload;
            _robloxUpdateWaiting = installed is null || !string.Equals(installed, latest.ClientVersionUpload, StringComparison.OrdinalIgnoreCase);
            if (installed is null)
                SetPlayStatus(Loc.T("Main.InstallsOnLaunch", latest.Version), "AccentBrush");
            else if (!_robloxUpdateWaiting)
                SetPlayStatus(Loc.T("LaunchPage.UpToDate"), "SuccessBrush");
            else
                SetPlayStatus(Loc.T("Main.UpdatesOnLaunch", latest.Version), "AccentBrush");
        }
        catch (Exception ex)
        {
            Logger.Warn(LogIdent, $"Roblox update check failed: {ex.Message}");
            SetPlayStatus(Loc.T("LaunchPage.CheckFailed"), "DangerBrush");
            _lastRobloxCheck = DateTime.MinValue;
        }
    }

    private void SetPlayStatus(string text, string brush)
    {
        PlayStatusText.Text = text;
        PlayStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brush);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
