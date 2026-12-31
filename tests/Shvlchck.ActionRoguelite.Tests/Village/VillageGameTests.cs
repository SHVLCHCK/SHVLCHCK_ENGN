// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Inventory;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Village;

/// <summary>The village played in the real game, with one kind of control at a time, and the whole way through it.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class VillageGameTests
{
    private const int Plenty = 2000;

    /// <summary>Walks to the bakery's place, builds, walks on to the well and climbs down.</summary>
    /// <summary>Keys and a gamepad play the same actions, and <see cref="EveryActionOfTheVillageHasAKeyAndAButton"/> says that both have them.</summary>
    [Theory]
    [InlineData("swing")]
    [InlineData("menu-select")]
    public void SheBuildsAndClimbsDownWithTheActions(string use)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartInVillage(Plenty);
        VillageVisit village = game.Game.Flow.Village!;

        Walk(game, "move-up", () => village.Feet.Y >= 8f);
        Walk(game, "move-left", () => village.Target is { Kind: VillageTargetKind.Place, Name: "oven" });
        game.Play($"press {use}");

        Assert.Equal((1, Plenty - 40), (village.Stay.State.GetLevel("oven"), village.Stay.KeptBricks));

        // It takes a moment to rise, and another press in this time pays nothing.
        game.Play($"press {use}\nwait 1 step");
        Assert.Equal(1, village.Stay.State.GetLevel("oven"));
        // The Landlord writes while the bakery rises, and the letter is put away first.
        game.Play($"wait 120 steps\npress pause\nwait 1 step\npress {use}");
        Assert.Equal(2, village.Stay.State.GetLevel("oven"));

        Walk(game, "move-down", () => village.Feet.Y <= 7.2f);
        Walk(game, "move-right", () => village.Target.Kind == VillageTargetKind.Well);
        game.Play($"press {use}");
        Assert.Equal(GameScreen.Well, game.Game.Flow.Screen);
        game.Play("press menu-select");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Equal(2, game.Game.Flow.Run.Belongings.Cakes);
    }

    [Fact]
    public void EveryActionOfTheVillageHasAKeyAndAButton()
    {
        using GameData data = TestRoom.OpenGame();
        var actions = data.Read(InputFile.FileName, InputFile.Format).Actions;

        Assert.All(new[] { "move-left", "move-right", "move-up", "move-down", "swing", "menu-select", "menu-back", "pause", "bag", "swap" }, action =>
        {
            string[] controls = [.. actions[action].Select(control => control.ToString())];
            Assert.Contains(controls, control => control.StartsWith("Key", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(controls, control => control.StartsWith("Gamepad", StringComparison.OrdinalIgnoreCase));
        });
    }

    [Fact]
    public void SheBuildsWithTheMouseAlone()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartInVillage(Plenty);
        VillageVisit village = game.Game.Flow.Village!;
        VillageBuilding oven = village.Stay.Rules.Find("oven");

        Click(game, VillageVisit.ToPlace(oven.At) - new Vector2(0f, 0.6f));
        game.Play("wait 120 steps");
        Assert.Equal("oven", village.Target.Name);
        Assert.Equal(0, village.Stay.State.GetLevel("oven"));
        Click(game, VillageVisit.ToPlace(oven.At));

        Assert.Equal(1, village.Stay.State.GetLevel("oven"));
        game.Play("wait 120 steps\npress pause\nwait 1 step");

        Click(game, VillageVisit.ToPlace(village.Stay.Rules.File.Well));
        game.Play("wait 120 steps");
        Click(game, VillageVisit.ToPlace(village.Stay.Rules.File.Well));
        Assert.Equal(GameScreen.Well, game.Game.Flow.Screen);
    }

    /// <summary>She has enough bricks. The text beside the smithy says what is missing, and changes as soon as there is room.</summary>
    [Fact]
    public void AFullBagAndChestSayWhySheCannotBuild()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartInVillage(Plenty, prepare: TestVillage.FillEverything);
        VillageVisit village = game.Game.Flow.Village!;
        Walk(game, "move-up", () => village.Feet.Y >= 8f);
        Walk(game, "move-right", () => village.Target is { Kind: VillageTargetKind.Place, Name: "anvil" });
        Assert.Contains("are full", village.FindPrompt(), StringComparison.Ordinal);

        game.Play("press swing");
        Assert.Equal((0, Plenty), (village.Stay.State.GetLevel("anvil"), village.Stay.KeptBricks));

        village.Stay.Belongings.Grids.Take(new SquarePlace(Belongings.Chest, 0), out _);
        Assert.DoesNotContain("are full", village.FindPrompt(), StringComparison.Ordinal);
        game.Play("press swing");
        Assert.True(village.Stay.Belongings.Has("pickaxe"));
    }

    [Fact]
    public void AVillagerSaysSomethingElseAfterSomethingWasBuilt()
    {
        string before = TalkToTheBaker(Plenty, isBuilt: false);
        string after = TalkToTheBaker(Plenty, isBuilt: true);

        Assert.NotEqual(before, after);
        Assert.NotEmpty(before);
    }

    /// <summary>The villagers breathe, look at her when she is near, and the one who talks moves.</summary>
    [Fact]
    public void ATalkInTheVillageLooksLikeItsPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartInVillage(Plenty, isBakeryBuilt: true, canTakeScreenshots: true);
        VillageVisit village = game.Game.Flow.Village!;
        AskTheBaker(game, village, talkSteps: 40);

        Assert.NotNull(game.Game.Flow.Talk);
        SavedPicture.AssertLooksLike("VillageTalk.png", game.TakeScreenshot());
    }

    [Fact]
    public void ThePauseMenuOfTheVillageLeadsBackAndToTheTitleScreen()
    {
        using HeadlessGame<ActionRogueliteGame> game = StartInVillage(0);
        game.Play("press pause");
        Assert.Equal(GameScreen.VillagePaused, game.Game.Flow.Screen);

        game.Play("press menu-back");
        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);

        game.Play("press pause\npress menu-up\npress menu-select");
        Assert.Equal((GameScreen.Title, null), (game.Game.Flow.Screen, game.Game.Flow.Village));
    }

    [Fact]
    public void WalkingThroughTheVillageMakesNoGarbage()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, Plenty);
        using GameData data = TestRoom.OpenGame();
        FightFiles fight = FightFiles.Load(data);
        VillageVisit visit = new(stay, fight.Heroine.Walk, fight.Village.Map, TestRoom.StepsPerSecond);
        visit.Step(Vector2.Zero, isUsing: false);
        visit.FindPrompt();

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                visit.Step(step % 2 == 0 ? Vector2.UnitX : -Vector2.UnitX, isUsing: false);
                visit.FindPrompt();
            }
        });
    }

    /// <summary>From an empty village to all nine moments of building, one night after another.</summary>
    [Fact]
    public void TheAutomaticPlayerBuildsTheWholeVillage()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        using GameData data = TestRoom.OpenGame();
        NightRun run = TestNight.Create(data, playerFiles, isNewGame: true);
        FightFiles fight = FightFiles.Load(data);
        int nights = 0;
        VillageStay stay = new(fight, run.Save);

        while (!TestVillage.IsFinished(stay) && nights < 100)
        {
            TestVillage.PlayNight(run, nights);
            nights++;
            stay = new(fight, run.Save);
            TestVillage.TidyBag(stay);
            TestVillage.BuildAll(stay);
        }

        Assert.True(TestVillage.IsFinished(stay), $"After {nights} nights, {string.Join(", ", stay.State.Home)} are home, with {stay.KeptBricks} bricks.");
    }

    private static string TalkToTheBaker(int bricks, bool isBuilt)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartInVillage(bricks, isBuilt);
        VillageVisit village = game.Game.Flow.Village!;
        AskTheBaker(game, village, talkSteps: 200);

        Assert.NotNull(game.Game.Flow.Talk);
        return string.Join(" ", Enumerable.Range(0, village.Stay.Rules.File.Talk.VisibleLines).Select(game.Game.Flow.Talk.Text.GetVisibleLine));
    }

    /// <summary>Walks to the baker, and lets the baker talk for some steps.</summary>
    private static void AskTheBaker(HeadlessGame<ActionRogueliteGame> game, VillageVisit village, int talkSteps)
    {
        Villager baker = village.Stay.Rules.File.Villagers.First(villager => villager.Word == "Baker");

        Click(game, VillageVisit.ToPlace(baker.At));
        game.Play("wait 120 steps");
        Click(game, VillageVisit.ToPlace(baker.At));
        game.Play($"wait {talkSteps} steps");
    }

    private static HeadlessGame<ActionRogueliteGame> StartInVillage(
        int bricks, bool isBakeryBuilt = false, bool canTakeScreenshots = false, Action<VillageStay>? prepare = null)
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, bricks);
        prepare?.Invoke(stay);

        if (isBakeryBuilt)
        {
            stay.Build("oven");
        }

        HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
            start => new ActionRogueliteGame(start), canTakeScreenshots: canTakeScreenshots, screenSize: new ScreenSize(640, 360), playerFiles: playerFiles);
        game.Play("press menu-select\nwait 1 step");
        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);

        if (game.Game.Flow.Reading is not null)
        {
            game.Play("press pause\nwait 1 step");
        }

        return game;
    }

    private static void Walk(HeadlessGame<ActionRogueliteGame> game, string control, Func<bool> isThere)
    {
        for (int step = 0; step < 300 && !isThere(); step++)
        {
            game.Play($"hold {control} for 1 step");
        }

        Assert.True(isThere(), $"She is at {game.Game.Flow.Village!.Feet}.");
    }

    /// <summary>Clicks a place on the ground of the village.</summary>
    private static void Click(HeadlessGame<ActionRogueliteGame> game, Vector2 place)
    {
        Vector2 pixel = game.Game.FindVillagePixel(place);
        game.Play(FormattableString.Invariant($"move mouse to {(int)pixel.X} {(int)pixel.Y}\npress menu-click\nwait 2 steps"));
    }
}
