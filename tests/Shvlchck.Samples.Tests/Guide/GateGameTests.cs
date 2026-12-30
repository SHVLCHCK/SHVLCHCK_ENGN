// 261230_code
// 261230_documentation
using System.Globalization;
using System.Text.Json.Nodes;
using Shvlchck.Engine;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for battles in turns.</summary>
public sealed class GateGameTests : IDisposable
{
    private const string WaitForAnswer = "wait 30 steps";
    private readonly GuideGameData folder = new("gate-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePlayerSeesWhatABlowWillDoBeforeItHappens()
    {
        using HeadlessGame<GateGame> game = Start();
        JsonNode state = WaitForAWolfInReach(game);
        JsonNode effect = state["effects"]!.AsArray().First(one => (string?)one!["fighter"] == "wolf")!;
        int healthBefore = CountHealthOfWolves(state);
        Assert.Equal(healthBefore, CountHealthOfWolves(Read(game)));

        game.Play("press choose\nwait 60 steps");

        Assert.True(CountHealthOfWolves(Read(game)) < healthBefore, effect.ToJsonString());
    }

    [Fact]
    public void WhoeverHitsWhoComesNearHoldsTheGate()
    {
        using HeadlessGame<GateGame> game = Start();

        for (int blows = 0; blows < 40 && (string?)Read(game)["battle"]!["end"] == "none"; blows++)
        {
            WaitForAWolfInReach(game);
            game.Play("press choose\nwait 60 steps");
        }

        Assert.Contains((string?)Read(game)["battle"]!["end"], new[] { "heldOut", "enemiesAreOut" });
    }

    [Fact]
    public void AWolfThatComesLaterArrivesInItsRound()
    {
        using HeadlessGame<GateGame> game = Start();

        for (int waits = 0; waits < 200 && (int)Read(game)["battle"]!["round"]! < 4; waits++)
        {
            game.Play($"press end-turn\n{WaitForAnswer}");
        }

        Assert.Equal(3, Read(game)["battle"]!["fighters"]!.AsArray().Count(IsWolfOnMap));
    }

    private HeadlessGame<GateGame> Start()
    {
        return HeadlessGame.Start(start => new GateGame(start), data: folder.Data);
    }

    /// <summary>Points at every wolf with everybody, and ends the turn when nobody reaches one.</summary>
    private static JsonNode WaitForAWolfInReach(HeadlessGame<GateGame> game)
    {
        for (int turns = 0; turns < 20; turns++)
        {
            for (int person = 0; person < 2; person++)
            {
                foreach (JsonNode? wolf in Read(game)["battle"]!["fighters"]!.AsArray().Where(IsWolfOnMap))
                {
                    game.Play($"{PointAt((int)wolf!["column"]!, (int)wolf["row"]!)}\nwait 1 step");
                    JsonNode state = Read(game);

                    if ((string?)state["refusal"] == "none" && state["effects"]!.AsArray().Any(effect => (string?)effect!["fighter"] == "wolf"))
                    {
                        return state;
                    }
                }

                game.Play("press next-person\nwait 1 step");
            }

            if ((string?)Read(game)["battle"]!["end"] != "none")
            {
                break;
            }

            game.Play($"press end-turn\n{WaitForAnswer}");

            for (int waits = 0; waits < 40 && (string?)Read(game)["battle"]!["turn"] == "enemies"; waits++)
            {
                game.Play(WaitForAnswer);
            }
        }

        return Read(game);
    }

    private static string PointAt(int column, int row)
    {
        // 12 tiles are 1280 pixels wide, and the middle of the map is in the middle of the picture.
        const float Pixels = 1280f / 12f;
        float x = 640f + ((column + 0.5f - 6f) * Pixels);
        float y = 360f - ((row + 0.5f - 2.5f) * Pixels);
        return string.Create(CultureInfo.InvariantCulture, $"move mouse to {x:F0} {y:F0}");
    }

    private static bool IsWolfOnMap(JsonNode? fighter)
    {
        return (string?)fighter!["name"] == "wolf" && fighter["column"] is not null;
    }

    private static int CountHealthOfWolves(JsonNode state)
    {
        return state["battle"]!["fighters"]!.AsArray().Where(fighter => (string?)fighter!["name"] == "wolf").Sum(wolf => (int)wolf!["health"]!);
    }

    private static JsonNode Read(HeadlessGame<GateGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
