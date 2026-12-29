// 261228_code
// 261228_documentation
using System.Text.Json.Nodes;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about hits.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class HitGameTests
{
    /// <summary>A freeze of 0.1 seconds, with 60 steps in one second.</summary>
    private const int FrozenSteps = 6;

    private const string TwoHits = "press hit\nwait 40 steps\npress hit\nwait 40 steps";

    [Fact]
    public void AHitHoldsTheGameButNotItsEffects()
    {
        (double withFreeze, _) = Play(canFreeze: true, isCalm: false);
        (double without, _) = Play(canFreeze: false, isCalm: false);

        Assert.Equal(2 * FrozenSteps / 60.0, without - withFreeze, 0.001);
    }

    [Fact]
    public void TheSameInputGivesTheSameGameAgain()
    {
        (_, string first) = Play(canFreeze: true, isCalm: false);

        Assert.Equal(first, Play(canFreeze: true, isCalm: false).States);
        Assert.Equal(first, Play(canFreeze: true, isCalm: true).States);
    }

    [Fact]
    public void AHitShowsItsNumberAndChangesThePost()
    {
        using GuideGameData folder = new("hit-game");
        using HeadlessGame<HitGame> game = HeadlessGame.Start(start => new HitGame(start), data: folder.Data);

        game.Play("press hit\nwait 14 steps");

        Assert.Equal(1, game.Game.WordCount);
        Assert.True(game.Game.IsPostChanged);
        game.Play("wait 200 steps");
        Assert.Equal(0, game.Game.WordCount);
        Assert.False(game.Game.IsPostChanged);
    }

    private static (double Cart, string States) Play(bool canFreeze, bool isCalm)
    {
        using GuideGameData folder = new("hit-game");
        using HeadlessGame<HitGame> game = HeadlessGame.Start(
            start => new HitGame(start) { CanFreeze = canFreeze, IsCalm = isCalm }, data: folder.Data);
        List<string> states = [];

        foreach (string line in TwoHits.Split('\n'))
        {
            game.Play(line);
            states.Add(game.GetState().ToJson());
        }

        return (JsonNode.Parse(states[^1])!["cart"]!.GetValue<double>(), string.Join('\n', states));
    }
}
