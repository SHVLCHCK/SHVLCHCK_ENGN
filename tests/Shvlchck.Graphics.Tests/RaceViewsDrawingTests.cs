// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Races;
using Shvlchck.RaceViews;
using Shvlchck.RaceViews.Tests;
using Shvlchck.Roads;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

/// <summary>The track map and the speed dial, which are drawn in the exact size of the window.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class RaceViewsDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private static readonly RaceTrack Track = new(
        RoadBuilder.Build(RoadPlans.Rectangle, RoadPlans.Settings),
        new TrackSettings { StartPoint = "a", StartMeters = 20f, Checkpoints = 4, CheckpointReach = 5f, WrongWaySpeed = 3f, WrongWaySeconds = 1f },
        getFriction: _ => 1f);

    /// <summary>The road, the start line and the dots are at the lower left, in two windows with one map.</summary>
    [Fact]
    public void TheMapIsAtTheLowerLeftInEveryWindow()
    {
        using TrackMap map = new(Track, TestLooks.Map, Device);

        foreach (ScreenSize window in (ScreenSize[])[new(1280, 720), new(640, 360)])
        {
            float scale = window.Width / 1280f;
            Image empty = Draw(window, () => { });
            Image picture = Draw(window, () =>
            {
                map.Draw(Frame);
                map.DrawDot(Frame, Track.Line.GetPlace(150f).Center, new Color(0f, 1f, 0f));
                map.DrawDot(Frame, Track.Line.GetPlace(300f).Center, new Color(0f, 0f, 1f), isPlayer: true);
            });

            // Nothing is drawn outside of the margin and the size.
            (Vector2 low, Vector2 high) = FindChanges(empty, picture);
            Assert.InRange(low.X, (26f * scale) - 2f, (32f * scale) + 2f);
            Assert.InRange(window.Height - high.Y, (26f * scale) - 2f, (32f * scale) + 2f);
            Assert.InRange(high.X - low.X, 176f * scale, 192f * scale);

            Assert.True(Has(picture, color => color.Green > 0.9f && color.Red < 0.1f), "There is no green dot.");
            Assert.True(Has(picture, color => color.Blue > 0.9f && color.Red < 0.1f && color.Green < 0.1f), "There is no blue dot.");
            Assert.True(Has(picture, color => color.Red > 0.9f && color.Green is > 0.4f and < 0.6f && color.Blue < 0.1f), "There is no start line.");
        }
    }

    [Fact]
    public void TheDialHasItsNumberAndItsNeedleGoesAround()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games/Spaces/src/data"));
        using Font font = Font.Load(data, "fonts/plain.json", Device);
        using SpeedDial dial = new(TestLooks.Dial, font, Device);
        ScreenSize window = new(1280, 720);
        Image slow = Draw(window, () => dial.Draw(Frame, speed: 0f, gear: 1));
        Image fast = Draw(window, () => dial.Draw(Frame, speed: 160f / 3.6f, gear: 4));

        Assert.True(FindNeedle(slow).X < 1170f - 30f);
        Assert.True(FindNeedle(fast).X > 1170f + 30f);
        Assert.Equal(new Color(0f, 0f, 1f), slow.GetPixel(1170, 610 + 82));
        Assert.True(Has(slow, color => color.Red > 0.9f && color.Green < 0.1f && color.Blue < 0.1f), "There is no mark for a high speed.");
    }

    [Fact]
    public void TooManyMarksAreRefused()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games/Spaces/src/data"));
        using Font font = Font.Load(data, "fonts/plain.json", Device);
        ArgumentException mistake = Assert.Throws<ArgumentException>(
            () => new SpeedDial(TestLooks.Dial with { MostSpeed = 100000f, MarkStep = 1f }, font, Device));
        Assert.Contains("'markStep'", mistake.Message, StringComparison.Ordinal);
    }

    private Image Draw(ScreenSize window, Action draw)
    {
        Frame.Begin(blend: 1f, window);
        Frame.UseCamera(new Camera { ViewHeight = Size });
        draw();
        using ImageRenderer renderer = CreateRenderer(window, hasSmoothEdges: false);
        return renderer.Draw(Frame);
    }

    private static (Vector2 Low, Vector2 High) FindChanges(Image before, Image after)
    {
        Vector2[] changed = [.. GetPixels(after).Where(pixel => before.GetPixel((int)pixel.X, (int)pixel.Y) != after.GetPixel((int)pixel.X, (int)pixel.Y))];
        return (changed.Aggregate(Vector2.Min), changed.Aggregate(Vector2.Max));
    }

    /// <summary>The middle of everything yellow.</summary>
    private static Vector2 FindNeedle(Image picture)
    {
        Vector2[] yellow =
        [
            .. GetPixels(picture).Where(pixel =>
                picture.GetPixel((int)pixel.X, (int)pixel.Y) is { Red: > 0.9f, Green: > 0.9f, Blue: < 0.1f }),
        ];
        return yellow.Aggregate(Vector2.Zero, (sum, pixel) => sum + pixel) / yellow.Length;
    }

    private static bool Has(Image picture, Func<Color, bool> isRight)
    {
        return GetPixels(picture).Any(pixel => isRight(picture.GetPixel((int)pixel.X, (int)pixel.Y)));
    }

    private static IEnumerable<Vector2> GetPixels(Image picture)
    {
        return Enumerable.Range(0, picture.Width * picture.Height).Select(index => new Vector2(index % picture.Width, index / picture.Width));
    }
}
