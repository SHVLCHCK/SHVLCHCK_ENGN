// 270101_code
// 270101_documentation
// Only with the pictures.
using System.Text.Json.Nodes;
using Shvlchck.Engine;
using Shvlchck.Games.Blank;

namespace Shvlchck.Blank.Tests;

public sealed class VillageTests
{
    [Fact]
    public void ThePlayerWalksAndStopsAtTheWall()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start("play");
        float begin = FindX(game);
        Assert.Equal("stand", FindMovement(game));

        game.Play("hold move-left for 30 steps");
        Assert.True(FindX(game) < begin - 1f);
        Assert.Equal("walk", FindMovement(game));

        game.Play("hold move-left for 600 steps");
        Assert.InRange(FindX(game), 1f, 2f);
    }

    private static string FindMovement(HeadlessGame<BlankGame> game)
    {
        return (string)JsonNode.Parse(game.GetState().ToJson())!["movement"]!;
    }

    private static float FindX(HeadlessGame<BlankGame> game)
    {
        return (float)JsonNode.Parse(game.GetState().ToJson())!["player"]!["x"]!;
    }
}
