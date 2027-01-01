// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Story.Talking;

namespace Shvlchck.Spaces.Tests.Story;

/// <summary>Talks to the two green blocks, with the real data.</summary>
public sealed class TalkingTests
{
    private static readonly Vector2 BesideFirst = new(4.5f, 8f);

    [Fact]
    public void WhatSomebodySaidIsRememberedByTheOther()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("story/talking");
        TalkSpace space = game.Get<TalkSpace>();
        Assert.Empty(space.Memory.Facts);

        Talk(game, space, BesideFirst);
        Assert.Contains("has-greeting", space.Memory.Facts);

        // Around the wall, and to the other one.
        game.WalkTo(() => space.Player.Feet, new Vector2(4.5f, 1.5f));
        game.WalkTo(() => space.Player.Feet, new Vector2(17.5f, 1.5f));
        Talk(game, space, new Vector2(17.5f, 4.5f));
        Assert.Contains("greeted-other", space.Memory.Facts);
    }

    [Fact]
    public void WhoSaysNoHasNothingToRemember()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("story/talking");
        TalkSpace space = game.Get<TalkSpace>();
        game.WalkTo(() => space.Player.Feet, BesideFirst, within: 0.5f);
        game.Play("press use");
        game.PlayUntil("press use\nwait 20 steps", () => space.Box!.Choices.Count > 0);
        game.Play("wait 30 steps\npress menu-down\nwait 5 steps\npress use");
        game.PlayUntil("press use\nwait 20 steps", () => space.Box is null);
        Assert.Empty(space.Memory.Facts);
    }

    /// <summary>Goes there and presses the same key until the conversation is over, which takes the first answer each time.</summary>
    private static void Talk(HeadlessGame<SpacesGame> game, TalkSpace space, Vector2 place)
    {
        game.WalkTo(() => space.Player.Feet, place, within: 0.5f);
        Assert.Equal("Talk: {use}", space.HelpText);
        game.Play("press use");
        Assert.NotNull(space.Box);
        Assert.Empty(space.HelpText);
        game.PlayUntil("press use\nwait 20 steps", () => space.Box is null);
    }
}
