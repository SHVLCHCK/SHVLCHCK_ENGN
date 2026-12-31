// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.MapRooms;
using Shvlchck.SavedGames;

namespace Shvlchck.ActionRoguelite.Tests.Village;

/// <summary>What the village costs and gives, and how it is saved, without any picture.</summary>
public sealed class VillageRulesTests
{
    private const int Plenty = 2000;

    [Fact]
    public void TheFiveLostThingsAreNineMomentsOfBuilding()
    {
        VillageRules rules = TestVillage.LoadFight().Village;

        Assert.Equal(["oven", "anvil", "beehives", "bench", "bell"], rules.Buildings.Select(building => building.Name));
        Assert.Equal([2, 2, 2, 2, 1], rules.Buildings.Select(building => building.Levels.Count));
    }

    /// <summary>The second size of a building comes after the first one, and everything else comes as the player likes it.</summary>
    [Fact]
    public void EveryOrderOfBuildingPaysEachPriceExactlyOnce()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay full = TestVillage.Create(playerFiles, Plenty);
        int sum = full.Rules.Buildings.Sum(building => building.Levels.Sum(level => level.Bricks));
        string[] names = [.. full.Rules.Buildings.Select(building => building.Name)];
        int[] sizes = [.. full.Rules.Buildings.Select(building => building.Levels.Count)];
        int orders = 0;
        VillageState state = new();

        foreach (string name in names)
        {
            state.BringHome(name);
        }

        Try(Plenty, 0);
        Assert.Equal(22680, orders);

        // The same with the real stay, which pays out of the saved bricks.
        TestVillage.BuildAll(full);
        Assert.Equal((true, Plenty - sum), (TestVillage.IsFinished(full), full.KeptBricks));
        Assert.All(names, name => Assert.Null(full.Build(name)));
        Assert.Equal(Plenty - sum, full.KeptBricks);

        void Try(int bricks, int built)
        {
            if (built == sizes.Sum())
            {
                Assert.Equal(Plenty - sum, bricks);
                orders++;
                return;
            }

            foreach (string name in names)
            {
                if (full.Rules.FindNext(state, name) is not VillageLevel next)
                {
                    continue;
                }

                Assert.False(full.Rules.CanBuild(state, name, next.Bricks - 1));
                Assert.True(full.Rules.CanBuild(state, name, next.Bricks));
                int level = state.GetLevel(name);
                state.SetLevel(name, level + 1);
                Try(bricks - next.Bricks, built + 1);
                state.SetLevel(name, level);
            }
        }
    }

    [Fact]
    public void NothingIsBuiltWithoutEnoughBricksOrWithoutTheLostThing()
    {
        VillageStay poor = TestVillage.Create(PlayerFiles.InMemory(), bricks: 39);
        Assert.Null(poor.Build("oven"));
        Assert.Equal((39, 0), (poor.KeptBricks, poor.State.GetLevel("oven")));

        VillageStay rich = TestVillage.Create(PlayerFiles.InMemory(), Plenty, "oven");
        Assert.Null(rich.Build("anvil"));
        Assert.Equal(Plenty, rich.KeptBricks);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheOvenGivesHoneyCakesEveryNight(int size)
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);

        for (int level = 0; level < size; level++)
        {
            Assert.NotNull(stay.Build("oven"));
        }

        NightRun run = TestNight.Create(playerFiles, isNewGame: true);
        run.Begin(7);
        Assert.Equal(size, run.Belongings.Cakes);
    }

    [Fact]
    public void TheAnvilAndTheBeehivesGiveToolsAndJars()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        Assert.False(stay.Belongings.HasJar);
        Assert.False(TestVillage.Has(stay, "pickaxe"));

        stay.Build("anvil");
        Assert.True(TestVillage.Has(stay, "pickaxe"));
        Assert.False(TestVillage.Has(stay, "trowels"));
        stay.Build("anvil");
        Assert.True(TestVillage.Has(stay, "trowels"));
        stay.Build("beehives");
        Assert.True(stay.Belongings.HasJar);
        Assert.True(TestVillage.Has(stay, "jar-of-honey"));
        Assert.False(TestVillage.Has(stay, "jar-of-thunder"));
        stay.Build("beehives");
        Assert.True(TestVillage.Has(stay, "jar-of-thunder"));

        NightRun run = TestNight.Create(playerFiles, isNewGame: true);
        run.Begin(7);
        Assert.True(run.Belongings.HasJar);
        Assert.True(run.Belongings.Has("trowels"));
    }

    /// <summary>The bag and the chest are full, or only one of two jars fits. Then she pays nothing, and can build it later.</summary>
    [Theory]
    [InlineData("anvil", "pickaxe", 0)]
    [InlineData("beehives", "jar-of-honey", 1)]
    public void NothingIsBuiltWithoutRoomForWhatItGives(string building, string thing, int emptySquares)
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        int cakesInSquare = stay.Belongings.Grids.GetRule(CarryingRules.Cake).MostInSquare;
        TestVillage.FillEverything(stay);
        stay.Belongings.Grids.Remove(Belongings.Chest, CarryingRules.Cake, emptySquares * cakesInSquare);

        // A first jar goes onto her belt, but only out of the bag.
        stay.Store();
        Assert.False(stay.HasRoomFor(building));
        Assert.Null(stay.Build(building));
        AssertStands(0, Plenty, hasThing: false);

        stay.Belongings.Grids.Remove(Belongings.Bag, CarryingRules.Cake, 2 * cakesInSquare);
        Assert.True(stay.HasRoomFor(building));
        Assert.NotNull(stay.Build(building));
        AssertStands(1, Plenty - stay.Rules.Find(building).Levels[0].Bricks, hasThing: true);

        void AssertStands(int level, int bricks, bool hasThing)
        {
            VillageStay later = new(TestVillage.LoadFight(), TestVillage.Save(playerFiles));
            Assert.All([stay, later], one => Assert.Equal((level, bricks, hasThing), (one.State.GetLevel(building), one.KeptBricks, one.Belongings.Has(thing))));
        }
    }

    /// <summary>The number of a saved game goes up with each time that the file is written.</summary>
    [Fact]
    public void PayingAndBuildingAreSavedTogether()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        int before = CountSaves(playerFiles);

        stay.Build("anvil");

        Assert.Equal(before + 1, CountSaves(playerFiles));
    }

    /// <summary>With one write each, the file never holds a village that is empty for a moment.</summary>
    [Fact]
    public void ANightBeginsAndEndsWithASingleSave()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        stay.Build("oven");
        NightRun run = TestNight.Create(playerFiles, isNewGame: true);
        int before = CountSaves(playerFiles);

        run.Begin(7);
        Assert.Equal(before + 1, CountSaves(playerFiles));

        NightSave save = TestVillage.Save(playerFiles);
        save.Forget(5, run.Belongings.Grids.List());
        Assert.Equal(before + 2, CountSaves(playerFiles));
        Assert.Equal((1, stay.KeptBricks + 5), (save.ReadVillage().GetLevel("oven"), save.KeptBricks));
    }

    [Fact]
    public void TheBenchGivesOneSwapANightAndThenALargerBag()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        Assert.Equal(12, stay.Belongings.Grids.GetSquares(Belongings.Bag).Length);

        stay.Build("bench");
        NightRun run = TestNight.Create(playerFiles, health: TestNight.ManyHearts);
        run.Begin(4711);
        run.PlayUntil(new NightPlayer(1), () => run.Choice is not null);
        Assert.True(run.CanSwap);
        string[] before = [.. run.Choice!.Names];
        run.Swap();
        Assert.Empty(before.Intersect(run.Choice.Names));
        Assert.False(run.CanSwap);

        stay.Build("bench");
        Assert.Equal(16, stay.Belongings.Grids.GetSquares(Belongings.Bag).Length);
        Assert.Equal(16, new VillageStay(TestVillage.LoadFight(), TestVillage.Save(playerFiles)).Belongings.Grids.GetSquares(Belongings.Bag).Length);
    }

    [Fact]
    public void TheBellEndsTheStory()
    {
        VillageStay stay = TestVillage.Create(PlayerFiles.InMemory(), Plenty);
        Assert.False(stay.State.IsTheEnd(stay.Rules));

        stay.Build("bell");

        Assert.True(stay.State.IsTheEnd(stay.Rules));
    }

    [Fact]
    public void WhatStandsIsStillThereAfterARestartAndAfterANewNight()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        stay.Build("oven");
        int bricks = stay.KeptBricks;

        NightRun run = TestNight.Create(playerFiles);
        run.Begin(3);
        run.Begin(4);

        VillageStay later = new(TestVillage.LoadFight(), TestVillage.Save(playerFiles));
        Assert.Equal((1, true, bricks), (later.State.GetLevel("oven"), later.State.IsHome("bell"), later.KeptBricks));
    }

    /// <summary>A game from before the village has bricks at home, and it has every tool and jar.</summary>
    [Fact]
    public void AnEarlierGameKeepsItsBricksAndThings()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        FightFiles fight = TestVillage.LoadFight();
        TestVillage.Save(playerFiles).Forget(345, fight.Carrying.ListEverything());

        VillageStay stay = new(fight, TestVillage.Save(playerFiles));

        Assert.Equal((345, 0), (stay.KeptBricks, stay.State.Home.Count));
        Assert.True(TestVillage.Has(stay, "trowels"));
        Assert.True(TestVillage.Has(stay, "jar-of-thunder"));
    }

    [Theory]
    [InlineData("\"model\": \"bakery\", \"cakes\": 1", "\"model\": \"bakery\"", "gives nothing")]
    [InlineData("\"model\": \"bakery-large\"", "\"model\": \"bakery-huge\"", "bakery-huge")]
    [InlineData("\"pickaxe\"", "\"picaxe\"", "picaxe")]
    [InlineData("\"name\": \"anvil\"", "\"name\": \"oven\"", "two buildings")]
    public void AMistakeInTheVillageIsNamed(string old, string changed, string named)
    {
        using TestGameFolder folder = new();
        folder.Change(VillageFile.FileName, old, changed);
        using GameData data = folder.Open();

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => FightFiles.Load(data));

        Assert.Contains(named, mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>From the well, a player has to see what was built and how large it is.</summary>
    [Fact]
    public void EveryBuildingHasAShapeOfItsOwnForEachOfItsSizes()
    {
        FightFiles fight = TestVillage.LoadFight();
        using GameData data = TestRoom.OpenGame();
        ModelsFile models = ModelsFile.Load(data, RoomLookFile.ModelsFileName);
        string[] names = [.. fight.Village.Buildings.SelectMany(building => building.Levels).Select(level => level.Model)];

        Assert.Equal((5, 9), (fight.Village.Buildings.Count, names.Length));
        Assert.Equal(names.Length, names.Distinct().Count());
        Assert.All(names, name => Assert.NotEmpty(models.Models[name].Pieces));
    }

    private static int CountSaves(PlayerFiles playerFiles)
    {
        return new SaveSlots(playerFiles, count: 1).GetGame(0)!.Number;
    }
}
