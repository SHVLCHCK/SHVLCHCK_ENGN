// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>Pictures of upgrades, jars and the enemies of the deeper levels.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class FightPictureTests
{
    private static readonly ScreenSize Size = new(640, 360);

    [Fact]
    public void ThreeCardsLookLikeTheirPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin(Size);
        SavedPicture.AssertLooksLike("Cards.png", DrawCards(game));
    }

    [Fact]
    public void WhatSheHasLooksLikeItsPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin(Size);
        SavedPicture.AssertLooksLike("Belongings.png", DrawBelongings(game));
    }

    [Fact]
    public void TheNewEnemiesLookLikeTheirPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin(Size);
        SavedPicture.AssertLooksLike("NewEnemies.png", DrawNewEnemies(game));
    }

    /// <summary>Bees, honey, bricks and the fire of a roll, with the trowels in her hands.</summary>
    [Fact]
    public void JarsAndBricksLookLikeTheirPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin(Size);
        SavedPicture.AssertLooksLike("Jars.png", DrawJars(game));
    }

    private static Image DrawCards(HeadlessGame<ActionRogueliteGame> game)
    {
        NightRun run = game.Game.Flow.Run;
        run.TryRoom("small-cellar", like: SavedNight.Begin(1) with { Upgrades = new Dictionary<string, int> { ["jumping-sparks"] = 1 } });
        run.PlayUntil(new NightPlayer(1), () =>
        {
            run.Visit.Heroine.Heal(5);
            return run.Choice is not null;
        });
        game.Play("wait 40 steps");
        return game.TakeScreenshot();
    }

    private static Image DrawBelongings(HeadlessGame<ActionRogueliteGame> game)
    {
        game.Game.Flow.Run.TryRoom("rope-chamber", like: SavedNight.Begin(1) with
        {
            Upgrades = new Dictionary<string, int> { ["longer-handle"] = 2, ["hot-heels"] = 1, ["second-breakfast"] = 3, ["queen-bee"] = 1, ["warm-tea"] = 1 },
            Things = game.Game.Flow.Run.Belongings.Rules.ListEverything(bricks: 37),
        });
        game.Play("press pause\npress menu-down\npress menu-select\nwait 10 steps");
        return game.TakeScreenshot();
    }

    private static Image DrawNewEnemies(HeadlessGame<ActionRogueliteGame> game)
    {
        RoomVisit visit = game.Game.Flow.Visit;
        visit.Enemies.Add("boar", visit.Feet + new Vector2(-2.6f, 1.2f));
        visit.Enemies.Add("toad", visit.Feet + new Vector2(2.6f, 0.9f));
        visit.Enemies.Add("lantern-mole", visit.Feet + new Vector2(0.4f, 3f));
        game.Play("wait 70 steps");
        return game.TakeScreenshot();
    }

    private static Image DrawJars(HeadlessGame<ActionRogueliteGame> game)
    {
        game.Game.Flow.Run.TryRoom("first", like: SavedNight.Begin(1) with
        {
            Things = game.Game.Flow.Run.Belongings.Rules.ListEverything(tool: 2, jar: 1),
            Upgrades = new Dictionary<string, int> { ["hot-heels"] = 3, ["apron-bees"] = 3 },
        });
        RoomVisit visit = game.Game.Flow.Visit;
        game.Play("hold move-up for 20 steps\nhold move-left for 1 step\npress throw\nwait 50 steps\nhold move-right and roll for 1 step\nwait 14 steps");
        visit.Enemies.Add("big-clod", visit.Feet + new Vector2(2.6f, 0f));
        visit.Enemies.Drop(RoomVisit.Brick, visit.Feet + new Vector2(-2.2f, -2.6f));
        visit.Enemies.Drop(RoomVisit.Brick, visit.Feet + new Vector2(-1.4f, -2.9f));
        game.Play("wait 10 steps");
        return game.TakeScreenshot();
    }

    private static HeadlessGame<ActionRogueliteGame> Begin(ScreenSize size)
    {
        HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: size);
        game.Play("press menu-select\npress pause\npress menu-select\npress menu-select");
        game.Game.Flow.Run.TryRoom("first");
        return game;
    }
}
