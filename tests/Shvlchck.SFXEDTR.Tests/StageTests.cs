// 261229_code
// 261229_documentation
using System.Numerics;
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
    [InlineData("fire-and-blasts/campfire", nameof(BackdropKind.Night))]
    [InlineData("fire-and-blasts/big-blast", nameof(BackdropKind.Night))]
    [InlineData("fire-and-blasts/finale", nameof(BackdropKind.Night))]
    [InlineData("fire-and-blasts/chimney-smoke", nameof(BackdropKind.LowSun))]
    [InlineData("fire-and-blasts/steam", nameof(BackdropKind.ToyWorld))]
    [InlineData("light-and-moods/torch", nameof(BackdropKind.Dark))]
    [InlineData("light-and-moods/street-lamp", nameof(BackdropKind.Street))]
    [InlineData("light-and-moods/flickering-torch", nameof(BackdropKind.Street))]
    [InlineData("light-and-moods/stage-lights", nameof(BackdropKind.Stage))]
    [InlineData("rewards-and-signs/coin", nameof(BackdropKind.Shop))]
    [InlineData("rewards-and-signs/gem", nameof(BackdropKind.Shop))]
    [InlineData("rewards-and-signs/opening-chest", nameof(BackdropKind.Shop))]
    [InlineData("rewards-and-signs/card-shine", nameof(BackdropKind.Shop))]
    [InlineData("water/mountain-lake", nameof(BackdropKind.Lake))]
    [InlineData("water/muddy-pond", nameof(BackdropKind.Lake))]
    [InlineData("water/swimming-pool", nameof(BackdropKind.Pool))]
    [InlineData("water/puddle", nameof(BackdropKind.Puddles))]
    [InlineData("water/light-under-water", nameof(BackdropKind.Pool))]
    [InlineData("water/gentle-sea", nameof(BackdropKind.Sea))]
    [InlineData("water/stormy-sea", nameof(BackdropKind.Sea))]
    [InlineData("water/quiet-river", nameof(BackdropKind.River))]
    [InlineData("water/rapids", nameof(BackdropKind.River))]
    [InlineData("water/waterfall", nameof(BackdropKind.River))]
    [InlineData("water/small-splash", nameof(BackdropKind.Pool))]
    [InlineData("water/large-splash", nameof(BackdropKind.Lake))]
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
            EffectFile file = Library.Read($"effects/{name}.json", EffectFile.Format);

            // A figure with a post, two figures and a row of bricks have no room there, a shop stays a shop, and water needs ground around it.
            bool isFor3D = file.Water is null && file.Theme != EffectTheme.Water && file.Views.Contains(EffectWorld.Space) && !TrainingScene.IsFor(file) && !DuelScene.IsFor(file) && !BrickScene.IsFor(file) && !ShopScene.IsFor(file);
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
    public void AShopEffectCanBeSeenInDepthOnlyWhenItHasA3DView()
    {
        Assert.Contains(BackdropKind.ShopRoom, FindBackdrops("rewards-and-signs/coin"));
        Assert.DoesNotContain(BackdropKind.ShopRoom, FindBackdrops("rewards-and-signs/card-shine"));
        Assert.DoesNotContain(BackdropKind.Shop, FindBackdrops("fire-and-blasts/campfire"));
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

    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(7.4f, 0f)]
    [InlineData(3.6f, 5f)]
    [InlineData(22f, 0f)]
    public void TheCameraGoesSoFarAwayThatAllOfAnEffectIsSeen(float height, float bottom)
    {
        CameraEntry entry = new() { Distance = 6f, Height = 2f, TargetHeight = 1f };

        CameraEntry fitting = SpaceView.Fit(entry, bottom, height);

        // Half of the height is seen under this angle from the middle of the picture.
        Vector3 camera = new(0f, fitting.Height, fitting.Distance);
        Vector3 view = Vector3.Normalize(new Vector3(0f, fitting.TargetHeight, 0f) - camera);
        Camera usual = new() { View = CameraView.Perspective };
        float half = usual.FieldOfView / 2f;
        Assert.All((float[])[bottom, bottom + height], end => Assert.InRange(FindAngle(end), 0f, half));

        float FindAngle(float end)
        {
            return MathF.Acos(Math.Clamp(Vector3.Dot(view, Vector3.Normalize(new Vector3(0f, end, 0f) - camera)), -1f, 1f));
        }
    }

    [Fact]
    public void TheHouseOfAFlatWorldHasARoofWallsAndOpenings()
    {
        const int PixelsPerUnit = 16;
        PropsEntry props = Library.Read("backdrops.json", BackdropsFile.Format).Props;

        Image picture = HousePicture.Paint(props, PixelsPerUnit);

        Assert.InRange(picture.Width, props.House.Width * PixelsPerUnit, props.House.Width * PixelsPerUnit * 1.3f);
        Assert.InRange(picture.Height, props.House.Height * PixelsPerUnit, props.House.Height * PixelsPerUnit * 1.5f);
        Color[] colors = [.. Enumerable.Range(0, picture.Width * picture.Height)
            .Select(index => picture.GetPixel(index % picture.Width, index / picture.Width)).Distinct()];

        // Two of the wall, two of the roof, the openings, the chimney, and nothing around it.
        Assert.Equal(7, colors.Length);
        Assert.Contains(colors, color => color.Alpha == 0f);
    }

    private static IReadOnlyList<BackdropKind> FindBackdrops(string name)
    {
        return EffectStage.FindBackdrops(Library.Read($"effects/{name}.json", EffectFile.Format));
    }
}
