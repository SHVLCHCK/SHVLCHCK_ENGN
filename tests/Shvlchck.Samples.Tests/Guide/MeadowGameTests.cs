// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for fights and crowds.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class MeadowGameTests : IDisposable
{
    /// <summary>Goes through the gap below the wall in the middle.</summary>
    private const string WalkToTheBoar = "hold move-down for 18 steps\nhold move-right for 80 steps\nhold move-up for 20 steps";

    private readonly GuideGameData folder = new("meadow-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AllRatsComeAndASwingDrivesThemOff()
    {
        using HeadlessGame<MeadowGame> game = Start();
        game.Play("wait 300 steps");
        Assert.Equal((7, 0), (Read(game, "rats"), Read(game, "beatenRats")));

        game.Play(string.Concat(Enumerable.Repeat(
            "press move-right\npress swing\nwait 30 steps\npress move-left\npress swing\nwait 30 steps\n", 20)));

        Assert.Equal((0, 7), (Read(game, "rats"), Read(game, "beatenRats")));
    }

    [Fact]
    public void TheBoarNoticesTheHeroAndChargesAfterAWarning()
    {
        using HeadlessGame<MeadowGame> game = Start();
        game.Play(WalkToTheBoar);
        List<string> moves = [];

        for (int step = 0; step < 1200 && Read(game, "health") == 5; step++)
        {
            game.Play("wait 1 step");
            moves.Add(ReadBoar(game));
        }

        Assert.Equal(4, Read(game, "health"));
        int warned = moves.FindIndex(state => state.Contains("warn", StringComparison.Ordinal));
        int charged = moves.FindIndex(state => state.Contains("dash", StringComparison.Ordinal));
        Assert.InRange(charged - warned, 40, 60);
    }

    [Fact]
    public void TheWarningAndTheBoxesCanBeSeen()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<MeadowGame> game = Start(canTakeScreenshots: true, showsBoxes: true);
            game.Play(WalkToTheBoar);

            for (int step = 0; step < 600 && !ReadBoar(game).Contains("\"warn\"", StringComparison.Ordinal); step++)
            {
                game.Play("wait 1 step");
            }

            game.Play("wait 35 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("MeadowBoxes.png", picture);
    }

    [Fact]
    public void AHeroWhoOnlyStandsLosesAndBeginsAgain()
    {
        using HeadlessGame<MeadowGame> game = Start();
        game.Play(WalkToTheBoar);
        int least = 5;

        for (int look = 0; look < 300 && (least > 0 || Read(game, "health") < 5); look++)
        {
            game.Play("wait 20 steps");
            least = Math.Min(least, Read(game, "health"));
        }

        Assert.Equal((0, 5, 7), (least, Read(game, "health"), Read(game, "rats")));
    }

    [Fact]
    public void TheMeadowLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<MeadowGame> game = Start(canTakeScreenshots: true);
            game.Play("wait 200 steps\npress move-right\npress swing\nwait 8 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Meadow.png", picture);
    }

    private HeadlessGame<MeadowGame> Start(bool canTakeScreenshots = false, bool showsBoxes = false)
    {
        return HeadlessGame.Start(
            start => new MeadowGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data, showsBoxes: showsBoxes);
    }

    private static string ReadBoar(HeadlessGame<MeadowGame> game)
    {
        JsonArray fighters = JsonNode.Parse(game.GetState().ToJson())!["fight"]!["fighters"]!.AsArray();
        return fighters.Single(fighter => (string?)fighter!["name"] == "boar")!.ToJsonString();
    }

    private static int Read(HeadlessGame<MeadowGame> game, string name)
    {
        return (int)JsonNode.Parse(game.GetState().ToJson())![name]!;
    }
}
