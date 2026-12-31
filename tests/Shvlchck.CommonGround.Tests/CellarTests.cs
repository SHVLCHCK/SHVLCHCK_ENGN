// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Cellar;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;
using Shvlchck.LevelPlans;
using Shvlchck.Tests.Shared;
using Shvlchck.TopDown;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The rooms, the bag and the chest in the cellar, with and without the picture around them.</summary>
public sealed class CellarTests
{
    private const int StepsPerSecond = 60;
    private const int MostStepsToAPlace = 1200;
    private const string Worn = "worn";
    private const string Bag = "bag";
    private const string Chest = "chest";

    private static readonly InventoryInput Nothing = new(new DragInput());

    [Fact]
    public void EveryCellarCanBeWonInOneGo()
    {
        using GameData data = OpenData();

        for (int seed = 0; seed < 20; seed++)
        {
            CellarField field = CreateField(data, seed);
            Assert.Empty(LevelPlanCheck.FindMistakes(field.Plan, field.File.Plan, ListRooms(field)));

            WalkToTheChest(field);
            Press(field, InventoryCommand.Close);
            SendAll(field, "yellow-block");

            Assert.True(field.IsWon, $"The cellar with the seed {seed} was not won.");
        }
    }

    [Fact]
    public void TheWayBehindTheChestLeadsIntoANewCellarAndTheChestKeepsEverything()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        int firstPlan = field.Plan.Number;
        WalkToTheChest(field);
        Press(field, InventoryCommand.Close);
        SendAll(field, "yellow-block");
        Press(field, InventoryCommand.Close);

        TakeWay(field);

        Assert.NotEqual(firstPlan, field.Plan.Number);
        Assert.Equal((0, null), (field.Place.Number, field.ChestPlace));
        Assert.Equal(field.File.WantedCount, field.CountInChest);
    }

    [Fact]
    public void WornThingsChangeTheNumbersAtOnce()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        float lightBefore = field.LightReach;
        float speedBefore = MeasureSpeed(field);
        Add(field, Bag, "boots");
        Add(field, Bag, "lamp");

        Press(field, InventoryCommand.Close);
        Use(field, "boots");
        Use(field, "lamp");
        Press(field, InventoryCommand.Close);

        Assert.True(field.LightReach > lightBefore);
        Assert.True(MeasureSpeed(field) > speedBefore * 1.3f);
        Assert.Equal(["boots", "lamp"], field.WornThings.Order());

        // The small lamp has changed places with the large one.
        Assert.NotNull(Find(field, Bag, "small-lamp"));
    }

    [Fact]
    public void ALampIsAlwaysNeededAndABlockCannotBeWorn()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        Add(field, Bag, "yellow-block");

        Assert.Equal(MoveAnswer.IsNeeded, field.Use(Find(field, Worn, "small-lamp")!.Value).Answer);
        Assert.Equal(InventoryDeed.Refused, field.Use(Find(field, Bag, "yellow-block")!.Value).Deed);
    }

    [Fact]
    public void WhatIsPutDownLiesThereAndComesBackOnlyAfterLeavingIt()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        Add(field, Bag, "boots");

        Assert.Equal(InventoryDeed.Moved, field.PutDown(Find(field, Bag, "boots")!.Value).Deed);
        field.Step(Vector2.Zero, Nothing);
        Assert.Contains(field.Ground.All, thing => thing.Stack.Thing == "boots");

        Vector2 there = field.Walker.Feet;
        Walk(field, there + new Vector2(0f, 2f));
        Walk(field, there);
        Assert.NotNull(Find(field, Bag, "boots"));
    }

    [Fact]
    public void AFullBagLeavesThingsWhereTheyLie()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        Add(field, Bag, "boots", count: 4);

        Walk(field, Assert.Single(field.Ground.All).Place);

        Assert.True(Assert.Single(field.Ground.All).IsRefused);
    }

    [Fact]
    public void OnlyTheLastRoomHasAnOpenChest()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        int chest = field.Things.GetGridNumber(Chest);
        Assert.False(field.IsOpen(chest));

        WalkToTheChest(field);

        Assert.True(field.IsOpen(chest));
    }

    [Fact]
    public void WalkingMakesNoGarbage()
    {
        using GameData data = OpenData();
        CellarField field = CreateField(data);
        int step = 0;

        GarbageCheck.AssertMakesNone(() =>
        {
            step++;
            field.Step((step / 20) % 2 == 0 ? Vector2.UnitX : -Vector2.UnitX, Nothing);
        });
    }

    [Fact]
    public void ThePlayerSeesTheRoomAndOpensTheBagWithTheKeysOfTheGame()
    {
        using HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(start => new CommonGroundGame(start, CornerList.Find("cellar")));
        CellarCorner corner = (CellarCorner)game.Game.Corner!;

        game.Play("hold move-up for 20 steps\nwait 20 steps\npress bag\nwait 2 steps");
        Assert.Contains("\"isBagOpen\": true", game.GetState().ToJson());

        // The room waits while the bag is open.
        Vector2 feet = corner.Field.Walker.Feet;
        game.Play("hold move-up for 20 steps\nwait 2 steps\npress bag\nwait 1 step");
        Assert.Null(corner.Field.Page);
        Assert.Equal(feet, corner.Field.Walker.Feet);

        game.Play("hold move-left for 30 steps");
        Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/cellar/placeholder_step.wav");
        Assert.False(corner.IsWon);
    }

    /// <summary>A game replaces these files, so their names say that they are only there to be replaced.</summary>
    [Fact]
    public void EveryFileOfTheCellarIsMarkedAsAPlaceholder()
    {
        string[] files =
        [
            .. new[] { "data/cellar", "data/figures/cellar", "data/sounds/cellar", "figures/cellar", "sounds/cellar" }
                .SelectMany(folder => Directory.GetFiles(Path.Combine(GameFolder.Source, folder), "*", SearchOption.AllDirectories)),
        ];

        Assert.True(files.Length > 20);
        Assert.All(files, file => Assert.StartsWith("placeholder_", Path.GetFileName(file)));
    }

    private static GameData OpenData()
    {
        return GameData.OpenFolder(Path.Combine(GameFolder.Source, "data"));
    }

    private static CellarField CreateField(GameData data, int seed = 1)
    {
        CellarLook look = data.Read(CellarLook.FileName, CellarLook.Format);
        return new CellarField(data, look.Texts, new RandomNumbers(seed), StepsPerSecond);
    }

    private static Dictionary<string, LevelPlanRoom> ListRooms(CellarField field)
    {
        return field.File.Rooms.ToDictionary(room => room.Key, room => new LevelPlanRoom(room.Key, room.Value.Kind, null, room.Value.Rows[0].Count(tile => tile == '=')));
    }

    /// <summary>Picks up everything in each room, and stops in front of the chest.</summary>
    private static void WalkToTheChest(CellarField field)
    {
        while (field.ChestPlace is null)
        {
            foreach (GroundThing thing in field.Ground.All.ToArray())
            {
                Walk(field, thing.Place);
            }

            TakeWay(field);
        }

        Walk(field, field.ChestPlace.Value - Vector2.UnitY);
        Assert.True(field.IsNearChest);
    }

    private static void TakeWay(CellarField field)
    {
        int visit = field.VisitNumber;
        Walk(field, field.Ways[^1] - new Vector2(0f, 0.5f), () => field.VisitNumber != visit || Vector2.Distance(field.Walker.Feet, field.Ways[^1]) < 1f);

        for (int step = 0; step < StepsPerSecond && field.VisitNumber == visit; step++)
        {
            field.Step(Vector2.UnitY, Nothing);
        }

        Assert.NotEqual(visit, field.VisitNumber);
    }

    private static void Walk(CellarField field, Vector2 goal, Func<bool>? isThere = null)
    {
        WayFinder finder = new(field.Map, field.File.Walk.Box);
        finder.SetGoal(goal);
        isThere ??= () => Vector2.Distance(field.Walker.Feet, goal) < 0.5f;

        for (int step = 0; step < MostStepsToAPlace && !isThere(); step++)
        {
            Vector2 next = finder.FindNextFeet(field.Walker.Feet) ?? goal;
            Vector2 way = next - field.Walker.Feet;
            field.Step(way.Length() < 0.01f ? Vector2.UnitY : Vector2.Normalize(way), Nothing);
        }

        Assert.True(isThere(), $"No way led to {goal} in the room '{field.Place.Room}'.");
    }

    private static float MeasureSpeed(CellarField field)
    {
        for (int step = 0; step < 30; step++)
        {
            field.Step(Vector2.UnitY, Nothing);
        }

        return field.Walker.WantedVelocity.Length();
    }

    private static void Press(CellarField field, InventoryCommand command)
    {
        field.Step(Vector2.Zero, Nothing with { Command = command });
    }

    private static void SendAll(CellarField field, string thing)
    {
        while (Find(field, Bag, thing) is SquarePlace place)
        {
            Assert.Equal(MoveAnswer.Done, field.Grids.Send(place, field.FindGoal(place)));
        }
    }

    private static void Use(CellarField field, string thing)
    {
        Assert.Equal(InventoryDeed.Moved, field.Use(Find(field, Bag, thing)!.Value).Deed);
    }

    private static void Add(CellarField field, string grid, string thing, int count = 1)
    {
        for (int number = 0; number < count; number++)
        {
            Assert.Equal(MoveAnswer.Done, field.Grids.Add(field.Things.GetGridNumber(grid), new ThingStack(thing)));
        }
    }

    private static SquarePlace? Find(CellarField field, string grid, string thing)
    {
        return field.Grids.Find(field.Things.GetGridNumber(grid), thing);
    }
}
