using Nimbus.Core;
using Nimbus.UI;

namespace Nimbus.Tests;

public class PreviewTests
{
    [Fact]
    public void EveryMixOfSettingsHasItsPicture()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Nimbus.slnx")))
            dir = dir.Parent;
        string pictures = Path.Combine(dir!.FullName, "src", "Nimbus", "Assets", "Preview");

        var names = new HashSet<string>();
        foreach (bool sky in new[] { false, true })
            foreach (bool water in new[] { false, true })
                foreach (bool grass in new[] { false, true })
                    foreach (int level in PreviewPicture.Levels)
                        names.Add(PreviewPicture.NameFor(new EngineSettings { GraySky = sky, HideGrass = grass, QualityLevel = level }, water));

        Assert.Equal(40, names.Count);
        Assert.All(names, name => Assert.True(File.Exists(Path.Combine(pictures, name + ".jpg")), $"{name}.jpg is missing"));
        Assert.Equal(40, Directory.GetFiles(pictures, "*.jpg").Length);
    }

    [Theory]
    [InlineData(null, "s0w0g1q10")] // automatic
    [InlineData(1, "s0w0g1q01")]
    [InlineData(4, "s0w0g1q05")]
    [InlineData(19, "s0w0g1q21")]
    public void QualityUsesTheClosestPicture(int? level, string expected) =>
        Assert.Equal(expected, PreviewPicture.NameFor(new EngineSettings { QualityLevel = level }, plainWater: false));

    [Fact]
    public void EveryBuiltInProfileLooksDifferent() =>
        Assert.Equal(3, Profiles.BuiltIn.Select(p => PreviewPicture.NameFor(p.Engine, plainWater: false)).Distinct().Count());

    [Fact]
    public void SwitchesPickTheirPicture() =>
        Assert.Equal("s1w1g0q10", PreviewPicture.NameFor(new EngineSettings { GraySky = true, HideGrass = true }, plainWater: true));
}
