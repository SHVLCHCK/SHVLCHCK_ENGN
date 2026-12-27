// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.DeepSett.Tests.Saving;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Items;
using Shvlchck.Games.DeepSett.Saving;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.DeepSett.Tests.Items;

/// <summary>Plays the whole game without a window, and finds, opens, digs and eats.</summary>
public sealed class ItemsInGameTests : IDisposable
{
    private const string WalkRightToTheWall = "hold move-right for 120 steps\nwait 10 steps";
    private const string WalkLeftToTheWall = "hold move-left for 120 steps\nwait 10 steps";

    private const string TestItems = """
        {
          "formatVersion": 1,
          "items": {
            "key": { "kind": "key", "name": "Key", "about": "A key." },
            "bucket": { "kind": "quest", "name": "Bucket", "about": "A bucket." },
            "cake": { "kind": "food", "name": "Cake", "about": "A cake.", "heals": 3 },
            "comb": { "kind": "comb", "name": "Comb", "about": "A comb." }
          },
          "gifts": { "met-somebody": "cake" },
          "taken": { "met-somebody": "bucket" }
        }
        """;

    private readonly TemporaryDataFolder folder = new();
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public ItemsInGameTests()
    {
        folder.Write("items.json", TestItems);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AChestGivesWhatIsInItOnce()
    {
        folder.DrawFindingArea(inChest: "bucket", forDoor: null, buried: null, "#S..C#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkRightToTheWall);
        Assert.NotNull(game.Game.Run.CanOpen);

        game.Play("press use");

        Assert.Equal(1, game.Game.Inventory!.Count("bucket"));
        Assert.Equal("You got: Bucket", game.Game.Notice!.Text);
        Assert.Equal("chest-open", game.Game.Run.Area.GetShownMark(4, 0));
        Assert.Null(game.Game.Run.CanOpen);

        game.Play("wait 30 steps\npress use");
        Assert.Equal(1, game.Game.Inventory.Count("bucket"));
    }

    [Fact]
    public void ADoorOpensOnlyForWhoeverHasWhatItNeeds()
    {
        folder.DrawFindingArea(inChest: "key", forDoor: "key", buried: null, "#C.S..G...#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkRightToTheWall);

        game.Play("press use");

        Assert.Equal("It is locked.", game.Game.Notice!.Text);
        Assert.True(game.Game.Run.Area.IsClosed(6, 0));
        game.Play(WalkRightToTheWall);
        Assert.True(game.Game.Hero.Feet.X < 6f);

        game.Play($"{WalkLeftToTheWall}\npress use\nwait 5 steps");
        game.Play($"{WalkRightToTheWall}\npress use\nwait 5 steps");
        Assert.Equal("door-open", game.Game.Run.Area.GetShownMark(6, 0));
        game.Play(WalkRightToTheWall);

        Assert.True(game.Game.Hero.Feet.X > 7f);
        Assert.True(game.Game.Inventory!.Has("key"));
    }

    [Fact]
    public void WhatLiesBelowHerIsFoundAfterSheHasDugForAWhile()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: "cake", "#SK#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkRightToTheWall);
        Assert.Equal((2, 0), game.Game.Run.CanDig);

        game.Play("press use\nwait 10 steps");
        Assert.Equal((HeroAction.Dig, false), (game.Game.Hero.Action, game.Game.Inventory!.Has("cake")));
        game.Play("wait 60 steps");

        Assert.Equal((HeroAction.Walk, 1), (game.Game.Hero.Action, game.Game.Inventory.Count("cake")));
        Assert.Equal("hole", game.Game.Run.Area.GetShownMark(2, 0));
    }

    [Fact]
    public void SheDigsAwayAHeapInFrontOfHerAndThenBelowHerFeet()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: "comb", "#S.MK#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkRightToTheWall);
        Assert.Equal((3, 0), game.Game.Run.CanDig);

        game.Play("press use\nwait 60 steps");
        Assert.Equal("hole", game.Game.Run.Area.GetShownMark(3, 0));
        game.Play(WalkRightToTheWall);
        game.Play("press use\nwait 60 steps");

        Assert.Equal((1, 6), (game.Game.Inventory!.Count("comb"), game.Game.Hero.MostHits));
        Assert.Equal(6, game.Game.Hero.HitsLeft);
    }

    [Fact]
    public void WhoeverLivesBehindAHeapFindsTheWayOnceItIsGone()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S.M.......r#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkRightToTheWall);
        Enemy rat = Assert.Single(game.Game.Run.Enemies.All);
        Assert.Equal(WayFinder.NoWay, rat.CountTilesHome(game.Game.Hero.Feet));

        game.Play("press use\nwait 60 steps");

        Assert.NotEqual(WayFinder.NoWay, rat.CountTilesHome(game.Game.Hero.Feet));
    }

    [Fact]
    public void WhoeverRollsAwayBeforeTheHoleIsThereHasFoundNothing()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: "cake", "#SK#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkRightToTheWall);

        game.Play("press use\nwait 5 steps\npress roll\nwait 90 steps");

        Assert.False(game.Game.Inventory!.Has("cake"));
        Assert.True(game.Game.Run.Area.CanDig(2, 0));
    }

    [Fact]
    public void ACakeGivesHitsBackAndIsNotWastedWhenNoneAreMissing()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S...#");
        SaveWith(hitsLeft: 3, ("cake", 2));
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play("press inventory\npress menu-select");
        Assert.Equal((5, 1), (game.Game.Hero.HitsLeft, game.Game.Inventory!.Count("cake")));

        game.Play("press menu-select");
        Assert.Equal((5, 1), (game.Game.Hero.HitsLeft, game.Game.Inventory.Count("cake")));
        Assert.Contains("\"message\": \"You have all your hits. Keep it for later.\"", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("press inventory")]
    [InlineData("press menu-back")]
    [InlineData("press pause")]
    public void EverythingStandsStillWhileTheInventoryIsOpen(string close)
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S.......r#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play("press inventory");
        Assert.Contains("\"isInventoryOpen\": true", game.GetState().ToJson(), StringComparison.Ordinal);
        Enemy rat = Assert.Single(game.Game.Run.Enemies.All);
        var before = (rat.Walker.Feet, game.Game.Hero.Feet);

        game.Play("hold move-right for 300 steps");
        Assert.Equal(before, (rat.Walker.Feet, game.Game.Hero.Feet));

        game.Play($"{close}\nwait 5 steps");
        Assert.Contains("\"isInventoryOpen\": false", game.GetState().ToJson(), StringComparison.Ordinal);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheInventoryDoesNotOpenWhileSheIsBeaten()
    {
        folder.Change("fight.json", "\"mostHits\": 5", "\"mostHits\": 1");
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S..r#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        PlayUntil(game, () => game.Game.Hero.Action == HeroAction.Beaten);

        game.Play("press inventory");

        Assert.Contains("\"isInventoryOpen\": false", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhatSheFoundOpenedAndDugComesBackWithTheSavedGame()
    {
        folder.DrawFindingArea(inChest: "comb", forDoor: null, buried: "cake", "#F.S.C.#", "#...K..#");
        using (HeadlessGame<DeepSettGame> game = StartPlaying())
        {
            game.Play($"{WalkRightToTheWall}\npress use\nwait 30 steps");
            game.Game.Inventory!.Add("key");
            game.Play("hold move-down for 60 steps\nwait 10 steps");
            game.Play("press use\nwait 60 steps");
            game.Play($"hold move-up for 60 steps\n{WalkLeftToTheWall}\npress use\nwait 30 steps");
            Assert.Equal("You rest at the fire. The game is saved.", game.Game.Notice!.Text);
        }

        using HeadlessGame<DeepSettGame> next = StartPlaying();

        Assert.Equal(["key", "cake", "comb"], next.Game.Inventory!.ListHeld().Select(held => held.Id));
        Assert.Equal((6, 6), (next.Game.Hero.MostHits, next.Game.Hero.HitsLeft));
        Assert.False(next.Game.Run.Area.IsClosed(5, 1));
        Assert.Equal("hole", next.Game.Run.Area.GetShownMark(4, 0));
    }

    /// <summary>Nothing may get lost for good: what was found since the last save can be found again.</summary>
    [Fact]
    public void WhoeverIsBeatenFindsTheThingsAgain()
    {
        folder.Change("fight.json", "\"mostHits\": 5", "\"mostHits\": 1");
        folder.DrawFindingArea(inChest: "bucket", forDoor: null, buried: null, "#C.S.........r#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play($"{WalkLeftToTheWall}\npress use");
        Assert.True(game.Game.Inventory!.Has("bucket"));

        game.Play("hold move-right for 200 steps");
        PlayUntil(game, () => game.Game.Hero.Action == HeroAction.Beaten);
        PlayUntil(game, () => game.Game.Hero.Action == HeroAction.Walk);

        Assert.False(game.Game.Inventory.Has("bucket"));
        Assert.True(game.Game.Run.Area.IsClosed(1, 0));
    }

    [Fact]
    public void ATalkCanGiveOneThingAndTakeAnother()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S..2..#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Game.Inventory!.Add("bucket");
        game.Play(WalkRightToTheWall);

        game.Play("press use\npress use\npress use\nwait 5 steps");

        Assert.Equal(["cake"], game.Game.Inventory.ListHeld().Select(held => held.Id));

        game.Game.Inventory.RemoveOne("cake");
        game.Play("press use\npress use\npress use\nwait 5 steps");
        Assert.Empty(game.Game.Inventory.ListHeld());
    }

    private static void PlayUntil(HeadlessGame<DeepSettGame> game, Func<bool> isDone)
    {
        for (int step = 0; step < 3000 && !isDone(); step++)
        {
            game.Play("wait 1 step");
        }

        Assert.True(isDone());
    }

    private void SaveWith(int hitsLeft, params (string Item, int Count)[] items)
    {
        GameMemory memory = new();
        memory.SetNumber(Playthrough.HitsLeft, hitsLeft);

        foreach ((string item, int count) in items)
        {
            memory.SetNumber($"item-{item}", count);
        }

        new SaveSlots(player, Playthrough.SlotCount).Save(0, memory, new SavedPlace("Finding", "areas/test-area.json", 1.5f, 0f, "Right"));
    }

    /// <summary>Chooses the first line of the title screen, which begins a new game or goes on with the last one.</summary>
    private HeadlessGame<DeepSettGame> StartPlaying()
    {
        HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data, playerFiles: player);
        game.Play("press menu-select");
        return game;
    }
}
