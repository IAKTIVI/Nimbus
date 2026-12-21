using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Nimbus.Core;
using Nimbus.UI;
using Nimbus.UI.Pages;

namespace Nimbus.Tests;

public class SwitchTests
{
    /// <summary>
    /// Clicks every switch of the Graphics page and the launching ones, then reads the saved file back. Needs the one
    /// Application a process can have, so it only runs on its own: NIMBUS_SWITCHES=1, with NIMBUS_HOME set to a test folder.
    /// </summary>
    [Fact]
    public void EverySwitchIsSaved()
    {
        if (Environment.GetEnvironmentVariable("NIMBUS_SWITCHES") is not "1")
            return;
        Assert.False(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NIMBUS_HOME")), "Set NIMBUS_HOME to a test folder first");

        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                new App().InitializeComponent();
                Directory.CreateDirectory(Paths.Base);
                var settings = new JsonStore<Settings>(Paths.SettingsFile, NimbusJson.Default.Settings);
                var state = new JsonStore<AppState>(Paths.StateFile, NimbusJson.Default.AppState);
                typeof(App).GetProperty("SettingsStore", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, settings);
                typeof(App).GetProperty("StateStore", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, state);
                ThemeManager.Initialize(settings.Value);

                var graphics = new GraphicsPage();
                string normal = Picture(graphics);
                Check(graphics, "GraySkyToggle", s => s.Engine.GraySky);
                string gray = Picture(graphics);
                Check(graphics, "HideGrassToggle", s => s.Engine.HideGrass);
                string noGrass = Picture(graphics);
                Check(graphics, "StillGrassToggle", s => s.Engine.StillGrass);
                Check(graphics, "LowDetailToggle", s => s.Engine.LowDetailMeshes);
                Check(graphics, "FreezeLightingToggle", s => s.Engine.FreezeLighting);
                Check(graphics, "FullscreenToggle", s => s.Engine.ExclusiveFullscreen);
                Check(graphics, "FullResolutionToggle", s => s.Engine.FullResolution);
                Check(graphics, "WaterToggle", s => s.Mods.RemoveWaterTexture);
                Assert.Equal(4, new HashSet<string> { normal, gray, noGrass, Picture(graphics) }.Count);
                Check(graphics, "GpuToggle", s => s.Performance.HighPerformanceGpu);
                Check(graphics, "FsoToggle", s => s.Performance.DisableFullscreenOptimizations);

                var integrations = new IntegrationsPage();
                Check(integrations, "LocationToggle", s => s.Integrations.ServerLocation);
                Check(integrations, "HistoryToggle", s => s.Integrations.GameHistory);
                Check(integrations, "RejoinToggle", s => s.Integrations.AutoRejoin);
                Check(integrations, "DiscordToggle", s => s.Integrations.DiscordStatus);
                Check(integrations, "JoinButtonToggle", s => s.Integrations.DiscordJoinButton);
                Check(integrations, "GameStatusToggle", s => s.Integrations.GameStatus);

                Check(new CleanupPage(), "CleanOnLaunchToggle", s => s.Performance.CleanOnLaunch);
                Check(new LaunchPage(), "MultiInstanceToggle", s => s.MultiInstance);
                Check(new AboutPage(), "AutoUpdateToggle", s => s.AutoUpdate);

                var inGame = new InGamePage();
                var preview = (Nimbus.UI.Controls.GamePreview)inGame.FindName("Preview");
                var widgets = (WidgetsPage)inGame.FindName("Widgets");
                bool Seen(string name) => ((UIElement)preview.FindName(name)).Visibility == Visibility.Visible;
                bool snow = WidgetStore.Load(settings.Value).Snow;
                Click(widgets, "SnowToggle");
                Assert.NotEqual(snow, WidgetStore.Load(settings.Value).Snow);
                Assert.True(Seen("Menu") && !Seen("Toast"));
                bool dim = Seen("Dim");
                Click(widgets, "DimToggle");
                Assert.NotEqual(dim, Seen("Dim"));
                bool toast = settings.Value.Integrations.ServerLocation;
                Click((IntegrationsPage)inGame.FindName("Integrations"), "LocationToggle");
                Assert.True(!Seen("Menu") && Seen("Toast") == !toast);
                bool music = WidgetStore.Load(settings.Value).Shown.Contains(WidgetKind.Music);
                Click(widgets, "MusicToggle");
                Assert.NotEqual(music, WidgetStore.Load(settings.Value).Shown.Contains(WidgetKind.Music));
                Assert.NotEqual(music, Seen("MusicPart"));
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.True(failure is null, failure?.ToString());
    }

    /// <summary>The picture the preview shows right now.</summary>
    private static string Picture(GraphicsPage page) =>
        ((System.Windows.Media.ImageBrush)((Border)page.FindName("PreviewFront")).Background).ImageSource.ToString();

    private static void Check(UserControl page, string name, Func<Settings, bool> value)
    {
        bool before = value(Saved());
        Click(page, name);
        Assert.True(value(Saved()) != before, $"{name} wasn't saved");
    }

    private static Settings Saved() => new JsonStore<Settings>(Paths.SettingsFile, NimbusJson.Default.Settings).Load();

    private static void Click(UserControl page, string name) =>
        typeof(ToggleButton).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke((CheckBox)page.FindName(name), null);
}
