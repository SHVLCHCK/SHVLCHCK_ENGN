// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Carrying;

/// <summary>The page with the bag, played in the real game with one kind of control at a time.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class BagPageTests
{
    private const string RestingPlace = "rope-chamber";
    private static readonly ScreenSize Wide = new(1280, 720);
    private static readonly ScreenSize Narrow = new(480, 800);

    /// <summary>The window of the game that was started last. It decides which of the two layouts shows.</summary>
    private ScreenSize windowSize;

    /// <summary>Puts on a hat, takes it off, sends something into the chest, halves, sorts, lays down and leaves, and each step has to work.</summary>
    [Fact]
    public void EverythingWorksWithKeysAlone()
    {
        using HeadlessGame<ActionRogueliteGame> game = OpenInVillage(Wide);
        ThingGrids grids = GetGrids(game);
        Choose(game, new SquarePlace(Belongings.Bag, FindInBag(grids, "candle-helmet")));

        game.Play("press bag-use");
        Assert.Equal("candle-helmet", grids[new(Belongings.Worn, 2)].Thing);
        Choose(game, new SquarePlace(Belongings.Worn, 2));
        game.Play("press bag-use");
        Assert.True(grids[new(Belongings.Worn, 2)].IsEmpty);

        // Picking up, carrying and putting down with the arrows and one key.
        SquarePlace hat = new(Belongings.Bag, FindInBag(grids, "candle-helmet"));
        Choose(game, hat);
        game.Play("press menu-select");
        Assert.Equal(hat, game.Game.Flow.BagPage!.Carried);
        CarryTo(game, new SquarePlace(Belongings.Chest, 9));
        game.Play("press menu-select");
        Assert.Equal("candle-helmet", grids[new(Belongings.Chest, 9)].Thing);

        game.Play("press bag-send");
        Assert.Equal(1, grids.Count(Belongings.Bag, "candle-helmet"));
        SquarePlace cakes = new(Belongings.Bag, FindInBag(grids, "honey-cake"));
        Choose(game, cakes);
        game.Play("press bag-halve");
        Assert.Equal((1, 2), (grids[cakes].Count, grids.Count(Belongings.Bag, "honey-cake")));
        game.Play("press bag-sort");
        Assert.Equal("pickaxe", grids[new(Belongings.Bag, 0)].Thing);

        game.Play("press menu-back");
        Assert.Equal((GameScreen.Village, null), (game.Game.Flow.Screen, game.Game.Flow.BagPage));
    }

    /// <summary>Only in the tunnels there is ground to lay a thing on.</summary>
    [Fact]
    public void AThingCanBeLaidDownWithKeysAlone()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide);
        ThingGrids grids = GetGrids(game);
        Choose(game, new SquarePlace(Belongings.Bag, FindInBag(grids, "pickaxe")));

        game.Play("press bag-put-down");
        Assert.Single(game.Game.Flow.Visit.Ground.All, thing => thing.Stack.Thing == "pickaxe");

        game.Play("press menu-back");
        Assert.Equal((GameScreen.Playing, null), (game.Game.Flow.Screen, game.Game.Flow.BagPage));
    }

    /// <summary>The names of the actions are the same for both, so the file has to give each of them a key and a button.</summary>
    [Fact]
    public void EveryActionOfThePageHasAKeyAndAButtonThatDoesNothingElseThere()
    {
        using GameData data = TestRoom.OpenGame();
        Dictionary<string, string[]> actions = data.Read(InputFile.FileName, InputFile.Format).Actions.ToDictionary(
            action => action.Key, action => action.Value.Select(control => JsonNamingPolicy.CamelCase.ConvertName(control.ToString())).ToArray());
        string[] used =
        [
            .. new[] { "menu-left", "menu-right", "menu-up", "menu-down", "menu-select", "menu-back" }
                .Concat(BagInput.Commands.Select(command => command.Action)),
        ];

        Assert.All(used, action => Assert.Contains(actions[action], control => control.StartsWith("key", StringComparison.Ordinal)));
        Assert.All(used, action => Assert.Contains(actions[action], control => control.StartsWith("gamepad", StringComparison.Ordinal)));
        string[] controls = [.. used.SelectMany(action => actions[action])];
        Assert.Equal(controls.Distinct(), controls);
        Assert.Contains(actions["eat"], control => control.StartsWith("gamepad", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EverythingWorksWithTheMouseAlone(bool isNarrow)
    {
        ScreenSize size = isNarrow ? Narrow : Wide;
        using HeadlessGame<ActionRogueliteGame> game = OpenInVillage(size);
        ThingGrids grids = GetGrids(game);
        SquarePlace boots = new(Belongings.Bag, FindInBag(grids, "rolling-boots"));
        SquarePlace onFeet = new(Belongings.Worn, 3);

        // Dragging with the button down.
        game.Play($"{MoveTo(size, boots)}\nhold menu-click for 3 steps\nwait 1 step");
        game.Play($"press menu-back");
        Assert.Equal(GameScreen.Bag, game.Game.Flow.Screen);
        Drag(game, size, boots, onFeet);
        Assert.Equal("rolling-boots", grids[onFeet].Thing);

        // Clicking on the thing and then on its new square, and on a button.
        Click(game, size, onFeet);
        Click(game, size, new SquarePlace(Belongings.Chest, 39));
        Assert.Equal("rolling-boots", grids[new(Belongings.Chest, 39)].Thing);
        Click(game, size, new SquarePlace(Belongings.Chest, 39));
        Press(game, size, BagCommand.Send);
        Assert.Equal(1, grids.Count(Belongings.Bag, "rolling-boots"));

        Click(game, size, new SquarePlace(Belongings.Bag, FindInBag(grids, "honey-cake")));
        Press(game, size, BagCommand.Halve);
        Assert.Equal(2, grids.List().Count(placed => placed.Stack.Thing == "honey-cake"));
        Press(game, size, BagCommand.Sort);
        Assert.Single(grids.List(), placed => placed.Stack.Thing == "honey-cake");

        Click(game, size, new SquarePlace(Belongings.Bag, FindInBag(grids, "clover")));
        Press(game, size, BagCommand.Use);
        Assert.Equal("clover", grids[new(Belongings.Worn, 4)].Thing);
        game.Play($"{MoveTo(size, new SquarePlace(Belongings.Worn, 4))}\npress bag-use-at-mouse");
        Assert.True(grids[new(Belongings.Worn, 4)].IsEmpty);

        Press(game, size, BagCommand.Close);
        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);
    }

    [Fact]
    public void AThingCanBeLaidDownWithTheMouseAlone()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide);
        ThingGrids grids = GetGrids(game);

        Click(game, Wide, new SquarePlace(Belongings.Bag, FindInBag(grids, "clover")));
        Press(game, Wide, BagCommand.PutDown);
        Assert.Single(game.Game.Flow.Visit.Ground.All, thing => thing.Stack.Thing == "clover");
        Press(game, Wide, BagCommand.Close);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    /// <summary>Every square can be reached with four keys, in both layouts, and nothing is outside of the window or on top of something else.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(480, 800)]
    [InlineData(640, 360)]
    [InlineData(1000, 900)]
    public void EverySquareHasItsPlaceInTheWindow(int width, int height)
    {
        ScreenSize size = new(width, height);
        using HeadlessGame<ActionRogueliteGame> game = OpenInVillage(size);
        BagPage page = game.Game.Flow.BagPage!;
        BagLayout layout = BagLayout.Choose(LoadLook(), size);
        Assert.Equal(12 + 40 + 5, page.Places.Count);
        Menus.MenuBox[] boxes = [.. page.Places.Select(layout.GetSquare), .. Enumerable.Range(0, 6).Select(layout.GetButton)];

        foreach (Menus.MenuBox box in boxes)
        {
            Assert.True(box.Left >= 0f && box.Top >= 0f && box.Right <= layout.Look.Width && box.Bottom <= layout.Look.Height, $"{box} is outside.");
            Assert.Single(boxes, other => box.Left < other.Right && other.Left < box.Right && box.Top < other.Bottom && other.Top < box.Bottom);
        }

        Assert.All(page.Places, place => Assert.Equal(place, page.FindPlace(page.GetMiddle(place, size), size)));
        Choose(game, new SquarePlace(Belongings.Chest, 39));
        Choose(game, new SquarePlace(Belongings.Worn, 0));
        Choose(game, new SquarePlace(Belongings.Bag, 11));
    }

    [Fact]
    public void TheChestIsShutAwayFromRestingPlaces()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide, "treasure-corner", isWon: true);
        BagPage page = game.Game.Flow.BagPage!;
        Assert.Equal((false, 17), (page.IsChestOpen, page.Places.Count));

        Choose(game, new SquarePlace(Belongings.Bag, 0));
        game.Play("press bag-send");

        Assert.Contains("village", page.Message);
        Assert.All(game.Game.Flow.Run.Belongings.Grids.GetSquares(Belongings.Chest).ToArray(), stack => Assert.True(stack.IsEmpty));
    }

    [Fact]
    public void TheBagStaysShutWhileThereIsAFight()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start(Wide);
        game.Game.Flow.Run.TryRoom("first");
        game.Play("wait 90 steps\npress bag");
        Assert.Equal((GameScreen.Playing, CarryingNewsKind.FightGoesOn), (game.Game.Flow.Screen, game.Game.Flow.Visit.News.Kind));
    }

    [Fact]
    public void ARefusedMoveSaysWhy()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide);
        BagPage page = game.Game.Flow.BagPage!;
        SquarePlace helmet = new(Belongings.Bag, FindInBag(game.Game.Flow.Run.Belongings.Grids, "candle-helmet"));

        Drag(game, Wide, helmet, new SquarePlace(Belongings.Worn, 3));
        Assert.Equal(LoadLook().GetText(MoveAnswer.NotAccepted), page.Message);
        Choose(game, new SquarePlace(Belongings.Worn, 0));
        game.Play("press bag-use");
        Assert.Equal(LoadLook().GetText(MoveAnswer.IsNeeded), page.Message);
    }

    /// <summary>What she puts on counts as soon as she wears it: speed, hearts, tool and all.</summary>
    [Fact]
    public void WhatShePutsOnCountsAtOnce()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide);
        NightRun run = game.Game.Flow.Run;
        run.Belongings.Grids.Add(Belongings.Bag, new ThingStack("cooking-pot"));
        run.Belongings.Grids.Add(Belongings.Bag, new ThingStack("felt-slippers"));
        float speed = run.Visit.Files.Heroine.Walk.TilesPerSecond;
        Use("cooking-pot");
        Use("felt-slippers");
        Use("pickaxe");

        Assert.Equal((5, 7, "pickaxe"), (run.Health, run.MostHealth, run.Visit.Tool.Name));
        Assert.Equal(speed * 0.92f * 1.1f, run.Visit.Files.Heroine.Walk.TilesPerSecond, 0.001f);

        void Use(string thing)
        {
            Choose(game, new SquarePlace(Belongings.Bag, FindInBag(run.Belongings.Grids, thing)));
            game.Play("press bag-use");
        }
    }

    [Fact]
    public void ACakeCanBeEatenOnThePageAndOutsideOfIt()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide);
        NightRun run = game.Game.Flow.Run;
        SquarePlace cakes = new(Belongings.Bag, FindInBag(run.Belongings.Grids, "honey-cake"));
        Choose(game, cakes);
        game.Play("press bag-use");
        Assert.Equal((2, "She has all her hearts. The honey cake can wait."), (run.Belongings.Cakes, game.Game.Flow.BagPage!.Message));

        run.TryRoom(RestingPlace, like: SavedNight.Begin(1) with { Health = 1 });
        game.Play("press menu-back\npress bag");
        Choose(game, cakes);
        game.Play("press bag-use");
        Assert.Equal((1, 3), (run.Belongings.Cakes, run.Health));
        game.Play("press menu-back\npress eat");
        Assert.Equal((0, 5), (run.Belongings.Cakes, run.Health));
        game.Play("press eat");
        Assert.Equal((0, CarryingNewsKind.NotHungry), (run.Belongings.Cakes, run.Visit.News.Kind));
    }

    [Theory]
    [InlineData("Bag.png", 640, 360)]
    [InlineData("BagNarrow.png", 400, 640)]
    public void ThePageLooksLikeItsPicture(string fileName, int width, int height)
    {
        using HeadlessGame<ActionRogueliteGame> game = OpenInVillage(new ScreenSize(width, height));
        Fill(game);
        SavedPicture.AssertLooksLike(fileName, game.TakeScreenshot());
    }

    [Fact]
    public void AFullBagLooksLikeItsPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = OpenInVillage(new ScreenSize(640, 360));
        FillUp(game);
        SavedPicture.AssertLooksLike("BagIsFull.png", game.TakeScreenshot());
    }

    /// <summary>The wall of soft earth in the first room is at the right, behind the pillar.</summary>
    [Fact]
    public void WithTheHelmetSoftWallsGlow()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(new ScreenSize(640, 360));
        game.Play("press menu-back");
        game.Game.Flow.Run.TryRoom("first");
        game.Play("wait 2 steps");
        Color before = game.TakeScreenshot().GetPixel(510, 115);
        ThingGrids grids = game.Game.Flow.Run.Belongings.Grids;
        grids.Send(new SquarePlace(Belongings.Bag, FindInBag(grids, "candle-helmet")), Belongings.Worn);
        game.Game.Flow.Run.CountWorn();
        Color after = game.TakeScreenshot().GetPixel(510, 115);
        Assert.True(after.Green > before.Green * 1.2f, $"It was {before} and is {after}.");
    }

    /// <summary>The page is open for long, so its frames must not pile up.</summary>
    [Fact]
    public void AnOpenPageMakesNoGarbageInItsSteps()
    {
        using HeadlessGame<ActionRogueliteGame> game = Open(Wide);
        BagPage page = game.Game.Flow.BagPage!;
        BagInput rest = new(new Dragging.DragInput { ScreenSize = Wide, MousePosition = new Vector2(300f, 130f) });
        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                page.Step(rest);
            }
        });
    }

    /// <summary>Everything that the pictures of the report need, large. It writes files, so it only runs when somebody asks for them.</summary>
    [Fact]
    public void LargePicturesAreRecordedWhenAskedFor()
    {
        if (Environment.GetEnvironmentVariable("ACTIONROGUELITE_PICTURES") is not string folder)
        {
            return;
        }

        foreach ((string name, ScreenSize size, Action<HeadlessGame<ActionRogueliteGame>> prepare) in new (string, ScreenSize, Action<HeadlessGame<ActionRogueliteGame>>)[]
        {
            ("bag", Wide, Fill), ("bag-narrow", new ScreenSize(660, 1060), Fill), ("bag-full", Wide, FillUp), ("bag-carrying", Wide, CarryBoots),
            ("bag-tool", Wide, ComparePickaxe), ("bag-tool-narrow", new ScreenSize(660, 1090), ComparePickaxe), ("ground", Wide, StandAtRefusedThing),
            ("walls", Wide, SeeSoftWalls),
        })
        {
            bool isInTheTunnels = name is "ground" or "walls";
            using HeadlessGame<ActionRogueliteGame> game = isInTheTunnels ? Open(size) : OpenInVillage(size);
            prepare(game);
            game.TakeScreenshot().SavePng(Path.Combine(folder, $"{name}.png"));
        }

        using HeadlessGame<ActionRogueliteGame> shut = Open(Wide, "treasure-corner", isWon: true);
        shut.TakeScreenshot().SavePng(Path.Combine(folder, "bag-chest-shut.png"));
    }

    /// <summary>She wears some things, has bricks and more in the chest, and the hint compares two hats.</summary>
    private void Fill(HeadlessGame<ActionRogueliteGame> game)
    {
        ThingGrids grids = GetGrids(game);
        grids.Send(new SquarePlace(Belongings.Bag, FindInBag(grids, "candle-helmet")), Belongings.Worn);
        grids.Send(new SquarePlace(Belongings.Bag, FindInBag(grids, "rolling-boots")), Belongings.Worn);
        grids.Add(Belongings.Bag, new ThingStack("red-hat"));
        grids.Add(Belongings.Bag, new ThingStack(CarryingRules.Brick, 27));

        foreach (string thing in new[] { "cooking-pot", "beekeeper-hat", "felt-slippers", "hobnailed-boots", "badger-boots", "cracked-bell", "honey-spoon", "horseshoe" })
        {
            grids.Add(Belongings.Chest, new ThingStack(thing));
        }

        grids.Add(Belongings.Chest, new ThingStack(CarryingRules.Brick, 74));
        Choose(game, new SquarePlace(Belongings.Bag, FindInBag(grids, "red-hat")));
    }

    private void FillUp(HeadlessGame<ActionRogueliteGame> game)
    {
        Fill(game);
        ThingGrids grids = GetGrids(game);
        grids.Add(Belongings.Bag, new ThingStack(CarryingRules.Brick, grids.CountRoom(Belongings.Bag, new ThingStack(CarryingRules.Brick))));
        Choose(game, new SquarePlace(Belongings.Chest, 0));
        game.Play("press bag-send");
        Assert.Equal(LoadLook().GetText(MoveAnswer.NoRoom), game.Game.Flow.BagPage!.Message);
    }

    private void CarryBoots(HeadlessGame<ActionRogueliteGame> game)
    {
        Fill(game);
        Choose(game, new SquarePlace(Belongings.Chest, 3));
        game.Play("press menu-select");
        CarryTo(game, new SquarePlace(Belongings.Worn, 3));
    }

    private void ComparePickaxe(HeadlessGame<ActionRogueliteGame> game)
    {
        Fill(game);
        Choose(game, new SquarePlace(Belongings.Bag, FindInBag(GetGrids(game), "pickaxe")));
    }

    /// <summary>The bag is full of bricks, and she stands at a hat that somebody put down.</summary>
    private void StandAtRefusedThing(HeadlessGame<ActionRogueliteGame> game)
    {
        NightRun run = game.Game.Flow.Run;
        ThingGrids grids = run.Belongings.Grids;
        run.Visit.PutDown(new SquarePlace(Belongings.Bag, FindInBag(grids, "candle-helmet")));
        grids.Add(Belongings.Bag, new ThingStack(CarryingRules.Brick, grids.CountRoom(Belongings.Bag, new ThingStack(CarryingRules.Brick))));
        game.Play("press menu-back\nhold move-left for 45 steps\nhold move-right for 40 steps");
    }

    /// <summary>With the helmet on, the walls that can be dug through glow.</summary>
    private void SeeSoftWalls(HeadlessGame<ActionRogueliteGame> game)
    {
        NightRun run = game.Game.Flow.Run;
        run.TryRoom("first");
        ThingGrids grids = run.Belongings.Grids;
        grids.Send(new SquarePlace(Belongings.Bag, FindInBag(grids, "candle-helmet")), Belongings.Worn);
        run.CountWorn();
        game.Play("press menu-back\nwait 20 steps");
    }

    /// <summary>The bag of the page that is open: hers in the tunnels, or the one in the village.</summary>
    private static ThingGrids GetGrids(HeadlessGame<ActionRogueliteGame> game)
    {
        return game.Game.Flow.BagPage!.Holder.Belongings.Grids;
    }

    /// <summary>The bag in the village, where the storage chest stands, with every tool and jar.</summary>
    private HeadlessGame<ActionRogueliteGame> OpenInVillage(ScreenSize screenSize)
    {
        windowSize = screenSize;
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (GameData data = TestRoom.OpenGame())
        {
            FightFiles fight = FightFiles.Load(data);
            NightSave save = new(playerFiles, TextWriter.Null);
            save.WriteVillage(save.ReadVillage(), fight.Carrying.ListEverything());
        }

        HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
            start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: screenSize, playerFiles: playerFiles);
        game.Play("press menu-select");

        if (game.Game.Flow.Reading is not null)
        {
            game.Play("press pause");
        }

        game.Play("press bag");
        Assert.Equal(GameScreen.Bag, game.Game.Flow.Screen);
        return game;
    }

    private static int FindInBag(ThingGrids grids, string thing)
    {
        return grids.Find(Belongings.Bag, thing)!.Value.Square;
    }

    /// <summary>Goes to a square with the four keys, one press at a time, as a player does who looks where the frame is.</summary>
    private void Choose(HeadlessGame<ActionRogueliteGame> game, SquarePlace goal)
    {
        // After the mouse, the first key only shows where the keys are.
        Walk(game, goal, () => game.Game.Flow.BagPage!.Chosen);
    }

    private void CarryTo(HeadlessGame<ActionRogueliteGame> game, SquarePlace goal)
    {
        Walk(game, goal, () => game.Game.Flow.BagPage!.Goal);
    }

    /// <summary>Looks for the way by trying all keys from each square, because that is what decides whether a square can be reached at all.</summary>
    private void Walk(HeadlessGame<ActionRogueliteGame> game, SquarePlace goal, Func<SquarePlace?> getNow)
    {
        BagPage page = game.Game.Flow.BagPage!;
        HashSet<(SquarePlace?, string)> tried = [];

        for (int press = 0; press < 200 && getNow() != goal; press++)
        {
            Vector2 way = getNow() is SquarePlace now ? page.GetMiddle(goal, windowSize) - page.GetMiddle(now, windowSize) : Vector2.UnitX;
            string[] keys =
            [
                .. new[] { ("menu-right", Vector2.UnitX), ("menu-left", -Vector2.UnitX), ("menu-down", Vector2.UnitY), ("menu-up", -Vector2.UnitY) }
                    .OrderByDescending(key => Vector2.Dot(key.Item2, way)).Select(key => key.Item1),
            ];
            string next = keys.FirstOrDefault(key => !tried.Contains((getNow(), key))) ?? keys[press % keys.Length];
            tried.Add((getNow(), next));
            game.Play($"press {next}");
        }

        Assert.Equal(goal, getNow());
    }

    private static string MoveTo(ScreenSize size, SquarePlace place)
    {
        BagLayout layout = BagLayout.Choose(LoadLook(), size);
        return MoveTo(layout.Fit.ToScreen(layout.GetSquare(place).Center));
    }

    private static string MoveTo(Vector2 place)
    {
        return FormattableString.Invariant($"move mouse to {(int)place.X} {(int)place.Y}");
    }

    private static void Click(HeadlessGame<ActionRogueliteGame> game, ScreenSize size, SquarePlace place)
    {
        game.Play($"{MoveTo(size, place)}\npress menu-click\nwait 2 steps");
    }

    private static void Press(HeadlessGame<ActionRogueliteGame> game, ScreenSize size, BagCommand command)
    {
        BagLookFile look = LoadLook();
        BagLayout layout = BagLayout.Choose(look, size);
        int button = look.Buttons.Select((entry, number) => (entry, number)).First(entry => entry.entry.Command == command).number;
        game.Play($"{MoveTo(layout.Fit.ToScreen(layout.GetButton(button).Center))}\npress menu-click\nwait 2 steps");
    }

    private static void Drag(HeadlessGame<ActionRogueliteGame> game, ScreenSize size, SquarePlace from, SquarePlace to)
    {
        game.Play($"{MoveTo(size, from)}\nwait 1 step\nhold menu-click for 1 step\n{MoveTo(size, to)}\nhold menu-click for 3 steps\nwait 1 step");
    }

    private static BagLookFile LoadLook()
    {
        using GameData data = TestRoom.OpenGame();
        return BagLookFile.Load(data);
    }

    private HeadlessGame<ActionRogueliteGame> Open(ScreenSize screenSize, string room = RestingPlace, bool isWon = false)
    {
        HeadlessGame<ActionRogueliteGame> game = Start(screenSize);
        game.Game.Flow.Run.TryRoom(room);

        if (isWon)
        {
            game.Game.Flow.Run.PlayToQuiet();
        }

        game.Play("press bag");
        Assert.Equal(GameScreen.Bag, game.Game.Flow.Screen);
        return game;
    }

    private HeadlessGame<ActionRogueliteGame> Start(ScreenSize screenSize)
    {
        windowSize = screenSize;
        HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: screenSize);
        game.Play("press menu-select\npress pause\npress menu-select\npress menu-select");
        return game;
    }
}
