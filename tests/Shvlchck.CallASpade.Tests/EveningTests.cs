// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Saving;
using Shvlchck.SavedGames;

namespace Shvlchck.CallASpade.Tests;

/// <summary>Goes through the whole evening, and continues interrupted games, in the real game without a window.</summary>
public sealed class EveningTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWholeEveningIsPlayed(bool usesMouse)
    {
        using TemporaryGameFolder folder = new();
        MakeTheComputerQuick(folder, "easy");
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), seed: 1, data: folder.Data);
        AutomaticPlayer player = new(game, usesMouse);
        List<string> opponents = [];

        // Whoever loses tries again, so there are more games than guests.
        for (int games = 0; opponents.Distinct().Count() < 5 || game.Game.Flow.Menu?.Screen.Heading != "The evening is yours"; games++)
        {
            Assert.True(games < 40, "The evening does not end.");
            game.Play("press menu-select");

            if (game.Game.Flow.Screen == GameScreen.ChoosingNeighbor)
            {
                game.Play("press menu-select");
            }

            game.SkipTalk();
            Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
            opponents.Add(game.Game.Desk.Opponent.Name);
            player.PlayToTheEnd();
        }

        Assert.Equal(["The baker", "The beekeeper", "The smith", "Grandmother", "The badger"], opponents.Distinct());

        // The last game had the claws and the cards of the baker, who lent them.
        Assert.Equal(45, game.Game.Desk.Duel.Setup.Cards.Count);
        Assert.Contains("\"beaten\": 5", game.GetState().ToJson());
        Assert.Contains("\"canContinue\": false", game.GetState().ToJson());
    }

    /// <summary>The first game, with its prepared deck and sentences, and one with every kind of guest card and a lender.</summary>
    [Theory]
    [InlineData(0, -1, "normal", true)]
    [InlineData(3, -1, "hard", false)]
    [InlineData(4, 1, "normal", false)]
    public void AGameGoesOnAfterEveryCardWithTheSameEnd(int guest, int lender, string level, bool isLesson)
    {
        using TemporaryGameFolder folder = new();
        MakeTheComputerQuick(folder, level);
        MatchSetup match = new(guest, guest, lender < 0 ? null : lender, IsEvening: true, isLesson);
        using HeadlessGame<CallASpadeGame> undisturbed = Start(folder.Data, PlayerFiles.InMemory());
        undisturbed.Game.BeginMatch(match);
        PlayOn(undisturbed, mostCards: int.MaxValue);
        Duel end = undisturbed.Game.Desk.Duel;
        Assert.True(end.IsOver);

        for (int stop = 0; ; stop++)
        {
            PlayerFiles files = PlayerFiles.InMemory();

            using (HeadlessGame<CallASpadeGame> first = Start(folder.Data, files))
            {
                first.Game.BeginMatch(match);
                PlayOn(first, mostCards: stop);

                if (first.Game.Desk.Duel.IsOver)
                {
                    break;
                }
            }

            using HeadlessGame<CallASpadeGame> second = Start(folder.Data, files);
            Assert.Equal(GameScreen.Title, second.Game.Flow.Screen);
            second.Play("press menu-select");
            Assert.Equal(GameScreen.Playing, second.Game.Flow.Screen);
            PlayOn(second, mostCards: int.MaxValue);

            Assert.True(end.IsSameAs(second.Game.Desk.Duel), $"After {stop} cards the game went on in another way.");
        }
    }

    [Fact]
    public void ContinuingShowsAndChangesNothingThatIsHidden()
    {
        using TemporaryGameFolder folder = new();
        PlayerFiles files = PlayerFiles.InMemory();
        Duel before;

        using (HeadlessGame<CallASpadeGame> first = Start(folder.Data, files))
        {
            first.Game.BeginMatch(new MatchSetup(1, 1, Lender: null, IsEvening: true, IsLesson: false));
            new AutomaticPlayer(first, usesMouse: false).PlayACard();
            first.Play("wait 1 step");
            before = Rules.TestDuels.Copy(first.Game.Desk.Duel);
        }

        using HeadlessGame<CallASpadeGame> second = Start(folder.Data, files);
        second.Play("press menu-select");

        Assert.True(before.IsSameAs(second.Game.Desk.Duel));
        Assert.Equal(0, second.Game.Desk.GetOpenHand(Side.Far).Length);
        Assert.Equal("The game goes on where you left it.", second.Game.Desk.News);
    }

    [Theory]
    [InlineData("this is not JSON")]
    [InlineData("{}")]
    public void ADamagedSavedGameNeverStopsTheGame(string content)
    {
        DirectoryInfo saved = Directory.CreateTempSubdirectory("shvlchck-saves-");

        try
        {
            Directory.CreateDirectory(Path.Combine(saved.FullName, "saves"));
            File.WriteAllText(Path.Combine(saved.FullName, "saves", "slot-1.json"), content);
            using TemporaryGameFolder folder = new();
            using HeadlessGame<CallASpadeGame> game = Start(folder.Data, PlayerFiles.InFolder(saved.FullName));
            Assert.Contains("\"playerFileProblem\": \"unreadable\"", game.GetState().ToJson());

            game.Play("press menu-select");
            game.SkipTalk();

            Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        }
        finally
        {
            saved.Delete(recursive: true);
        }
    }

    /// <summary>The file can be read, but its game names somebody who does not exist. The rest of the evening is kept.</summary>
    [Theory]
    [InlineData("opponent", -1)]
    [InlineData("opponent", 5)]
    [InlineData("cards", -1)]
    [InlineData("cards", int.MaxValue)]
    [InlineData("lender", -1)]
    [InlineData("lender", 5)]
    [InlineData("lender", 1)]
    public void AnImpossibleSavedGameIsNotOfferedAndTheEveningGoesOn(string name, int number)
    {
        PlayerFiles files = PlayerFiles.InMemory();
        SaveGameAgainstTheBeekeeper(files, memory => memory.SetNumber(name, number));

        AssertTheEveningGoesOnWithoutTheSavedGame(files);
    }

    [Fact]
    public void TheLessonIsNotContinuedWithTheCardsOfAnotherGuest()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        SaveGameAgainstTheBeekeeper(files, memory => memory.AddFact("lesson"));

        AssertTheEveningGoesOnWithoutTheSavedGame(files);
    }

    [Fact]
    public void ASavedGameThatDoesNotFitTheFilesAnyMoreIsDealtAnew()
    {
        using TemporaryGameFolder folder = new();
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<CallASpadeGame> first = Start(folder.Data, files))
        {
            first.Game.BeginMatch(new MatchSetup(1, 1, Lender: null, IsEvening: true, IsLesson: false));
            new AutomaticPlayer(first, usesMouse: false).PlayACard();
            first.Play("wait 1 step");
        }

        folder.Replace("treasures.json", "\"depth\": 12, \"worth\": 5", "\"depth\": 12, \"worth\": 6");
        using HeadlessGame<CallASpadeGame> second = Start(folder.Data, files);
        second.Play("press menu-select");

        Assert.Equal(GameScreen.Playing, second.Game.Flow.Screen);
        Assert.Equal(0, second.Game.Desk.Duel.PlayedCount);
        Assert.Equal("The beekeeper", second.Game.Desk.Opponent.Name);
    }

    /// <summary>The page lists what the player has not seen, so it cannot tell where those cards are.</summary>
    [Fact]
    public void TheCardsThatAreStillOutCanBeLookedAt()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder.Data, PlayerFiles.InMemory());
        game.Play("press menu-select");
        game.SkipTalk();

        game.Play("press show-cards");

        Assert.Equal(GameScreen.LookingAtCards, game.Game.Flow.Screen);
        Assert.StartsWith("Still in the deck or in a hand that you cannot see:", game.Game.Flow.GetNote());
        game.Play("press menu-back");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    /// <summary>Saves a game against the beekeeper, after the baker was beaten, and then changes what the file remembers.</summary>
    private static void SaveGameAgainstTheBeekeeper(PlayerFiles files, Action<GameMemory> change)
    {
        MatchSetup lesson = new(0, 0, Lender: null, IsEvening: true, IsLesson: true);
        new EveningBook(files).Finish(lesson, TestFiles.Game.Guests[0], isWon: true);

        using (TemporaryGameFolder folder = new())
        {
            using HeadlessGame<CallASpadeGame> game = Start(folder.Data, files);
            game.Game.BeginMatch(new MatchSetup(1, 1, Lender: null, IsEvening: true, IsLesson: false));
        }

        SaveSlots slots = new(files, count: 1);
        GameMemory memory = new(slots.GetGame(0)!);
        change(memory);
        slots.Save(0, memory, new SavedPlace("Call a Spade", "table", 0f, 0f, "none"));
    }

    private static void AssertTheEveningGoesOnWithoutTheSavedGame(PlayerFiles files)
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder.Data, files);
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Contains("\"beaten\": 1", game.GetState().ToJson());
        Assert.Contains("\"canContinue\": false", game.GetState().ToJson());
        Assert.DoesNotContain(game.Game.Flow.Menu!.Screen.Items, item => item.Action == MenuAction.ContinueSaved);

        game.Play("press menu-select");
        game.SkipTalk();

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Equal("The beekeeper", game.Game.Desk.Opponent.Name);
    }

    private static void MakeTheComputerQuick(TemporaryGameFolder folder, string level)
    {
        folder.Replace("planning.json", "\"level\": \"normal\"", $"\"level\": \"{level}\"");
        folder.Replace("planning.json", "\"thinkSeconds\": 0.9, \"showSeconds\": 1.3, \"nextSeconds\": 0.6", "\"thinkSeconds\": 0, \"showSeconds\": 0.05, \"nextSeconds\": 0.05");
    }

    private static HeadlessGame<CallASpadeGame> Start(GameData data, PlayerFiles files)
    {
        return HeadlessGame.Start(start => new CallASpadeGame(start), seed: 5, data: data, playerFiles: files);
    }

    /// <summary>Plays until the game is over or so many cards were played, giving the player's cards straight to the table.</summary>
    private static void PlayOn(HeadlessGame<CallASpadeGame> game, int mostCards)
    {
        for (int step = 0; !game.Game.Desk.Duel.IsOver && game.Game.Desk.Duel.PlayedCount < mostCards; step++)
        {
            Assert.True(step < 100_000, "The game does not end.");

            if (!game.Game.Desk.IsComputersTurn)
            {
                game.Game.Desk.Play(AutomaticPlayer.Choose(game.Game.Desk.Duel));
            }

            game.Play("wait 1 step");
        }
    }
}
