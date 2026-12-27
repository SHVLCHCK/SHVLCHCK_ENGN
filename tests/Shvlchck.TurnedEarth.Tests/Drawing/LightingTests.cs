// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

/// <summary>Looks at pictures of the battles in their light.</summary>
public sealed class LightingTests
{
    /// <summary>The line and the character of a tile that nobody sees, so near that its lamp would shine on tiles that they see.</summary>
    private const string HiddenTile = "\"line\": 8, \"character\": 14";
    private const string SeenTile = "\"line\": 8, \"character\": 7";

    [Fact]
    public void ALampThatNobodyHasSeenDoesNotBetrayItself()
    {
        Image without = DrawNightWith("");
        Image hidden = DrawNightWith($$"""{ "thing": "lantern", "light": "lantern-light", {{HiddenTile}} }""");
        Image seen = DrawNightWith($$"""{ "thing": "lantern", "light": "lantern-light", {{SeenTile}} }""");

        Assert.Equal(0, BattlePictureTests.CountOtherPixels(without, hidden));
        Assert.True(MeasureBrightness(seen) > MeasureBrightness(without) * 1.02);
    }

    [Fact]
    public void TheKeyReadsTheLightAgain()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = Start(folder, "battles/mill.json");
        double before = MeasureBrightness(game.TakeScreenshot());

        folder.Replace("lighting.json", "\"light\": \"#5068b4\"", "\"light\": \"#10141c\"");
        game.Play("press read-data-again");

        Assert.True(MeasureBrightness(game.TakeScreenshot()) < before * 0.95);
    }

    [Fact]
    public void TheMorningIsBrighterThanTheNight()
    {
        using HeadlessGame<LightStage> game = StartStage("battles/mill.json");
        double night = MeasureBrightness(game.TakeScreenshot());

        game.Game.Clock.Step(TestFiles.Game.Lighting, hasWon: true, [], seconds: 100f);

        Assert.True(MeasureBrightness(game.TakeScreenshot()) > night * 1.5);
    }

    /// <summary>Night is blue, an area from before is gray, and one that nobody has seen is a pattern without any light.</summary>
    [Theory]
    [InlineData("battles/mill.json")]
    [InlineData("battles/burrow.json")]
    public void NightAndWhatWasSeenBeforeAndWhatIsHiddenLookDifferent(string battle)
    {
        using HeadlessGame<LightStage> game = StartStage(battle);
        Vector3 dark = MeasureColorOfMiddle(game.TakeScreenshot());

        game.Game.IsGray = true;
        game.Game.Show = tools => DrawTiles(tools, corner => tools.Things.Draw(tools.Frame, "remembered", corner, DrawLayer.Unseen));
        Vector3 before = MeasureColorOfMiddle(game.TakeScreenshot());

        game.Game.Show = tools => DrawTiles(tools, corner => tools.Things.DrawUnknown(tools.Frame, corner, tools.Light.UnknownBrightness));
        Vector3 hidden = MeasureColorOfMiddle(game.TakeScreenshot());

        Assert.True(MeasureColorfulness(dark) > 0.06, $"The dark is as gray as {dark}.");
        Assert.InRange(MeasureColorfulness(before), 0, 0.06);
        Assert.InRange(MeasureColorfulness(hidden), 0, 0.06);
        Assert.True(Vector3.Distance(dark, before) > 0.12f, $"The dark is {dark}, and what was seen before is {before}.");
        Assert.True(Vector3.Distance(dark, hidden) > 0.12f, $"The dark is {dark}, and what is hidden is {hidden}.");
        Assert.True(Vector3.Distance(before, hidden) > 0.12f, $"What was seen before is {before}, and what is hidden is {hidden}.");
    }

    [Fact]
    public void ACalmPictureNeverFlickers()
    {
        using HeadlessGame<LightStage> game = StartStage("battles/burrow.json");
        game.Game.Show = tools => tools.Light.DrawLamp(tools.Frame, "lantern-light", game.Game.Middle, number: 1, game.Game.Clock);
        Assert.True(CountPictures(game) > 5);

        game.Game.Clock.IsCalm = true;
        Assert.Equal(1, CountPictures(game));
    }

    [Fact]
    public void LightMakesNoGarbage()
    {
        using HeadlessGame<LightStage> game = StartStage("battles/burrow.json");
        LightClock clock = game.Game.Clock;
        game.Game.Show = tools => GarbageCheck.AssertMakesNone(() =>
        {
            clock.Step(TestFiles.Game.Lighting, hasWon: true, [], seconds: 0.1f);
            tools.Light.Use(tools.Frame, clock);
            tools.Light.DrawLamp(tools.Frame, "lantern-light", Vector2.Zero, number: 1, clock);
            tools.Light.DrawLamp(tools.Frame, "window-light", Vector2.Zero, number: 2, clock);
        });

        game.TakeScreenshot();
    }

    private static Image DrawNightWith(string decoration)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("look.json", "\"battles\": {", $$"""
            "battles": {
                "{{TestFiles.NightMap}}": { "place": "mill", "decorations": [{{decoration}}] },
            """);
        using HeadlessGame<TurnedEarthGame> game = Start(folder, TestFiles.NightMap);
        SideView view = game.Game.Desk.Commander.View;
        Assert.Equal(TileSight.Hidden, view.GetTile(new GridPlace(13, view.Rows - 8)).Sight);
        Assert.Equal(TileSight.Seen, view.GetTile(new GridPlace(6, view.Rows - 8)).Sight);
        game.Play("wait 10 steps");
        return game.TakeScreenshot();
    }

    private static HeadlessGame<TurnedEarthGame> Start(TemporaryGameFolder folder, string battle)
    {
        return HeadlessGame.Start(start => new TurnedEarthGame(start, battle), canTakeScreenshots: true, data: folder.Data);
    }

    private static HeadlessGame<LightStage> StartStage(string battle)
    {
        HeadlessGame<LightStage> game = HeadlessGame.Start(
            start => new LightStage(start, TestFiles.Read(TestFiles.GameFolder, battle)),
            canTakeScreenshots: true,
            screenSize: new ScreenSize(320, 240),
            data: GameData.OpenFolder(TestFiles.GameFolder));
        game.Game.Middle = new Vector2(6f, 7f);
        return game;
    }

    private static void DrawTiles(LightStage.Tools tools, Action<Vector2> draw)
    {
        for (int row = 0; row < 14; row++)
        {
            for (int column = 0; column < 20; column++)
            {
                draw(new Vector2(column, row));
            }
        }
    }

    /// <summary>Counts how many different pictures there are in half a second.</summary>
    private static int CountPictures(HeadlessGame<LightStage> game)
    {
        HashSet<double> pictures = [];

        for (int step = 0; step < 10; step++)
        {
            game.Game.Clock.Step(TestFiles.Game.Lighting, hasWon: false, [], seconds: 0.05f);
            pictures.Add(MeasureBrightness(game.TakeScreenshot()));
        }

        return pictures.Count;
    }

    private static double MeasureBrightness(Image picture)
    {
        Vector3 color = MeasureColor(picture, 0, 0, picture.Width, picture.Height);
        return (color.X + color.Y + color.Z) / 3f;
    }

    private static Vector3 MeasureColorOfMiddle(Image picture)
    {
        return MeasureColor(picture, picture.Width / 4, picture.Height / 4, picture.Width / 2, picture.Height / 2);
    }

    private static Vector3 MeasureColor(Image picture, int left, int top, int width, int height)
    {
        Vector3 sum = Vector3.Zero;

        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                Color pixel = picture.GetPixel(x, y);
                sum += new Vector3(pixel.Red, pixel.Green, pixel.Blue);
            }
        }

        return sum / (width * height);
    }

    /// <summary>Gives 0 for gray.</summary>
    private static double MeasureColorfulness(Vector3 color)
    {
        return MathF.Max(color.X, MathF.Max(color.Y, color.Z)) - MathF.Min(color.X, MathF.Min(color.Y, color.Z));
    }
}
