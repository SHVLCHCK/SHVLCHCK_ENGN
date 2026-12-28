// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Which place an effect is shown in first, and what the light of a place does.</summary>
public sealed class StageTests
{
    private static readonly string LibraryFolder = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data");

    private static readonly GameData Library = GameData.OpenFolder(LibraryFolder);

    [Theory]
    [InlineData("light-and-moods/sun-glare", nameof(BackdropKind.LowSun))]
    [InlineData("light-and-moods/glowing-metal", nameof(BackdropKind.Workshop))]
    [InlineData("light-and-moods/eyes-in-the-dark", nameof(BackdropKind.Workshop))]
    [InlineData("screen-and-scene-changes/close-up", nameof(BackdropKind.CloseUp))]
    [InlineData("screen-and-scene-changes/focus-that-moves", nameof(BackdropKind.CloseUp))]
    [InlineData("screen-and-scene-changes/toy-world", nameof(BackdropKind.ToyWorld))]
    [InlineData("fire-and-blasts/heat-haze", nameof(BackdropKind.Place))]
    [InlineData("fire-and-blasts/shock-wave", nameof(BackdropKind.Place))]
    [InlineData("light-and-moods/torch", nameof(BackdropKind.Dark))]
    [InlineData("light-and-moods/street-lamp", nameof(BackdropKind.Street))]
    [InlineData("light-and-moods/flickering-torch", nameof(BackdropKind.Street))]
    [InlineData("light-and-moods/stage-lights", nameof(BackdropKind.Stage))]
    public void AnEffectIsShownWhereItIsSeenBest(string name, string backdrop)
    {
        Assert.Equal(backdrop, FindBackdrops(name)[0].ToString());
    }

    [Fact]
    public void EveryEffectFor3DCanBeSeenInTheStreetAndOnTheStage()
    {
        foreach (string path in Directory.EnumerateFiles(Path.Combine(LibraryFolder, "effects"), "*.json", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(Path.Combine(LibraryFolder, "effects"), path).Replace('\\', '/')[..^".json".Length];
            bool isFor3D = Library.Read($"effects/{name}.json", EffectFile.Format).Views.Contains(EffectWorld.Space);
            IReadOnlyList<BackdropKind> backdrops = FindBackdrops(name);

            Assert.Equal(isFor3D, backdrops.Contains(BackdropKind.Street));
            Assert.Equal(isFor3D, backdrops.Contains(BackdropKind.Stage));
        }
    }

    [Fact]
    public void TheRoadMirrorsMoreInItsPuddlesAndItsPiecesFitTogether()
    {
        const int Pixels = 64;
        RoadEntry road = new() { Width = 6f, Color = new Color(0.4f, 0.4f, 0.4f), PuddleShine = 0.5f, WetShine = 0.1f, PuddleSize = 1.5f };

        Image picture = RoadPicture.Paint(road, Pixels);

        float[] shines = [.. Enumerable.Range(0, Pixels * Pixels).Select(index => 1f - picture.GetPixel(index % Pixels, index / Pixels).Alpha)];
        Assert.Equal(0.1f, shines.Min(), 0.01f);
        Assert.Equal(0.5f, shines.Max(), 0.01f);

        for (int line = 0; line < Pixels; line++)
        {
            Assert.Equal(picture.GetPixel(Pixels - 1, line).Alpha, picture.GetPixel(0, line).Alpha, 0.12f);
            Assert.Equal(picture.GetPixel(line, Pixels - 1).Alpha, picture.GetPixel(line, 0).Alpha, 0.12f);
        }
    }

    [Fact]
    public void OnlyABlurIsShownOnTheFigureNearBy()
    {
        Assert.Contains(BackdropKind.CloseUp, FindBackdrops("screen-and-scene-changes/toy-world"));
        Assert.DoesNotContain(BackdropKind.CloseUp, FindBackdrops("fire-and-blasts/shock-wave"));
    }

    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(3.9f, 1f)]
    [InlineData(4.125f, 0.6f)]
    [InlineData(5f, 0.2f)]
    [InlineData(9.9f, 0.2f)]
    [InlineData(11f, 1f)]
    public void TheLightOfTheWorkshopGoesOutAndOnAgain(float moment, float light)
    {
        DarknessEntry darkness = new() { BrightSeconds = 4f, DarkSeconds = 6f, BrightLight = 1f, DarkLight = 0.2f };

        Assert.Equal(light, SpaceView.FindLight(darkness, moment), 0.001f);
    }

    private static IReadOnlyList<BackdropKind> FindBackdrops(string name)
    {
        return EffectStage.FindBackdrops(Library.Read($"effects/{name}.json", EffectFile.Format));
    }
}
