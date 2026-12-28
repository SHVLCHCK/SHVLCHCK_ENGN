// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Saving;
using Shvlchck.Menus;

namespace Shvlchck.CallASpade.Tests;

public sealed class GameFlowTests
{
    private static readonly MenuInput Back = new() { IsBackPressed = true };
    private static readonly MenuInput Select = new() { IsSelectPressed = true };
    private static readonly MenuInput Down = new() { IsDownPressed = true };

    [Theory]
    [InlineData((int)Side.Near, false, "The front player won", "Honey in front: 12, at the back: 9")]
    [InlineData((int)Side.Far, false, "The back player won", "Honey in front: 12, at the back: 9")]
    [InlineData((int)Side.Near, true, "You won", "Your honey: 12. The baker: 9")]
    [InlineData((int)Side.Far, true, "The baker won", "Your honey: 12. The baker: 9")]
    public void TheResultSaysWhoHasWonAndHowMuchHoneyBothHave(int winner, bool isAgainstComputer, string heading, string note)
    {
        GameFlow flow = Create(TestFiles.Game.Menus);

        flow.ShowResult(Result((Side)winner, 12, 9, isAgainstComputer));

        Assert.Equal((GameScreen.DuelOver, heading), (flow.Screen, flow.Menu?.Screen.Heading));
        Assert.Equal(note, flow.GetNote());
    }

    [Fact]
    public void TheResultCannotBeLeftWithTheBackButtonButItsCardsCan()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.ShowResult(Result(Side.Far, 0, 1));

        Assert.False(flow.Step(new MenuInput { IsPausePressed = true, IsBackPressed = true }));
        Assert.Equal(GameScreen.DuelOver, flow.Screen);

        // "Look at the cards" is the second line.
        flow.Step(Down);
        flow.Step(Select);
        Assert.Equal((GameScreen.LookingAtCards, "hidden cards"), (flow.Screen, flow.GetNote()));
        flow.Step(Back);
        Assert.Equal(GameScreen.DuelOver, flow.Screen);
    }

    [Fact]
    public void TheEveningGoesThroughTheGuestsAndTheFirstGameTeaches()
    {
        EveningBook book = new(PlayerFiles.InMemory());
        GameFlow flow = Create(TestFiles.Game.Menus, book: book);
        IReadOnlyList<Guest> guests = TestFiles.Game.Guests;

        for (int guest = 0; guest < guests.Count; guest++)
        {
            Assert.Equal(GameScreen.Title, flow.Screen);
            Assert.Equal($"The evening: {guests[guest].Name}", flow.Menu?.Screen.Items[0].Text);
            flow.Step(Select);

            if (guests[guest].NeedsNeighbor)
            {
                Assert.Equal(GameScreen.ChoosingNeighbor, flow.Screen);
                Assert.Equal(guests[0].MenuText, flow.Menu?.Screen.Items[0].Text);
                flow.Step(Down);
                flow.Step(Select);
            }

            int? lender = guests[guest].NeedsNeighbor ? 1 : null;
            MatchSetup match = new(guest, guest, lender, IsEvening: true, IsLesson: guest == 0);
            Assert.Equal((GameScreen.Playing, match), (flow.Screen, flow.MatchToBegin));
            flow.Step(default);
            Assert.Null(flow.MatchToBegin);

            book.Finish(match, guests[guest], isWon: true);
            flow.ShowResult(Result(Side.Near, 5, 1));
            Assert.Equal(guest + 1 < guests.Count ? "You won" : "The evening is yours", flow.Menu?.Screen.Heading);

            // "Main menu" is above "Quit", which is the last line.
            flow.Step(new MenuInput { IsUpPressed = true });
            flow.Step(new MenuInput { IsUpPressed = true });
            flow.Step(Select);
        }

        Assert.Equal("A free game", flow.Menu?.Screen.Items[0].Text);
        flow.Step(Down);
        flow.Step(Select);
        Assert.Equal($"The evening: {guests[0].Name}", flow.Menu?.Screen.Items[0].Text);
    }

    [Fact]
    public void AFreeGameIsPlayedAgainstAnyGuestWithAnyCards()
    {
        EveningBook book = FinishedEvening();

        for (int opponent = 0; opponent < TestFiles.Game.Guests.Count; opponent++)
        {
            GameFlow flow = Create(TestFiles.Game.Menus, book: book);
            flow.Step(Select);
            StepDown(flow, opponent);
            flow.Step(Select);
            int cards = TestFiles.Game.Guests.Count - 1 - opponent;
            StepDown(flow, cards);
            flow.Step(Select);

            MatchSetup match = new(opponent, cards, Lender: null, IsEvening: false, IsLesson: false);
            Assert.Equal((GameScreen.Playing, match), (flow.Screen, flow.MatchToBegin));
        }
    }

    [Fact]
    public void FromTheChoicesOneGoesBackToTheMenuBefore()
    {
        GameFlow flow = Create(TestFiles.Game.Menus, book: FinishedEvening());
        flow.Step(Select);
        flow.Step(Select);
        Assert.Equal(GameScreen.ChoosingCards, flow.Screen);

        flow.Step(Back);
        Assert.Equal(GameScreen.ChoosingOpponent, flow.Screen);
        flow.Step(Back);
        Assert.Equal(GameScreen.Title, flow.Screen);
    }

    [Fact]
    public void AfterALostGameOneCanTryAgainAtOnce()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.Match = new MatchSetup(1, 1, Lender: null, IsEvening: true, IsLesson: false);
        flow.ShowResult(Result(Side.Far, 1, 2));

        flow.Step(Select);

        Assert.Equal((GameScreen.Playing, flow.Match, true), (flow.Screen, flow.MatchToBegin, flow.IsAnotherTry));
    }

    [Fact]
    public void ThePauseMenuGoesThroughAllLevels()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.Pause();
        Assert.Equal("The baker plays: Normal", flow.GetNote());
        StepDown(flow, 5);

        foreach ((ComputerLevel level, string name) in new[] { (ComputerLevel.Hard, "Hard"), (ComputerLevel.Easy, "Easy"), (ComputerLevel.Normal, "Normal") })
        {
            flow.Step(Select);
            Assert.Equal((level, GameScreen.Paused, $"The baker plays: {name}"), (flow.Level, flow.Screen, flow.GetNote()));
        }
    }

    [Fact]
    public void AMenuWithoutLinesStopsTheGameAtTheStart()
    {
        MenusFile menus = TestFiles.Game.Menus;
        MenuScreen<MenuAction> broken = menus.FarWon with { Items = [new MenuItem<MenuAction> { Text = "nothing" }] };

        Assert.ThrowsAny<Exception>(() => Create(menus with { FarWon = broken }));
    }

    private static EveningBook FinishedEvening()
    {
        EveningBook book = new(PlayerFiles.InMemory());

        foreach (Guest guest in TestFiles.Game.Guests)
        {
            book.Finish(new MatchSetup(0, 0, null, IsEvening: true, IsLesson: false), guest, isWon: true);
        }

        return book;
    }

    private static DuelResult Result(Side winner, int near, int far, bool isAgainstComputer = true)
    {
        return new DuelResult(winner, near, far, isAgainstComputer, "hidden cards");
    }

    private static void StepDown(GameFlow flow, int count)
    {
        for (int step = 0; step < count; step++)
        {
            flow.Step(Down);
        }
    }

    private static GameFlow Create(MenusFile menus, EveningBook? book = null)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        PlayerSettings settings = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
        return new GameFlow(
            menus,
            TestFiles.Game.Guests,
            new SettingsKeeper(new SafePlayerFiles(PlayerFiles.InMemory()), settings),
            ComputerLevel.Normal,
            book ?? new EveningBook(PlayerFiles.InMemory()));
    }

    /// <summary>Goes from the first menu to the line for calm movements among the settings.</summary>
    private static void OpenCalm(GameFlow flow)
    {
        StepDown(flow, 3);
        flow.Step(Select);
        StepDown(flow, 3);
    }

    [Fact]
    public void TheChoiceOfCalmMovementsStaysForTheNextStart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        GameFlow first = Create(TestFiles.Game.Menus, book: new EveningBook(files));
        OpenCalm(first);
        Assert.Equal(("Calm movements", "Off"), (first.Menu?.SelectedItem.Text, first.Menu?.SelectedItem.Value));

        first.Step(Select);

        Assert.Equal(("Calm movements", "On"), (first.Menu?.SelectedItem.Text, first.Menu?.SelectedItem.Value));
        GameFlow second = Create(TestFiles.Game.Menus, book: new EveningBook(files));
        Assert.True(second.IsCalm);

        OpenCalm(second);
        second.Step(Select);
        Assert.False(new EveningBook(files).IsCalm);
    }
}
