// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.PaintedPlaces.Tests;

/// <summary>The file with a painting that lives, what is wrong in it, and what the painting does in a window.</summary>
public sealed class PaintedViewTests : IDisposable
{
    private const int StepsPerSecond = 60;

    private const string Usual = """
        {
          "formatVersion": 1,
          "painting": "painting.png", "guide": "guide.png",
          "focus": { "left": 0.5, "top": 0.1, "right": 0.9, "bottom": 0.8 },
          "motion": { "zoom": 1.1, "way": 0.01, "seconds": 20, "follow": 0.01, "secondsOfFollow": 0.5, "depth": 1 },
          "look": { "lights": [ { "x": 0.5, "y": 0.5, "width": 0.1, "height": 0.1, "color": "#ffffff", "least": 0, "most": 1, "seconds": 5 } ] },
          "secondsOfRound": 20,
          "things": [
            {
              "file": "thing.png", "x": 0.7, "y": 0.3, "height": 0.2, "depth": 0.5,
              "breaks": { "material": "clay", "pieces": 8, "reach": 0.5, "turn": 40, "whole": [ { "from": 5, "until": 15, "seconds": 2 } ], "sideColor": "#ffffff" }
            },
            {
              "file": "thing.png", "x": 0.7, "y": 0.3, "height": 0.1, "depth": 0.6,
              "frames": [ { "x": 0, "y": 0, "width": 10, "height": 20 }, { "x": 10, "y": 0, "width": 10, "height": 20 } ],
              "opens": [ { "from": 8, "until": 12, "seconds": 1 } ]
            }
          ],
          "air": [
            {
              "from": { "left": 0, "top": 0.8, "right": 1, "bottom": 1.1 }, "depth": 0.9,
              "look": { "color": "#ffaa55", "size": 0.01, "seconds": 2, "spread": 0, "speed": 0, "upwardSpeed": 0.05, "gravity": 0, "perSecond": 30 }
            }
          ]
        }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();

    public PaintedViewTests()
    {
        new Image(160, 90).SavePng(folder.PathTo("painting.png"));
        new Image(80, 45).SavePng(folder.PathTo("guide.png"));
        new Image(20, 20).SavePng(folder.PathTo("thing.png"));
    }

    public void Dispose()
    {
        ((IDisposable)graphics).Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PaintedViewFile.Format.CreateSchema(), "schemas/painted-view.schema.json"));
    }

    [Theory]
    [InlineData("\"left\": 0.5, \"top\": 0.1, \"right\": 0.9", "\"left\": 0.95, \"top\": 0.1, \"right\": 0.9", "The right side is left of the left one.")]
    [InlineData("\"bottom\": 0.8", "\"bottom\": 0.05", "The lower side is above the upper one.")]
    [InlineData("\"zoom\": 1.1", "\"zoom\": 1.05", "Make 'zoom' at least 1.087")]
    [InlineData("\"zoom\": 1.1, \"way\": 0.01", "\"zoom\": 2, \"way\": 0.1", "Near things would move too far")]
    [InlineData("{ \"x\": 10, \"y\": 0, \"width\": 10, \"height\": 20 }", "{ \"x\": 15, \"y\": 0, \"width\": 10, \"height\": 20 }", "This part is not inside 'thing.png', which is 20 pixels wide and 20 high.")]
    [InlineData("{ \"x\": 10, \"y\": 0, \"width\": 10, \"height\": 20 }", "{ \"x\": 10, \"y\": 0, \"width\": 5, \"height\": 20 }", "This part has another size than the first one.")]
    [InlineData("\"opens\": [ { \"from\": 8, \"until\": 12, \"seconds\": 1 } ]", "\"tint\": \"#ffffff\"", "Say with 'opens' when it is open.")]
    [InlineData("\"from\": 8, \"until\": 12, \"seconds\": 1", "\"from\": 8, \"until\": 9, \"seconds\": 1", "It has no time to come and to go.")]
    [InlineData("\"from\": 5, \"until\": 15", "\"from\": 5, \"until\": 25", "The round is over after 20 seconds.")]
    public void EachMistakeIsFoundWithItsPlace(string right, string wrong, string message)
    {
        Assert.Contains(right, Usual, StringComparison.Ordinal);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(Usual.Replace(right, wrong, StringComparison.Ordinal)));

        Assert.Contains(message, mistake.Message, StringComparison.Ordinal);
        Assert.Matches(@"^SHV40002: view\.json, line \d+, column \d+: ", mistake.Message);
    }

    /// <summary>Whatever the shape of the window is, the view never shows the edge of the painting, and the focus is in sight.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1280, 800)]
    [InlineData(2560, 1080)]
    [InlineData(1024, 1024)]
    [InlineData(600, 1000)]
    public void ThePaintingFillsEveryWindow(int width, int height)
    {
        ScreenSize screen = new(width, height);
        using PaintedView view = Load();

        for (int moment = 0; moment < 400; moment++)
        {
            view.Step(new Vector2(moment % 3 - 1, moment % 2));
            Vector2 moved = view.FindMoved(view.Seconds, blend: 1f);
            Vector2 upperLeft = view.FindOnScreen(Vector2.Zero, screen);
            Vector2 lowerRight = view.FindOnScreen(Vector2.One, screen);
            float pixels = lowerRight.Y - upperLeft.Y;

            // Near things are moved as far again, to the other side.
            Vector2 farthest = Vector2.Abs(moved) * 2f * pixels;
            Assert.True(upperLeft.X + farthest.X <= 0.01f && upperLeft.Y + farthest.Y <= 0.01f, $"{upperLeft} with {moved} leaves a gap.");
            Assert.True(lowerRight.X - farthest.X >= width - 0.01f && lowerRight.Y - farthest.Y >= height - 0.01f, $"{lowerRight} with {moved} leaves a gap.");
        }

        Vector2 focus = view.FindOnScreen(new Vector2(0.7f, 0.45f), screen);
        Assert.InRange(focus.X, 0f, width);
        Assert.InRange(focus.Y, 0f, height);
    }

    [Fact]
    public void TheViewFollowsTheMouseSoftlyButNotForCalmPictures()
    {
        using PaintedView view = Load();
        using PaintedView other = Load();
        view.Step(Vector2.UnitX);
        other.Step();
        float first = view.FindMoved(0.0, blend: 1f).X - other.FindMoved(0.0, blend: 1f).X;

        for (int step = 0; step < 5 * StepsPerSecond; step++)
        {
            view.Step(Vector2.UnitX);
        }

        Assert.InRange(first, 0f, 0.002f);
        Assert.Equal(0.01f, view.FindMoved(0.0, blend: 1f).X - other.FindMoved(0.0, blend: 1f).X, 0.0002f);
        view.IsCalm = true;
        Assert.Equal(Vector2.Zero, view.FindMoved(3.0, blend: 1f));
    }

    [Theory]
    [InlineData(0f, 0f, -1f, 1f)]
    [InlineData(100f, 50f, 0f, 0f)]
    [InlineData(500f, 100f, 1f, -1f)]
    public void TheMouseTellsWhereTheViewLooks(float x, float y, float aside, float up)
    {
        Assert.Equal(new Vector2(aside, up), PaintedView.FindLook(new Vector2(x, y), new ScreenSize(200, 100)));
        Assert.Equal(Vector2.Zero, PaintedView.FindLook(mouse: null, new ScreenSize(200, 100)));
    }

    /// <summary>A player who opens the game sees sparks at once, and fewer with calm pictures.</summary>
    [Fact]
    public void SparksFlyFromTheFirstPictureOn()
    {
        using PaintedView view = Load();
        using PaintedView calm = Load();
        int first = view.Air[0].Cloud.Count;
        calm.IsCalm = true;

        for (int step = 0; step < 4 * StepsPerSecond; step++)
        {
            view.Step();
            calm.Step();
        }

        Assert.InRange(first, 30, 80);
        Assert.InRange(view.Air[0].Cloud.Count, 30, 80);
        Assert.InRange(calm.Air[0].Cloud.Count, 10, 30);
        view.Restart();
        Assert.Equal(0.0, view.Seconds);
    }

    [Theory]
    [InlineData(4f, 0f)]
    [InlineData(5f, 0f)]
    [InlineData(6f, 0.5f)]
    [InlineData(7f, 1f)]
    [InlineData(13f, 1f)]
    [InlineData(14.5f, 0.25f)]
    [InlineData(16f, 0f)]
    public void AMomentComesAndGoes(float second, float expected)
    {
        Assert.Equal(expected, ViewRound.FindShare([new ViewMoment { From = 5f, Until = 15f, Seconds = 2f }], second), 0.001f);
    }

    [Fact]
    public void EachFrameShowsOnTheWayToOpen()
    {
        int[] frames = [.. Enumerable.Range(0, 101).Select(part => ViewRound.FindFrame(part / 100f, count: 5))];

        Assert.Equal([0, 1, 2, 3, 4], frames.Distinct());
        Assert.Equal(frames.Order(), frames);
    }

    /// <summary>The pieces come home without a jump, and are exactly in their places when the thing is whole.</summary>
    [Fact]
    public void PiecesComeTogetherWithoutAJump()
    {
        ViewBreaks breaks = new() { Material = BreakMaterial.Clay, Pieces = 8, Reach = 0.5f, Turn = 40f, Whole = [], SideColor = Color.White };
        Vector2 before = FindOffset(whole: 0f);
        Assert.True(before.Length() > 0.05f);

        for (int step = 1; step <= 300; step++)
        {
            Vector2 now = FindOffset(step / 300f);
            Assert.True(Vector2.Distance(before, now) < 0.003f);
            before = now;
        }

        Assert.Equal((Vector2.Zero, 0f), ViewRound.FindPiece(breaks, new Vector2(0.9f), new Vector2(0.05f, 0.02f), height: 0.2f, whole: 1f, seconds: 3.0));

        Vector2 FindOffset(float whole)
        {
            return ViewRound.FindPiece(breaks, new Vector2(0.9f), new Vector2(0.05f, 0.02f), height: 0.2f, whole, seconds: 3.0).Offset;
        }
    }

    private PaintedView Load(string contents = Usual)
    {
        File.WriteAllText(folder.PathTo("view.json"), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return PaintedView.Load(data, "view.json", graphics, StepsPerSecond);
    }
}
