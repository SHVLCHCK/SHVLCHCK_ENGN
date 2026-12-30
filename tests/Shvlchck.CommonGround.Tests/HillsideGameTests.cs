// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Hillside;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>What the frame does with what the hillside says: the list of the best times.</summary>
public sealed class HillsideGameTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheTimeOfTheHillsideGoesOnAtTheRestingPlaceAndBeginsAnewAtTheBottom()
    {
        using GameData data = GameFolder.CopyData(folder, "hillside", MakeSmall);
        using HeadlessGame<CommonGroundGame> game = Start(data, PlayerFiles.InMemory());
        HillsideCorner corner = (HillsideCorner)game.Game.Corner!;
        HillsideField field = corner.Field;
        game.Play("wait 60 steps");
        double before = field.SecondsOfClimb;
        Assert.Equal(1.0, before, 0.1);

        // The resting place is at the right, and the beetle that drives her off is at the left.
        game.Play("hold move-right for 90 steps");
        Assert.True(field.HasRested);
        game.Play("hold move-left for 300 steps\nwait 120 steps");
        Assert.True(field.IsOver);
        double atTheEnd = field.SecondsOfClimb;
        game.Play("wait 60 steps\npress throw");
        Assert.Equal(2, field.RunNumber);
        Assert.InRange(field.SecondsOfClimb, atTheEnd, atTheEnd + 0.1);

        while (!field.HasReachedGoal)
        {
            game.Play("hold move-right for 1 step");
            Assert.InRange(field.SecondsOfClimb, atTheEnd, atTheEnd + 10);
        }

        Assert.Equal(("hillside", field.SecondsOfClimb), (corner.Result!.List, corner.Result.Value));
        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Results, game.Game.Flow.Screen);
        game.Play("press menu-select\nwait 60 steps\npress throw\nwait 1 step");
        Assert.Null(corner.Result);
        Assert.InRange(field.SecondsOfClimb, 0, 0.1);
    }

    private static HeadlessGame<CommonGroundGame> Start(GameData? data, PlayerFiles files)
    {
        return HeadlessGame.Start(start => new CommonGroundGame(start, CornerList.Find("hillside")), data: data, playerFiles: files);
    }

    /// <summary>A small flat hillside with one beetle, where a single hit is enough.</summary>
    private static void MakeSmall(string file, JsonNode root)
    {
        if (file == "hillside/hillside.json")
        {
            string ground = new('#', 40);
            string air = new('.', 40);
            string marks = "....B.........S....C.........G".PadRight(40, '.');
            string[] rows = [.. Enumerable.Repeat(air, 14), marks, .. Enumerable.Repeat(ground, 6)];
            root["map"]!["rows"] = new JsonArray([.. rows.Select(row => JsonValue.Create(row))]);
            root["hero"]!["health"] = 1;
        }
    }
}
