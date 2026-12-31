// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Inventory;

namespace Shvlchck.ActionRoguelite.Tests.Village;

/// <summary>Makes a village with what a test needs, without a window.</summary>
internal static class TestVillage
{
    public static FightFiles LoadFight()
    {
        using GameData data = TestRoom.OpenGame();
        return FightFiles.Load(data);
    }

    public static NightSave Save(PlayerFiles playerFiles)
    {
        return new NightSave(playerFiles, TextWriter.Null);
    }

    /// <summary>Saves a village in which every lost thing is home, or only the named ones, with bricks at home.</summary>
    public static VillageStay Create(PlayerFiles playerFiles, int bricks = 0, params string[] home)
    {
        FightFiles fight = LoadFight();
        NightSave save = Save(playerFiles);
        VillageState state = save.ReadVillage();

        foreach (string name in home.Length > 0 ? home : [.. fight.Village.Buildings.Select(building => building.Name)])
        {
            state.BringHome(name);
        }

        save.Forget(bricks, save.ReadThings(fight.Carrying) ?? fight.Carrying.ListStart());
        save.WriteVillage(state);
        return new VillageStay(fight, save);
    }

    /// <summary>Plays one whole night, until she climbs the rope or is beaten.</summary>
    public static bool PlayNight(NightRun run, int player, bool usesEverything = true)
    {
        run.BeginNew();
        NightPlayer automatic = new(player, usesEverything);

        for (int step = 0; step < 30 * 60 * TestRoom.StepsPerSecond && !run.IsOver; step++)
        {
            run.Step(automatic.Decide(run));
        }

        Assert.True(run.IsOver, $"The night {run.Night.Number} did not end, in {run.Visit.Room.FileName} at {run.Visit.Feet}.");
        return !run.WasBeaten;
    }

    /// <summary>Puts what she does not wear or need into the storage chest, as a player does, so that the bag has room for bricks.</summary>
    public static void TidyBag(VillageStay stay)
    {
        ThingGrids grids = stay.Belongings.Grids;

        foreach (string thing in stay.Belongings.Rules.Wearables)
        {
            while (grids.Find(Belongings.Bag, thing) is SquarePlace place && grids.Send(place, Belongings.Chest) == MoveAnswer.Done)
            {
            }
        }

        stay.Store();
    }

    /// <summary>Fills every square of the bag and of the storage chest up with honey cakes, and saves that.</summary>
    public static void FillEverything(VillageStay stay)
    {
        ThingStack cake = new(CarryingRules.Cake);

        foreach (int grid in new[] { Belongings.Bag, Belongings.Chest })
        {
            Assert.Equal(MoveAnswer.Done, stay.Belongings.Grids.Add(grid, cake with { Count = stay.Belongings.Grids.CountRoom(grid, cake) }));
        }

        stay.Store();
    }

    /// <summary>Builds everything that can be paid for, the first lost thing first.</summary>
    public static void BuildAll(VillageStay stay)
    {
        bool hasBuilt = true;

        while (hasBuilt)
        {
            hasBuilt = stay.Rules.Buildings.Any(building => stay.Build(building.Name) is not null);
        }
    }

    public static bool IsFinished(VillageStay stay)
    {
        return stay.Rules.Buildings.All(building => stay.State.GetLevel(building.Name) == building.Levels.Count);
    }

    public static bool Has(VillageStay stay, string thing)
    {
        return stay.Belongings.Has(thing);
    }
}
