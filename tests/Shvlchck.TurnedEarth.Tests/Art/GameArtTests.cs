// 261228_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;
using Shvlchck.PixelArt.Files;
using Shvlchck.PixelArt.Figures;
using Shvlchck.PixelArt.Scenery;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnedEarth.Tests.Art;

/// <summary>All pictures of the game come from text files, and everybody can tell them apart.</summary>
public sealed class GameArtTests
{
    private const int TileSize = 32;

    public static TheoryData<string> Figures { get; } =
    [
        "badger", "baker", "beekeeper", "bees", "boar", "cloud", "grandmother", "great-mound", "mound", "rat", "smith", "spit", "toad",
    ];

    [Fact]
    public void EveryFigureIsTested()
    {
        Assert.Equal(Figures.Select(row => row.Data), ArtPictures.Figures.Keys);
        Assert.Equal(["heroine"], ArtPictures.Hero.Keys);
    }

    [Theory]
    [MemberData(nameof(Figures))]
    public void EveryFigureMatchesItsTextFileAndIsWhole(string name)
    {
        AssertIsSavedAndWhole(name, ArtPictures.Figures[name]);
    }

    [Fact]
    public void TheHeroineMatchesHerTextFilesAndIsWhole()
    {
        AssertIsSavedAndWhole("heroine", ArtPictures.Hero["heroine"]);
    }

    [Fact]
    public void TheWorldMatchesItsTextFiles()
    {
        ArtPictures.AssertIsSaved(ArtPictures.World.Grounds.Picture, "art/grounds.png");
        ArtPictures.AssertIsSaved(ArtPictures.World.Things.Picture, "art/things.png");
        ArtPictures.AssertIsSaved(WorldText.Write(ArtPictures.World.Grounds), "world/grounds.json");
        ArtPictures.AssertIsSaved(WorldText.Write(ArtPictures.World.Things), "world/things.json");
    }

    /// <summary>
    /// Whoever sees red and green alike still sees what is bright and what is dark. So all marks have to differ without any color.
    /// </summary>
    [Fact]
    public void MarksDifferWithoutTheirColors()
    {
        string[] marks = ["mark-reach", "mark-target", "mark-special", "mark-dig", "mark-danger", "mark-push", "mark-announced"];

        AssertDifferWithoutColors(marks, smallestDifference: 0.06);
        AssertDifferWithoutColors(["ring-villager", "ring-raider"], smallestDifference: 0.06);
        AssertDifferWithoutColors(["heart", "heart-lost", "heart-threatened"], smallestDifference: 0.06);
        AssertDifferWithoutColors(
            ["state-dazed", "state-stuck", "state-held", "state-slowed", "state-came-unseen"], smallestDifference: 0.04);
    }

    /// <summary>Night is dark. What nobody sees now is gray instead, and as bright as before.</summary>
    [Fact]
    public void WhatNobodySeesIsGrayAndNotDark()
    {
        Image picture = ArtPictures.World.Things.Picture;
        SheetPlace tree = ArtPictures.World.Things.Places["tree"];
        ThingArt art = ArtPictures.World.Things.Art["tree"];
        Image gray = GrayCopy.Create(picture);
        Color[] before = [.. ArtPictures.ListPixels(picture, tree.X, tree.Y, art.Width, art.Height).Where(pixel => pixel.Alpha == 1f)];
        Color[] after = [.. ArtPictures.ListPixels(gray, tree.X, tree.Y, art.Width, art.Height).Where(pixel => pixel.Alpha == 1f)];

        Assert.All(after, pixel => Assert.InRange(Math.Abs(pixel.Red - pixel.Green) + Math.Abs(pixel.Green - pixel.Blue), 0f, 0.1f));
        Assert.True(after.Average(GetBrightness) >= before.Average(GetBrightness) * 0.9);

        SheetPlace unknown = ArtPictures.World.Things.Places["unknown"];
        Assert.InRange(ArtPictures.ListPixels(picture, unknown.X, unknown.Y, TileSize, TileSize).Average(GetBrightness), 0.3, 0.6);
    }

    /// <summary>When a record of a text file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (ColorsFile.Format.CreateSchema(), "games/prototypes/TurnedEarth/art/schemas/colors.schema.json"),
            (PuppetFile.Format.CreateSchema(), "games/prototypes/TurnedEarth/art/schemas/puppet.schema.json"),
            (MotionFile.Format.CreateSchema(), "games/prototypes/TurnedEarth/art/schemas/motion.schema.json"),
            (FigureFile.Format.CreateSchema(), "games/prototypes/TurnedEarth/art/schemas/figure.schema.json"),
            (GroundsFile.Format.CreateSchema(), "games/prototypes/TurnedEarth/art/schemas/grounds.schema.json"),
            (ThingsFile.Format.CreateSchema(), "games/prototypes/TurnedEarth/art/schemas/things.schema.json"));
    }

    private static double GetBrightness(Color color)
    {
        return (0.3 * color.Red) + (0.59 * color.Green) + (0.11 * color.Blue);
    }

    private static void AssertDifferWithoutColors(string[] names, double smallestDifference)
    {
        double[][] pictures = [.. names.Select(DrawOnGray)];

        for (int first = 0; first < names.Length; first++)
        {
            for (int second = first + 1; second < names.Length; second++)
            {
                double difference = pictures[first].Zip(pictures[second], (one, other) => Math.Abs(one - other)).Average();
                Assert.True(difference >= smallestDifference, $"{names[first]} and {names[second]} differ only by {difference:0.000} without colors.");
            }
        }
    }

    /// <summary>Gives the brightness of each pixel of a thing on a gray ground.</summary>
    private static double[] DrawOnGray(string name)
    {
        const double Ground = 0.45;
        ThingSheet things = ArtPictures.World.Things;
        (SheetPlace place, ThingArt art) = (things.Places[name], things.Art[name]);
        return
        [
            .. ArtPictures.ListPixels(things.Picture, place.X, place.Y, art.Width, art.Height)
                .Select(pixel => (GetBrightness(pixel) * pixel.Alpha) + (Ground * (1 - pixel.Alpha))),
        ];
    }

    /// <summary>A tail that is cut off at the edge of a frame looks broken, and not every graphics card can load a larger picture.</summary>
    private static void AssertIsSavedAndWhole(string name, MotionSheet sheet)
    {
        const int MostPixels = 8192;
        ArtPictures.AssertIsSaved(sheet.Picture, $"art/{name}.png");
        ArtPictures.AssertIsSaved(AnimationText.Write(sheet, name), $"animations/{name}.json");
        Assert.InRange(sheet.Picture.Width, 1, MostPixels);
        Assert.InRange(sheet.Picture.Height, 1, MostPixels);
        (int width, int height) = (sheet.Frame.Width, sheet.Frame.Height);

        for (int y = 0; y < sheet.Picture.Height; y++)
        {
            for (int x = 0; x < sheet.Picture.Width; x++)
            {
                bool isAtEdge = x % width == 0 || x % width == width - 1 || y % height == 0 || y % height == height - 1;

                if (isAtEdge && sheet.Picture.GetPixel(x, y).Alpha != 0f)
                {
                    Assert.Fail($"The pixel {x}, {y} of art/{name}.png is cut off.");
                }
            }
        }
    }
}
