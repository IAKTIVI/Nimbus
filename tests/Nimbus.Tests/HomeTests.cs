using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Nimbus.Core;
using Nimbus.Integrations;
using Nimbus.UI;
using Nimbus.UI.Controls;

namespace Nimbus.Tests;

public class HomeTests
{
    private static readonly DateTime Today = new(2026, 12, 21);

    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(new DateTime(2026, 12, day, hour, minute, 0, DateTimeKind.Local));

    [Fact]
    public void PlaytimeIsCountedPerDayAndSplitAtMidnight()
    {
        var totals = new Dictionary<string, PlaytimeEntry>();
        Playtime.Record(totals, "p1", 1, "A", null, At(20, 23, 30), At(21, 0, 45));
        Playtime.Record(totals, "p2", 2, "B", null, At(21, 10), At(21, 10, 20));

        long[] days = Playtime.PerDay(totals, [], Today, 7);

        Assert.Equal(7, days.Length);
        Assert.Equal(30 * 60, days[5]);
        Assert.Equal(65 * 60, days[6]);
        Assert.Equal(0, days[..5].Sum());
    }

    [Fact]
    public void HistoryFillsInDaysFromBeforeTheyWereCounted()
    {
        var totals = new Dictionary<string, PlaytimeEntry> { ["p1"] = new() { PlaceId = 1, Seconds = 3600 } };
        HistoryEntry[] history = [new() { PlaceId = 1, JoinedAt = At(19, 10), LeftAt = At(19, 11) }, new() { PlaceId = 1, JoinedAt = At(21, 10) }];

        Assert.Equal([0, 0, 0, 0, 3600, 0, 0], Playtime.PerDay(totals, history, Today, 7));

        // The same session in both places counts once
        Playtime.Record(totals, "p1", 1, "A", null, At(19, 10), At(19, 11));
        Assert.Equal(3600, Playtime.PerDay(totals, history, Today, 7)[4]);
    }

    [Fact]
    public void ClearedPlaytimeStaysClearedOnHome() =>
        Assert.Equal(0, Playtime.PerDay([], [new() { PlaceId = 1, JoinedAt = At(20, 10), LeftAt = At(20, 11) }], Today, 7).Sum());

    [Fact]
    public void OldDaysAreDroppedButTheTotalStays()
    {
        var totals = new Dictionary<string, PlaytimeEntry>();
        Playtime.Record(totals, "p1", 1, "A", null, At(1, 10), At(1, 11));
        Playtime.Record(totals, "p1", 1, "A", null, At(21, 10), At(21, 11));

        Assert.Equal(["2026-12-21"], totals["p1"].Days.Keys);
        Assert.Equal(7200, totals["p1"].Seconds);
    }

    [Fact]
    public void MergingPlacesKeepsTheDays()
    {
        var totals = new Dictionary<string, PlaytimeEntry>();
        Playtime.Record(totals, "p1", 1, "Lobby", null, At(21, 10), At(21, 11));
        Playtime.Record(totals, "p2", 2, "Match", null, At(21, 12), At(21, 13));
        var game = new Dictionary<long, GameDetails> { [1] = new(1, 9, "Game", null, null), [2] = new(2, 9, "Game", null, null) };

        Playtime.Merge(totals, game);

        Assert.Equal(7200, Assert.Single(totals).Value.Days["2026-12-21"]);
    }

    [Theory]
    [InlineData("""{"data":[{"universeId":1,"thumbnails":[{"state":"Completed","imageUrl":"https://x/y.png"}]}]}""", "https://x/y.png")]
    [InlineData("""{"data":[{"universeId":1,"thumbnails":[]}]}""", null)]
    [InlineData("""{"data":[{"universeId":1,"thumbnails":[{"state":"Pending","imageUrl":null}]}]}""", null)]
    [InlineData("""{"data":[]}""", null)]
    public void ReadsTheCoverPicture(string json, string? expected)
    {
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(expected, RobloxApi.CoverUrl(doc.RootElement));
    }

    [Fact]
    public void SearchPutsTitleMatchesFirstAndFindsFoldedRows()
    {
        List<string> titles = [], none = [];
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var page = new StackPanel();
                page.Children.Add(new SettingRow { Title = "Hide grass", Description = "Not the sky" });
                page.Children.Add(new SettingRow { Title = "Gray sky" });
                page.Children.Add(new SettingRow { Title = "Hidden sky", Visibility = Visibility.Collapsed });
                page.Children.Add(new Expander { Content = new Border { Child = new SettingRow { Title = "Sky quality" } } });
                var tab = new ListBoxItem();
                titles = SettingSearch.Find([(tab, page)], " SKY ").Select(h => h.Title).ToList();
                none = SettingSearch.Find([(tab, page)], "xyz").Select(h => h.Title).ToList();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(failure);
        Assert.Equal(["Sky quality", "Gray sky", "Hide grass"], titles);
        Assert.Empty(none);
    }
}
