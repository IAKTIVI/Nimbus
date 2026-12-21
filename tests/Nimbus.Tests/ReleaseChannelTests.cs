using System.Net;
using System.Net.Http;
using Microsoft.Win32;
using Nimbus.Core;
using Nimbus.Roblox;

namespace Nimbus.Tests;

public class ReleaseChannelTests
{
    private const string OfficialExe = @"C:\Users\x\AppData\Local\Roblox\Versions\version-1\RobloxPlayerBeta.exe";
    private static readonly TimeSpan Old = TimeSpan.FromMinutes(5);

    [Theory]
    [InlineData(ReleaseChannel.Live)]
    [InlineData("zmine")]
    public void RobloxsOwnTestChannelIsReplaced(string channel)
    {
        string path = $@"Software\NimbusTests\{Guid.NewGuid():N}";
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(path))
                key.SetValue("www.roblox.com", "ztestsomething");

            ReleaseChannel.Use(channel, path);

            using var after = Registry.CurrentUser.OpenSubKey(path);
            Assert.Equal(channel, after!.GetValue("www.roblox.com"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void HiddenOfficialRobloxIsClosed() =>
        Assert.True(ReleaseChannel.ShouldClose(OfficialExe, Paths.Base, hasWindow: false, Old));

    [Fact]
    public void NimbusRobloxOnAnotherVersionIsClosed() =>
        Assert.True(ReleaseChannel.ShouldClose(@"C:\N\Versions\version-1\RobloxPlayerBeta.exe", @"C:\N\Versions\version-2", hasWindow: false, Old));

    [Fact]
    public void RobloxWithAWindowIsNeverClosed() =>
        Assert.False(ReleaseChannel.ShouldClose(OfficialExe, Paths.Base, hasWindow: true, Old));

    [Fact]
    public void RobloxThatIsStillStartingIsLeftAlone() =>
        Assert.False(ReleaseChannel.ShouldClose(OfficialExe, Paths.Base, hasWindow: false, TimeSpan.FromSeconds(5)));

    [Fact]
    public void NimbusOwnRobloxIsLeftAlone() =>
        Assert.False(ReleaseChannel.ShouldClose(Path.Combine(Paths.Base, "Versions", "version-1", "RobloxPlayerBeta.exe"), Paths.Base, hasWindow: false, Old));

    [Theory]
    [InlineData(null, "")]
    [InlineData(" LIVE ", "")]
    [InlineData("production", "")]
    [InlineData("ZTestThing2", "ztestthing2")]
    [InlineData("../evil", null)]
    [InlineData("a b", null)]
    public void ChannelNames(string? typed, string? expected) => Assert.Equal(expected, ReleaseChannel.Parse(typed));

    [Fact]
    public void LiveIsTheDefault() => Assert.Equal(ReleaseChannel.Live, new Settings().Channel);

    [Fact]
    public void WebsiteLinksGetThePickedChannel()
    {
        var request = LaunchRequest.Parse(["roblox-player:1+launchmode:play+channel:zother+LaunchExp:InApp"]);

        Assert.Equal("roblox-player:1+launchmode:play+channel:zmine+LaunchExp:InApp", request.ArgumentFor("zmine"));
        Assert.Equal("roblox-player:1+launchmode:play+channel:+LaunchExp:InApp", request.ArgumentFor(ReleaseChannel.Live));
        Assert.Equal("--app", new LaunchRequest(LaunchKind.Player).ArgumentFor("zmine"));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "zmine", "version-2222222222222222")]
    [InlineData(HttpStatusCode.Unauthorized, "", "version-1111111111111111")]
    public async Task LockedChannelsFallBackToLive(HttpStatusCode answer, string expectedChannel, string expectedVersion)
    {
        using var http = new HttpClient(new FakeRoblox(answer));
        var deployment = new RobloxDeployment("v", "d", http);

        var (latest, used) = await deployment.GetLatestOrLiveAsync("zmine", CancellationToken.None);

        Assert.Equal(expectedChannel, used);
        Assert.Equal(expectedVersion, latest.ClientVersionUpload);
    }

    /// <summary>LIVE always answers with version 1111..., any other channel with the given status and version 2222...</summary>
    private sealed class FakeRoblox(HttpStatusCode channelAnswer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            bool live = !request.RequestUri!.AbsolutePath.Contains("/channel/");
            string hash = new(live ? '1' : '2', 16);
            return Task.FromResult(new HttpResponseMessage(live ? HttpStatusCode.OK : channelAnswer)
            {
                Content = new StringContent($$"""{"version":"1.0","clientVersionUpload":"version-{{hash}}"}""", System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
