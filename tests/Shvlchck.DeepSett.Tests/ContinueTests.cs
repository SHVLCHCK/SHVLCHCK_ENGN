// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.DeepSett.Tests.Saving;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Saving;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.DeepSett.Tests;

/// <summary>Plays the whole game without a window, stops it at every kind of moment, and goes on with the saved game.</summary>
public sealed class ContinueTests : IDisposable
{
    private const string LeaveFirstArea = "hold move-right for 90 steps";
    private const string BeatTheRat = "press move-right\npress swing\nwait 30 steps\npress swing\nwait 60 steps";

    /// <summary>The last line of the pause menu.</summary>
    private const string GoToTitle = "press pause\npress menu-up\npress menu-select";

    private static readonly string[] FirstArea = ["#F.......#", "#S..A...E#"];
    private static readonly string[] SecondArea = ["F.........", "E..A.....S"];
    private static readonly string[] SecondAreaWithRat = ["F.........", "E..A..r..S"];

    /// <summary>The place A in either area.</summary>
    private static readonly Vector2 ArrivalInSecondArea = new(3.5f, 0f);

    private readonly TemporaryDataFolder folder = new();
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public ContinueTests()
    {
        folder.DrawTwoAreas(FirstArea, SecondArea);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ANewGameIsSavedAtOnce()
    {
        using HeadlessGame<DeepSettGame> game = Start();
        Assert.Null(ReadSlot(0));

        game.Play("press menu-select");

        SavedGame saved = ReadSlot(0)!;
        Assert.Equal(("First", "areas/first.json", 1.5f, 0f, "Down"), (saved.Title, saved.AreaPath, saved.X, saved.Y, saved.Direction));
        Assert.Equal(5, saved.Numbers["hitsLeft"]);
    }

    [Fact]
    public void AnExitLeadsToThePlaceInTheOtherAreaAndBack()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);

        Assert.Equal(("Second", ArrivalInSecondArea, Facing.Right), (game.Game.Area.Name, game.Game.Hero.Feet, game.Game.Hero.Walker.Facing));
        Assert.Equal("areas/second.json", ReadSlot(0)!.AreaPath);

        // The exit is at the left there.
        game.Play("hold move-left for 60 steps");
        PlayUntilArrived(game);

        Assert.Equal(("First", new Vector2(4.5f, 0f)), (game.Game.Area.Name, game.Game.Hero.Feet));
        Assert.Equal("areas/first.json", ReadSlot(0)!.AreaPath);
    }

    /// <summary>Stops the game after every few steps of the way. It goes on either where the way began or where it ends, and never between.</summary>
    [Fact]
    public void WhoeverQuitsBetweenTwoAreasIsInOneOfThem()
    {
        HashSet<string> areas = [];

        for (int steps = 0; steps <= 48; steps += 4)
        {
            PlayerFiles files = PlayerFiles.InMemory();

            using (HeadlessGame<DeepSettGame> game = Start(files))
            {
                game.Play("press menu-select");
                PlayUntilLeaving(game);
                game.Play($"hold move-right for {steps + 1} steps");
            }

            using HeadlessGame<DeepSettGame> next = Start(files);
            next.Play("press menu-select\nwait 5 steps");
            (string Name, Vector2 Feet) place = (next.Game.Area.Name, next.Game.Hero.Feet);
            Assert.Contains(place, new[] { ("First", new Vector2(1.5f, 0f)), ("Second", ArrivalInSecondArea) });
            Assert.Contains("\"cover\": 0,", next.GetState().ToJson(), StringComparison.Ordinal);
            areas.Add(place.Name);
        }

        Assert.Equal(["First", "Second"], areas);
    }

    [Fact]
    public void NothingMovesWhileThePictureIsCovered()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        PlayUntilLeaving(game);
        int runSteps = game.Game.Run.Events.StepCount;
        Vector2 feet = game.Game.Hero.Feet;

        game.Play("hold move-left and swing for 5 steps");
        Assert.Equal((runSteps, feet), (game.Game.Run.Events.StepCount, game.Game.Hero.Feet));

        // A pause stops the way too, and it goes on afterwards.
        game.Play("press pause\nwait 200 steps");
        Assert.Equal((GameScreen.Paused, "First"), (game.Game.Flow.Screen, game.Game.Area.Name));

        game.Play("press menu-select");
        PlayUntilArrived(game);
        Assert.Equal("Second", game.Game.Area.Name);
    }

    [Fact]
    public void WhoeverLeavesForTheTitleScreenBetweenTwoAreasGoesOnAtTheLastSave()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        PlayUntilLeaving(game);

        game.Play($"wait 3 steps\n{GoToTitle}\nwait 100 steps");
        Assert.Equal((GameScreen.Title, "First"), (game.Game.Flow.Screen, game.Game.Area.Name));

        game.Play("press menu-select\nwait 100 steps");
        Assert.Equal(("First", game.Game.Area.Start), (game.Game.Area.Name, game.Game.Hero.Feet));
    }

    [Fact]
    public void RestingGivesAllHitsBackAndSaves()
    {
        folder.DrawTwoAreas(FirstArea, SecondAreaWithRat);
        ReachFurther();
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);
        PlayUntil(game, () => game.Game.Hero.HitsLeft == 4);
        game.Play($"wait 60 steps\n{BeatTheRat}");
        Assert.Empty(game.Game.Run.Enemies.All);
        int hitsBefore = game.Game.Hero.HitsLeft;
        Assert.InRange(hitsBefore, 1, 4);

        GoToTheFire(game);
        game.Play("press use");

        Assert.Equal(5, game.Game.Hero.HitsLeft);
        SavedGame saved = ReadSlot(0)!;
        Assert.Equal(("Second", 5), (saved.Title, saved.Numbers["hitsLeft"]));
        Assert.Equal(new SavedTile { Column = 6, Row = 0 }, Assert.Single(saved.Tiles["areas/second.json"]["beaten"]));

        using HeadlessGame<DeepSettGame> next = StartPlaying();
        Assert.Equal(("Second", new Vector2(saved.X, saved.Y)), (next.Game.Area.Name, next.Game.Hero.Feet));
        Assert.InRange(Vector2.Distance(game.Game.Hero.Feet, next.Game.Hero.Feet), 0f, 0.1f);
        Assert.Equal(game.Game.Hero.Walker.Facing, next.Game.Hero.Walker.Facing);
        Assert.Empty(next.Game.Run.Enemies.All);
    }

    [Fact]
    public void AwayFromAFireTheButtonDoesNothing()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play("hold move-right for 40 steps\nwait 10 steps");

        game.Play("press use");

        Assert.False(game.Game.Run.CanRest);
        Assert.Equal(1, ReadSlot(0)!.Number);
    }

    /// <summary>Otherwise she could stand at a fire and never lose a fight.</summary>
    [Fact]
    public void SheCannotRestWhileSomebodyIsAfterHer()
    {
        folder.DrawTwoAreas(["#F.......#", "#S..r...E#", "#...A....#"], SecondArea);
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        PlayUntil(game, () => game.Game.Run.Enemies.IsAnyoneAfterHero);

        game.Play("press use");

        Assert.Equal(1, ReadSlot(0)!.Number);
    }

    [Fact]
    public void HitsAndBeatenEnemiesGoAlongToTheNextAreaAndIntoTheSavedGame()
    {
        folder.DrawTwoAreas(["#F......E#", "#S..r...E#", "#...A...E#"], SecondArea);
        ReachFurther();
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        PlayUntil(game, () => game.Game.Hero.HitsLeft == 4);
        game.Play($"wait 60 steps\n{BeatTheRat}");
        int hits = game.Game.Hero.HitsLeft;
        Assert.InRange(hits, 1, 4);

        PlayUntil(game, () => game.Game.Area.Name == "Second", "hold move-right for 1 step");
        PlayUntilArrived(game);
        Assert.Equal(hits, game.Game.Hero.HitsLeft);

        using (HeadlessGame<DeepSettGame> next = StartPlaying())
        {
            Assert.Equal(("Second", hits), (next.Game.Area.Name, next.Game.Hero.HitsLeft));
            next.Play("hold move-left for 60 steps");
            PlayUntilArrived(next);
            Assert.Equal("First", next.Game.Area.Name);
            Assert.Empty(next.Game.Run.Enemies.All);
        }
    }

    /// <summary>She wakes up as the last save says, but with all hits. With the one hit that she had there, she could be lost for good.</summary>
    [Fact]
    public void WhenSheIsBeatenTheGameGoesBackToTheLastSave()
    {
        folder.DrawTwoAreas(FirstArea, ["F.........", "E..A.r.r.S"]);
        folder.Change("fight.json", "\"mostHits\": 5", "\"mostHits\": 2");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);
        game.Game.Playthrough!.Memory.AddFact("learned-too-late");
        int savesBefore = ReadSlot(0)!.Number;

        PlayUntil(game, () => game.Game.Run.BeatenCount == 1);

        Assert.Equal((ArrivalInSecondArea, Facing.Right, 2), (game.Game.Hero.Feet, game.Game.Hero.Walker.Facing, game.Game.Hero.HitsLeft));
        Assert.Equal(2, game.Game.Run.Enemies.All.Count);
        Assert.False(game.Game.Playthrough.Memory.HasFact("learned-too-late"));
        Assert.Equal(savesBefore, ReadSlot(0)!.Number);
    }

    [Fact]
    public void WhoeverQuitsWhileSheIsBeatenGoesOnAtTheLastSave()
    {
        folder.DrawTwoAreas(FirstArea, SecondAreaWithRat);
        folder.Change("fight.json", "\"mostHits\": 5", "\"mostHits\": 1");

        using (HeadlessGame<DeepSettGame> game = StartPlaying())
        {
            game.Play(LeaveFirstArea);
            PlayUntilArrived(game);
            PlayUntil(game, () => game.Game.Hero.Action == HeroAction.Beaten);
        }

        using HeadlessGame<DeepSettGame> next = StartPlaying();

        Assert.Equal((ArrivalInSecondArea, 1, HeroAction.Walk), (next.Game.Hero.Feet, next.Game.Hero.HitsLeft, next.Game.Hero.Action));
        Assert.Single(next.Game.Run.Enemies.All);
    }

    [Fact]
    public void FactsAndDugAndOpenedTilesComeBack()
    {
        using (HeadlessGame<DeepSettGame> game = StartPlaying())
        {
            GameMemory memory = game.Game.Playthrough!.Memory;
            memory.AddFact("met-the-baker");
            memory.SetTiles("areas/first.json", Playthrough.Dug, [(2, 1)]);
            memory.SetTiles("areas/first.json", Playthrough.Opened, [(3, 1)]);
            GoToTheFire(game);
            game.Play("press use");
        }

        using HeadlessGame<DeepSettGame> next = StartPlaying();

        GameMemory loaded = next.Game.Playthrough!.Memory;
        Assert.True(loaded.HasFact("met-the-baker"));
        Assert.Equal([(2, 1)], loaded.GetTiles("areas/first.json", Playthrough.Dug));
        Assert.Equal([(3, 1)], loaded.GetTiles("areas/first.json", Playthrough.Opened));
    }

    /// <summary>A later version of the game can change its areas, and players still have their old files.</summary>
    [Theory]
    [InlineData("areas/gone.json", 3.5f, 0f, "Left")]
    [InlineData("areas/first.json", 0.5f, 0f, "Left")]
    [InlineData("areas/first.json", 5000f, 5000f, "Left")]
    [InlineData("areas/first.json", 0.5f, 0.5f, "Backward")]
    public void WhenThePlaceIsNoLongerThereSheBeginsAtTheStart(string area, float x, float y, string facing)
    {
        Save(area, x, y, facing, hitsLeft: 3);

        using HeadlessGame<DeepSettGame> game = StartPlaying();

        Assert.Equal(("First", game.Game.Area.Start, 3), (game.Game.Area.Name, game.Game.Hero.Feet, game.Game.Hero.HitsLeft));
        game.Play("hold move-right for 30 steps");
        Assert.True(game.Game.Hero.Feet.X > game.Game.Area.Start.X);
    }

    [Theory]
    [InlineData(99, 5)]
    [InlineData(-4, 1)]
    public void ImpossibleHitsBecomePossibleOnes(int saved, int expected)
    {
        Save("areas/first.json", 3.5f, 0f, "Left", saved);

        using HeadlessGame<DeepSettGame> game = StartPlaying();

        Assert.Equal((new Vector2(3.5f, 0f), Facing.Left, expected), (game.Game.Hero.Feet, game.Game.Hero.Walker.Facing, game.Game.Hero.HitsLeft));
    }

    [Fact]
    public void ADamagedSavedGameDoesNotStopTheGame()
    {
        using TemporaryFolderOfPlayer files = new();
        files.Write("saves/slot-1.json", "{ \"formatVersion\": 1, \"numb");

        using HeadlessGame<DeepSettGame> game = Start(files.Files);
        Assert.Contains("\"saveProblem\": \"unreadable\"", game.GetState().ToJson(), StringComparison.Ordinal);

        // The first line begins a new game in the first empty slot.
        game.Play("press menu-select\nhold move-right for 10 steps");

        Assert.Equal((GameScreen.Playing, 1), (game.Game.Flow.Screen, game.Game.Playthrough!.Slot));
        Assert.True(File.Exists(files.PathTo("saves/slot-2.json")));
        Assert.StartsWith("{ \"formatVersion\": 1, \"numb", File.ReadAllText(files.PathTo("saves/slot-1.json")), StringComparison.Ordinal);
    }

    [Fact]
    public void AGameThatCannotBeSavedGoesOnAndSaysSo()
    {
        using TemporaryFolderOfPlayer files = new();
        files.Write("saves", "in the way");
        using HeadlessGame<DeepSettGame> game = Start(files.Files);

        game.Play("press menu-select");

        Assert.Equal("Your game could not be saved.", game.Game.Notice!.Text);
        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);
        Assert.Equal("Second", game.Game.Area.Name);
    }

    [Fact]
    public void ThreeGamesDoNotTouchEachOther()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);

        // "Saved games" is the second line, and the second slot is empty.
        game.Play($"{GoToTitle}\npress menu-down\npress menu-select\npress menu-down\npress menu-select");
        Assert.Equal((GameScreen.Playing, 1, "First"), (game.Game.Flow.Screen, game.Game.Playthrough!.Slot, game.Game.Area.Name));
        Assert.Equal(("Second", "First", null), (ReadSlot(0)!.Title, ReadSlot(1)!.Title, ReadSlot(2)?.Title));

        // The first slot goes on where it was.
        game.Play($"{GoToTitle}\npress menu-down\npress menu-select\npress menu-select");
        Assert.Equal((GameScreen.Slot, "Game 1"), (game.Game.Flow.Screen, game.Game.Flow.Menu!.Screen.Heading));
        game.Play("press menu-select");
        Assert.Equal((0, "Second", ArrivalInSecondArea), (game.Game.Playthrough!.Slot, game.Game.Area.Name, game.Game.Hero.Feet));
    }

    [Fact]
    public void ANewGameTakesThePlaceOfAnOldOneOnlyWhenThePlayerSaysSo()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);
        game.Play($"{GoToTitle}\npress menu-down\npress menu-select\npress menu-select");

        game.Play("press menu-down\npress menu-select");
        Assert.Equal((GameScreen.Slots, "Second"), (game.Game.Flow.Screen, ReadSlot(0)!.Title));

        game.Play("press menu-select\npress menu-up\npress menu-select");
        Assert.Equal((GameScreen.Playing, "First", "First"), (game.Game.Flow.Screen, game.Game.Area.Name, ReadSlot(0)!.Title));
    }

    [Fact]
    public void TheBackButtonLeavesTheScreensOfTheSlots()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play($"{GoToTitle}\npress menu-down\npress menu-select\npress menu-select");
        Assert.Equal(GameScreen.Slot, game.Game.Flow.Screen);

        game.Play("press menu-back");
        Assert.Equal(GameScreen.Slots, game.Game.Flow.Screen);

        game.Play("press menu-back\npress menu-back");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    /// <summary>An assistant or a person who changes an area sees the mistake, and she can still go somewhere else.</summary>
    [Fact]
    public void AnAreaWithAMistakeIsNotEntered()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        folder.Change("areas/second.json", "\"place\": \"forest\"", "\"place\": \"desert\"");

        game.Play(LeaveFirstArea);
        PlayUntilArrived(game);

        Assert.True(game.Game.Notice!.IsMistake);
        Assert.Equal(("First", "areas/first.json"), (game.Game.Area.Name, ReadSlot(0)!.AreaPath));
        float before = game.Game.Hero.Feet.X;
        game.Play("hold move-left for 20 steps");
        Assert.True(game.Game.Hero.Feet.X < before);
    }

    [Fact]
    public void ASavedGameInAnAreaWithAMistakeLeadsBackToTheTitleScreen()
    {
        Save("areas/second.json", ArrivalInSecondArea.X, ArrivalInSecondArea.Y, "Left", hitsLeft: 3);
        using HeadlessGame<DeepSettGame> game = Start();
        folder.Change("areas/second.json", "\"place\": \"forest\"", "\"place\": \"desert\"");

        game.Play("press menu-select");
        Assert.Equal((GameScreen.Title, true), (game.Game.Flow.Screen, game.Game.Notice!.IsMistake));

        folder.Change("areas/second.json", "\"place\": \"desert\"", "\"place\": \"forest\"");
        game.Play("press menu-select");
        Assert.Equal((GameScreen.Playing, "Second", 3), (game.Game.Flow.Screen, game.Game.Area.Name, game.Game.Hero.HitsLeft));
    }

    [Fact]
    public void TheWayFromTheVillageIntoTheForestCanBeWalkedAndContinued()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), playerFiles: files, isExported: true))
        {
            game.Play("press menu-select\nhold move-right for 200 steps\nhold move-down for 15 steps\nhold move-right for 100 steps\nwait 40 steps");
            Assert.Equal("Forest", game.Game.Area.Name);
        }

        using HeadlessGame<DeepSettGame> next = HeadlessGame.Start(start => new DeepSettGame(start), playerFiles: files, isExported: true);
        next.Play("press menu-select");
        Assert.Equal(("Forest", next.Game.Area.Places["from-village"].Feet), (next.Game.Area.Name, next.Game.Hero.Feet));
    }

    private HeadlessGame<DeepSettGame> Start(PlayerFiles? files = null)
    {
        return HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data, playerFiles: files ?? player);
    }

    /// <summary>Chooses the first line of the title screen, which begins a new game or goes on with the last one.</summary>
    private HeadlessGame<DeepSettGame> StartPlaying()
    {
        HeadlessGame<DeepSettGame> game = Start();
        game.Play("press menu-select");
        return game;
    }

    private SavedGame? ReadSlot(int slot)
    {
        return new SaveSlots(player, Playthrough.SlotCount, TextWriter.Null).Get(slot);
    }

    private void Save(string area, float x, float y, string facing, int hitsLeft)
    {
        GameMemory memory = new();
        memory.SetNumber(Playthrough.HitsLeft, hitsLeft);
        memory.SetTiles(area, Playthrough.Beaten, [(40, 40)]);
        new SaveSlots(player, Playthrough.SlotCount).Save(0, memory, new SavedPlace("Somewhere", area, x, y, facing));
    }

    /// <summary>Lets her beat a rat from anywhere, so that a test does not have to aim.</summary>
    private void ReachFurther()
    {
        folder.Change("fight.json", "\"tilesOfReach\": 1.5", "\"tilesOfReach\": 9");
    }

    private static bool IsCovered(HeadlessGame<DeepSettGame> game)
    {
        return !game.GetState().ToJson().Contains("\"cover\": 0,", StringComparison.Ordinal);
    }

    private static void PlayUntilLeaving(HeadlessGame<DeepSettGame> game)
    {
        PlayUntil(game, () => IsCovered(game), "hold move-right for 1 step");
    }

    private static void PlayUntilArrived(HeadlessGame<DeepSettGame> game)
    {
        PlayUntil(game, () => !IsCovered(game));
    }

    private static void GoToTheFire(HeadlessGame<DeepSettGame> game)
    {
        PlayUntil(game, () => game.Game.Hero.Feet.X < 1.6f, "hold move-left for 1 step");
        PlayUntil(game, () => game.Game.Run.CanRest, "hold move-up for 1 step");
    }

    private static void PlayUntil(HeadlessGame<DeepSettGame> game, Func<bool> isReached, string script = "wait 1 step")
    {
        for (int step = 0; step < 3600 && !isReached(); step++)
        {
            game.Play(script);
        }

        Assert.True(isReached(), "It did not happen within a minute.");
    }
}
