// 261230_code
// 261230_documentation
using System.Globalization;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>What the frame does with what the green says: its music, and the lists of the best results.</summary>
public sealed class GreenGameTests : IDisposable
{
    private const int StepsPerSecond = 60;
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheGreenGoesFromCalmToAFightToTheBadgerAndARoundGivesAPlace()
    {
        using GameData data = GameFolder.CopyData(folder, "green", ChangeRound);
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<CommonGroundGame> game = Start(data, files);
        GreenField field = ((GreenCorner)game.Game.Corner!).Field;
        List<string> moods = [];

        // A choice more is needed for easy, and a swing begins the round.
        game.Play("wait 30 steps\npress fewer\nwait 5 steps", Listen);
        Assert.Equal(["calm"], moods);
        game.Play("press swing", Listen);
        GreenPlayer player = new(field);

        for (int step = 0; step < 300 * StepsPerSecond && !field.IsWon; step++)
        {
            game.Play(Write(player.Choose()), Listen);
        }

        Assert.True(field.IsWon);
        Assert.Equal(["calm", "fight", "boss"], moods.Distinct());
        Assert.Equal("won", game.Game.Music.RequestedTune);

        // The player sees the end for a moment. Then the page opens, and the round goes no further behind it.
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        game.Play("wait 61 steps");
        Assert.Equal(GameScreen.Results, game.Game.Flow.Screen);
        Assert.Equal("The green, easy", game.Game.Flow.ResultsPage!.List.Name);
        Assert.Single(game.Game.Flow.ResultsPage.List.Lines);
        Assert.EndsWith("is the best time so far!", game.Game.Flow.ResultsPage.Message, StringComparison.Ordinal);
        Assert.StartsWith("Hearts left: ", game.Game.Flow.ResultsPage.List.Lines[0].Text, StringComparison.Ordinal);
        game.Play("press menu-select\nwait 120 steps");
        Assert.Equal((GameScreen.Playing, true), (game.Game.Flow.Screen, field.IsWon));

        // Another start still knows the result, and shows it from the title screen.
        using HeadlessGame<CommonGroundGame> later = HeadlessGame.Start(start => new CommonGroundGame(start), data: data, playerFiles: files);
        later.Play("wait 1 step");
        ChooseLine(later, MenuAction.Results);
        Assert.Equal(GameScreen.Results, later.Game.Flow.Screen);
        Assert.Single(later.Game.Flow.ResultsPage!.List.Lines);
        later.Play("press menu-right\nwait 1 step");
        Assert.Empty(later.Game.Flow.ResultsPage.List.Lines);
        later.Play("press menu-back\nwait 1 step");
        Assert.Equal(GameScreen.Title, later.Game.Flow.Screen);

        void Listen()
        {
            if (moods.Count == 0 || moods[^1] != game.Game.Music.Mood)
            {
                moods.Add(game.Game.Music.Mood);
            }
        }
    }

    [Fact]
    public void ANewVisitBeginsCalmAndThePauseIsQuieter()
    {
        using HeadlessGame<CommonGroundGame> game = Start(data: null, PlayerFiles.InMemory());
        game.Play("press more\npress more\nwait 1 step\npress swing\nwait 240 steps");
        Assert.Equal("fight", game.Game.Music.Mood);
        float playing = game.Game.Music.Volume;

        game.Play("press pause\nwait 30 steps");
        Assert.True(game.Game.Music.Volume < playing);

        // The last line of the pause menu is the title screen.
        game.Play("press menu-up\npress menu-select\nwait 2 steps");
        Assert.Equal((GameScreen.Title, "menus"), (game.Game.Flow.Screen, game.Game.Music.Place));
        game.Play("press menu-down\npress menu-up\npress menu-select\nwait 2 steps");
        Assert.Equal((GameScreen.Playing, "calm"), (game.Game.Flow.Screen, game.Game.Music.Mood));
    }

    [Fact]
    public void ARoundThatBeginsAgainForgetsTheChoice()
    {
        using HeadlessGame<CommonGroundGame> game = Start(data: null, PlayerFiles.InMemory());
        game.Play("press more\nwait 1 step");
        Assert.Equal("hard", ((GreenCorner)game.Game.Corner!).Field.Choice.Difficulty);
        game.Play("press pause\nwait 1 step");
        ChooseLine(game, MenuAction.Again);
        Assert.Equal("normal", ((GreenCorner)game.Game.Corner).Field.Choice.Difficulty);
    }

    private static HeadlessGame<CommonGroundGame> Start(GameData? data, PlayerFiles files)
    {
        return HeadlessGame.Start(start => new CommonGroundGame(start, CornerList.Find("green")), data: data, playerFiles: files);
    }

    private static void ChooseLine(HeadlessGame<CommonGroundGame> game, MenuAction action)
    {
        GameFolder.SelectLine(game.Game.Flow, action, () => game.Play("press menu-down"));
        game.Play("press menu-select\nwait 2 steps");
    }

    /// <summary>Writes a wish as the keys for it, because the whole game is played here and not only the rules.</summary>
    private static string Write(GreenWish wish)
    {
        List<string> keys = [];
        Add("move-right", wish.Way.X);
        Add("move-left", -wish.Way.X);
        Add("move-up", wish.Way.Y);
        Add("move-down", -wish.Way.Y);

        if (wish.IsSwinging)
        {
            keys.Add("swing");
        }

        if (wish.IsRolling)
        {
            keys.Add("roll");
        }

        return keys.Count == 0 ? "wait 1 step" : $"hold {string.Join(" and ", keys)} for 1 step";

        void Add(string action, float strength)
        {
            if (strength > 0.01f)
            {
                keys.Add($"{action} at {Math.Min(strength, 1f).ToString("0.###", CultureInfo.InvariantCulture)}");
            }
        }
    }

    /// <summary>A round with one wave of rats and the badger, and a heroine whom nobody drives off.</summary>
    private static void ChangeRound(string file, JsonNode root)
    {
        if (file == "green/green.json")
        {
            root["heroine"]!["health"] = 1000;
        }
        else if (file == "green/waves.json")
        {
            JsonArray waves = root["waves"]!.AsArray();
            root["waves"] = new JsonArray(waves[0]!.DeepClone(), waves[^1]!.DeepClone());
        }
    }
}
