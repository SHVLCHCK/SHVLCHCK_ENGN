// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Engine;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for running, jumping and shooting.</summary>
public sealed class RidgeGameTests : IDisposable
{
    private const string JumpOntoTheRidge = "hold move-right for 50 steps\nhold move-right and jump for 25 steps\nhold move-right for 20 steps";

    private readonly GuideGameData folder = new("ridge-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TwoStonesDriveTheBeetleOff()
    {
        using HeadlessGame<RidgeGame> game = Start();

        game.Play(JumpOntoTheRidge);

        for (int throws = 0; throws < 40 && CountEnemies(game) > 0; throws++)
        {
            game.Play("press move-right\npress throw\nwait 16 steps\npress move-left\npress throw\nwait 16 steps");
        }

        Assert.Equal(0, CountEnemies(game));
    }

    [Fact]
    public void AStoneCanBeThrownWhileRunningAndInTheAir()
    {
        using HeadlessGame<RidgeGame> game = Start();
        game.Play("hold move-right for 10 steps\nhold move-right and jump and throw for 2 steps\nhold move-right and jump for 5 steps");
        Assert.Single(ReadFight(game)["shots"]!.AsArray());
        Assert.False((bool)ReadHero(game)["isOnGround"]!);
    }

    [Fact]
    public void TouchingTheBeetleHurtsAndTheHeroBeginsAgainAfterThreeTimes()
    {
        using HeadlessGame<RidgeGame> game = Start();
        game.Play(JumpOntoTheRidge);
        HashSet<int> seen = [];

        for (int look = 0; look < 400; look++)
        {
            game.Play("wait 10 steps");
            seen.Add((int)ReadHero(game)["health"]!);
        }

        Assert.Subset(new HashSet<int> { 0, 1, 2, 3 }, seen);
        Assert.Contains(2, seen);
    }

    [Fact]
    public void SpikesHurtWhoeverTouchesThemAndStayWhatEverHitsThem()
    {
        string level = Path.Combine(folder.FolderPath, "ridge.json");
        string text = File.ReadAllText(level)
            .Replace("\"B\": {", "\"S\": { \"shape\": \"empty\", \"mark\": \"spikes\" },\n      \"B\": {", StringComparison.Ordinal)
            .Replace("..H........", "..H..S.....", StringComparison.Ordinal);
        File.WriteAllText(level, text);
        using HeadlessGame<RidgeGame> game = Start();

        for (int throws = 0; throws < 5; throws++)
        {
            game.Play("press throw\nwait 30 steps");
        }

        Assert.Equal(3, (int)ReadHero(game)["health"]!);
        game.Play("hold move-right for 40 steps");

        Assert.Equal(2, (int)ReadHero(game)["health"]!);
        Assert.Equal(2, CountEnemies(game));
    }

    private HeadlessGame<RidgeGame> Start()
    {
        return HeadlessGame.Start(start => new RidgeGame(start), data: folder.Data);
    }

    private static int CountEnemies(HeadlessGame<RidgeGame> game)
    {
        return (int)JsonNode.Parse(game.GetState().ToJson())!["enemies"]!;
    }

    private static JsonNode ReadFight(HeadlessGame<RidgeGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!["fight"]!;
    }

    private static JsonNode ReadHero(HeadlessGame<RidgeGame> game)
    {
        return ReadFight(game)["fighters"]!.AsArray().Single(fighter => (string?)fighter!["name"] == "hero")!;
    }
}
