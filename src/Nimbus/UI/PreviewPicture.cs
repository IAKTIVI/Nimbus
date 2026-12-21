using System.Windows.Media.Imaging;
using Nimbus.Core;

namespace Nimbus.UI;

/// <summary>
/// The pictures on the Graphics page: one Roblox scene, photographed with every mix of quality level, sky, water and
/// grass. Their names say what's on, like "s0w1g1q21": normal sky, plain water, grass, quality level 21.
/// </summary>
internal static class PreviewPicture
{
    public static readonly int[] Levels = [1, 5, 10, 15, 21];

    /// <summary>What Automatic shows: Roblox's own slider decides then, so it's a level in the middle.</summary>
    private const int AutomaticLevel = 10;

    /// <summary>The picture closest to these settings.</summary>
    public static string NameFor(EngineSettings engine, bool plainWater)
    {
        int wanted = engine.QualityLevel ?? AutomaticLevel;
        int level = Levels.MinBy(l => Math.Abs(l - wanted));
        return $"s{(engine.GraySky ? 1 : 0)}w{(plainWater ? 1 : 0)}g{(engine.HideGrass ? 0 : 1)}q{level:00}";
    }

    public static BitmapImage Load(string name)
    {
        var image = new BitmapImage(new Uri($"pack://application:,,,/Nimbus;component/Assets/Preview/{name}.jpg"));
        image.Freeze();
        return image;
    }
}
