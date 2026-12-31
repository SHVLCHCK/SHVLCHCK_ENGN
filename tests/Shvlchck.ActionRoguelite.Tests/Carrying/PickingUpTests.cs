// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Carrying;

/// <summary>Things on the ground, a full bag, and what goes on from room to room.</summary>
public sealed class PickingUpTests
{
    private static readonly Vector2 Place = TestRoom.OpenPlace;

    [Fact]
    public void SheTakesWhatSheWalksOver()
    {
        RoomVisit visit = Begin();
        visit.Ground.Lay(new ThingStack("red-hat"), Place + new Vector2(2.5f, 0f));
        visit.Wait(5);
        Assert.Single(visit.Ground.All);

        visit.WalkTo(Place + new Vector2(2.2f, 0f));

        Assert.Empty(visit.Ground.All);
        Assert.Equal((1, CarryingNewsKind.Took, "red-hat"), (visit.Belongings.Grids.Count(Belongings.Bag, "red-hat"), visit.News.Kind, visit.News.Thing));
    }

    /// <summary>The thing stays, the news come once, and as soon as there is room she takes it without going away first.</summary>
    [Fact]
    public void AThingStaysOnTheGroundWhileTheBagIsFull()
    {
        RoomVisit visit = Begin();
        FillBag(visit);
        visit.Ground.Lay(new ThingStack("red-hat"), Place + new Vector2(0.3f, 0f));
        int news = 0;

        for (int step = 0; step < 120; step++)
        {
            visit.Step(default);
            news += visit.IsNewsNew ? 1 : 0;
        }

        Assert.Equal((1, CarryingNewsKind.BagIsFull), (news, visit.News.Kind));
        Assert.True(Assert.Single(visit.Ground.All).IsRefused);

        visit.Belongings.Grids.Remove(Belongings.Bag, "pickaxe", 1);
        visit.Wait(2);
        Assert.Empty(visit.Ground.All);
    }

    [Fact]
    public void OnlyWhatFitsIsTakenFromAPile()
    {
        RoomVisit visit = Begin();
        FillBag(visit);
        visit.Belongings.Grids.Remove(Belongings.Bag, CarryingRules.Brick, 3);
        visit.Ground.Lay(new ThingStack(CarryingRules.Brick, 8), Place);
        visit.Wait(3);
        Assert.Equal(5, Assert.Single(visit.Ground.All).Stack.Count);
        Assert.Equal(0, visit.Belongings.Grids.CountRoom(Belongings.Bag, new ThingStack(CarryingRules.Brick)));
    }

    /// <summary>Otherwise she would have it back in the same moment.</summary>
    [Fact]
    public void WhatSheLaysDownStaysUntilSheComesBack()
    {
        RoomVisit visit = Begin();
        SquarePlace pickaxe = visit.Belongings.Grids.Find(Belongings.Bag, "pickaxe")!.Value;
        Assert.Equal(MoveAnswer.Done, visit.PutDown(pickaxe));
        visit.Wait(60);
        Assert.Single(visit.Ground.All);

        visit.WalkTo(Place + new Vector2(2.5f, 0f));
        Assert.Single(visit.Ground.All);
        visit.WalkTo(Place);
        Assert.Empty(visit.Ground.All);
    }

    [Fact]
    public void WhatSheNeedsCannotBeLaidDown()
    {
        RoomVisit visit = Begin();
        Assert.Equal(MoveAnswer.IsNeeded, visit.PutDown(new SquarePlace(Belongings.Worn, 0)));
        Assert.Empty(visit.Ground.All);
        Assert.Equal(1, visit.Belongings.Grids.Count(Belongings.Worn, "shovel"));
    }

    [Fact]
    public void ThereIsAlwaysAReasonWhenSheDoesNotEat()
    {
        RoomVisit visit = Begin();
        visit.Step(new RoomWish(default, IsEating: true));
        Assert.Equal((CarryingNewsKind.NotHungry, 2), (visit.News.Kind, visit.Belongings.Cakes));

        visit = Begin(health: 4);
        visit.Belongings.Grids.Remove(Belongings.Bag, CarryingRules.Cake, 2);
        visit.Step(new RoomWish(default, IsEating: true));
        Assert.Equal((CarryingNewsKind.NoCake, 4), (visit.News.Kind, visit.Heroine.Health));
    }

    /// <summary>What she wears can change in the middle of a room. The jars that she threw do not come back.</summary>
    [Fact]
    public void ChangingWhatSheWearsGivesNoJarsAndNoHearts()
    {
        NightRun run = TestNight.Create();
        run.TryRoom("rope-chamber", like: SavedNight.Begin(1) with { Health = 2 });
        ThingGrids grids = run.Belongings.Grids;
        run.Visit.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
        run.Visit.WaitUntil(() => run.Visit.Heroine.Move is null);
        int jars = run.Visit.JarsLeft;
        grids.Add(Belongings.Bag, new ThingStack("cooking-pot"));

        for (int time = 0; time < 3; time++)
        {
            grids.Send(grids.Find(Belongings.Bag, "cooking-pot")!.Value, Belongings.Worn);
            run.CountWorn();
            Assert.Equal((2, 7, jars), (run.Health, run.MostHealth, run.Visit.JarsLeft));
            grids.Send(grids.Find(Belongings.Worn, "cooking-pot")!.Value, Belongings.Bag);
            run.CountWorn();
            Assert.Equal((2, 5, jars), (run.Health, run.MostHealth, run.Visit.JarsLeft));
        }
    }

    /// <summary>She can have fewer hearts than before, but never none.</summary>
    [Fact]
    public void AHatThatTakesHeartsNeverBeatsHer()
    {
        NightRun run = TestNight.Create();
        run.TryRoom("rope-chamber", like: SavedNight.Begin(1) with { Health = 1 });
        ThingGrids grids = run.Belongings.Grids;
        grids.Add(Belongings.Worn, new ThingStack("red-hat"));
        run.CountWorn();
        Assert.Equal((1, 4, false), (run.Health, run.MostHealth, run.Visit.Heroine.IsBeaten));
    }

    [Fact]
    public void WhatSheCarriesAndWearsIsThereAfterStartingTheGameAgain()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files, health: TestNight.ManyHearts);
        ThingGrids grids = run.Belongings.Grids;
        grids.Send(grids.Find(Belongings.Bag, "rolling-boots")!.Value, Belongings.Worn);
        grids.Add(Belongings.Chest, new ThingStack(CarryingRules.Brick, 33));
        run.CountWorn();
        run.PlayIntoNextRoom(new NightPlayer(1));
        IReadOnlyList<PlacedThing> before = run.Belongings.Grids.List();

        NightRun later = TestNight.Create(files, health: TestNight.ManyHearts);

        // Bricks can have been picked up since the room began, so those of the bag do not count here.
        Assert.Equal(before.Where(placed => placed.Grid != "bag"), later.Belongings.Grids.List().Where(placed => placed.Grid != "bag"));
        Assert.Contains("rolling-boots", later.Belongings.ListWorn());
        Assert.Equal(run.Visit.Files.Heroine.Walk.TilesPerSecond, later.Visit.Files.Heroine.Walk.TilesPerSecond);
    }

    [Fact]
    public void PickingUpAndEatingMakeNoGarbage()
    {
        RoomVisit visit = Begin();
        visit.Ground.Lay(new ThingStack("red-hat"), Place + new Vector2(0.4f, 0f));
        FillBag(visit);
        visit.Wait(30);
        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 120; step++)
            {
                visit.Step(new RoomWish(default, IsEating: step % 20 == 0));
            }
        });
    }

    private static RoomVisit Begin(int? health = null)
    {
        RoomVisit visit = TestRoom.BeginAlone(health: health);
        visit.WalkTo(Place);
        return visit;
    }

    private static void FillBag(RoomVisit visit)
    {
        ThingStack brick = new(CarryingRules.Brick);
        visit.Belongings.Grids.Add(Belongings.Bag, brick with { Count = visit.Belongings.Grids.CountRoom(Belongings.Bag, brick) });
    }
}
