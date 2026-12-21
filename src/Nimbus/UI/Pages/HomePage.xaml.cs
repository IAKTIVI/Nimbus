using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Nimbus.Core;
using Nimbus.Integrations;

namespace Nimbus.UI.Pages;

/// <summary>The start page: the last game to jump back into, the graphics profile, playtime and recent games.</summary>
public partial class HomePage : UserControl, IPage
{
    private const int GameTiles = 4;

    private HistoryEntry? _last;

    public HomePage()
    {
        InitializeComponent();
        ProfilePicker.Picked += RefreshProfile;
        OnShown();
    }

    public void OnShown()
    {
        var history = GameHistory.Load();
        RefreshProfile();
        ShowHero(history.FirstOrDefault());
        ShowWeek(history);
        ShowGames(history);
        ShowAllGames(false);
    }

    private void RefreshProfile()
    {
        ProfilePicker.Refresh();
        ProfileText.Text = Controls.ProfilePicker.Describe();
    }

    // ---------- Last game ----------

    private void ShowHero(HistoryEntry? entry)
    {
        bool sameGame = entry is not null && entry.PlaceId == _last?.PlaceId;
        _last = entry;
        HeroLabel.Visibility = entry is null ? Visibility.Collapsed : Visibility.Visible;
        bool canRejoin = entry is { JobId.Length: > 0 };
        RejoinButton.Content = entry is null ? Loc.T("Home.OpenRoblox") : canRejoin ? Loc.T("Home.RejoinServer") : Loc.T("History.Play");
        NewServerButton.Visibility = canRejoin ? Visibility.Visible : Visibility.Collapsed;

        if (entry is null)
        {
            HeroName.Text = Loc.T("Home.Welcome");
            HeroDetails.Text = App.Settings.Integrations.GameHistory ? Loc.T("History.Empty") : Loc.T("History.Off");
            HeroImage.Background = null;
            return;
        }

        HeroName.Text = entry.Name;
        var details = new List<string> { HistoryPage.Ago(entry.JoinedAt) };
        if (entry.LeftAt is { } left && left > entry.JoinedAt)
            details.Add(Playtime.Format((long)(left - entry.JoinedAt).TotalSeconds));
        if (entry.Location is { } location)
            details.Add(location);
        HeroDetails.Text = string.Join(" - ", details);

        if (!sameGame)
        {
            HeroImage.Background = null;
            _ = LoadCoverAsync(HeroImage, entry, 960);
        }
    }

    private void Rejoin_Click(object sender, RoutedEventArgs e)
    {
        if (_last is null)
            Process.Start(new ProcessStartInfo(Paths.CurrentExe, "-player") { UseShellExecute = false })?.Dispose();
        else
            HistoryPage.Launch(_last.JobId is { Length: > 0 } job ? GameHistory.RejoinLink(_last.PlaceId, job) : GameHistory.PlayLink(_last.PlaceId));
    }

    private void NewServer_Click(object sender, RoutedEventArgs e)
    {
        if (_last is not null)
            HistoryPage.Launch(GameHistory.PlayLink(_last.PlaceId));
    }

    // ---------- Playtime ----------

    private void ShowWeek(IReadOnlyList<HistoryEntry> history)
    {
        var today = DateTime.Now.Date;
        long[] days = Playtime.PerDay(history, today, 7);
        long total = days.Sum();
        WeekTotal.Text = total == 0 ? "-" : Playtime.Format(total);

        WeekBars.Children.Clear();
        double most = Math.Max(1, days.Max());
        for (int i = 0; i < days.Length; i++)
        {
            var date = today.AddDays(i - days.Length + 1);
            var column = new Grid { Margin = new Thickness(3, 0, 3, 0), ToolTip = $"{date.ToString("dddd", CultureInfo.CurrentUICulture)}: {(days[i] == 0 ? "-" : Playtime.Format(days[i]))}" };
            column.RowDefinitions.Add(new RowDefinition());
            column.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Two star rows, so the bar keeps its share of whatever height the card has.
            double share = Math.Max(0.05, days[i] / most);
            var space = new Grid();
            space.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - share, GridUnitType.Star) });
            space.RowDefinitions.Add(new RowDefinition { Height = new GridLength(share, GridUnitType.Star) });
            var bar = new Border { CornerRadius = new CornerRadius(5) };
            bool isToday = i == days.Length - 1;
            bar.SetResourceReference(Border.BackgroundProperty, isToday ? "AccentBrush" : "ToggleOffBrush");
            Grid.SetRow(bar, 1);
            space.Children.Add(bar);
            column.Children.Add(space);

            var name = new TextBlock { Text = date.ToString("ddd", CultureInfo.CurrentUICulture)[..1].ToUpper(CultureInfo.CurrentUICulture), FontSize = 12, Margin = new Thickness(0, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            name.SetResourceReference(TextBlock.ForegroundProperty, isToday ? "TextPrimaryBrush" : "TextTertiaryBrush");
            Grid.SetRow(name, 1);
            column.Children.Add(name);
            WeekBars.Children.Add(column);
        }
    }

    // ---------- Recent games ----------

    private void ShowGames(IReadOnlyList<HistoryEntry> history)
    {
        RecentSection.Visibility = history.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Games.Children.Clear();

        var others = history.DistinctBy(e => e.Name).Where(e => e.Name != _last?.Name).Take(GameTiles);
        foreach (var entry in others)
            Games.Children.Add(Tile(entry));
    }

    private Button Tile(HistoryEntry entry)
    {
        var cover = new Border { Height = 118, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1) };
        cover.SetResourceReference(Border.BackgroundProperty, "TrackBrush");
        cover.SetResourceReference(Border.BorderBrushProperty, "GlassBorderBrush");

        var name = new TextBlock { Text = entry.Name, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 8, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
        name.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        var when = new TextBlock { Text = HistoryPage.Ago(entry.JoinedAt), Style = (Style)FindResource("CaptionText"), Margin = new Thickness(2, 1, 0, 0) };

        var stack = new StackPanel();
        stack.Children.Add(cover);
        stack.Children.Add(name);
        stack.Children.Add(when);

        var tile = new Button { Style = (Style)FindResource("GameTile"), Margin = new Thickness(7, 0, 7, 0), Content = stack, ToolTip = Loc.T("Home.PlayGame", entry.Name) };
        System.Windows.Automation.AutomationProperties.SetName(tile, Loc.T("Home.PlayGame", entry.Name));
        tile.Click += (_, _) => HistoryPage.Launch(GameHistory.PlayLink(entry.PlaceId));
        _ = LoadCoverAsync(cover, entry, 420);
        return tile;
    }

    /// <summary>Fills the border with the game's wide picture; its square icon if Roblox can't be reached or has none.</summary>
    internal static async Task LoadCoverAsync(Border target, HistoryEntry entry, int pixelWidth)
    {
        string? url = await RobloxApi.GetCoverAsync(entry.PlaceId) ?? entry.IconUrl;
        if (url is null || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return;

        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = uri;
        image.DecodePixelWidth = pixelWidth;
        image.EndInit();
        target.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
    }

    private void AllGames_Click(object sender, RoutedEventArgs e) => ShowAllGames(AllGames.Visibility != Visibility.Visible);

    private void ShowAllGames(bool show)
    {
        AllGames.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        AllGamesButton.Content = show ? Loc.T("Home.ShowLess") : Loc.T("Home.ShowAll");
        if (show)
            AllGames.OnShown();
    }
}
