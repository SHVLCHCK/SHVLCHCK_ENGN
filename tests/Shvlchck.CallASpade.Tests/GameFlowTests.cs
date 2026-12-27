// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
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
    [InlineData((int)Side.Near, true, "You won", "Your honey: 12, the computer: 9")]
    [InlineData((int)Side.Far, true, "The computer won", "Your honey: 12, the computer: 9")]
    public void TheResultSaysWhoHasWonAndHowMuchHoneyBothHave(int winner, bool isAgainstComputer, string heading, string note)
    {
        GameFlow flow = Create(TestFiles.Game.Menus);

        flow.ShowWinner((Side)winner, honeyInFront: 12, honeyAtBack: 9, isAgainstComputer);

        Assert.Equal((GameScreen.DuelOver, heading), (flow.Screen, flow.Menu?.Screen.Heading));
        Assert.Equal(note, flow.GetNote());
    }

    [Fact]
    public void TheResultCannotBeLeftWithTheBackButton()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.ShowWinner(Side.Far, 0, 1, isAgainstComputer: true);

        Assert.False(flow.Step(new MenuInput { IsPausePressed = true, IsBackPressed = true }));

        Assert.Equal(GameScreen.DuelOver, flow.Screen);
    }

    [Fact]
    public void EveryGuestCanBeChosen()
    {
        for (int guest = 0; guest < TestFiles.Game.Guests.Count; guest++)
        {
            GameFlow flow = Create(TestFiles.Game.Menus);
            OpenGuests(flow);
            Assert.Equal(TestFiles.Game.Guests[guest].MenuText, flow.Menu?.Screen.Items[guest].Text);

            for (int step = 0; step < guest; step++)
            {
                flow.Step(Down);
            }

            flow.Step(Select);

            Assert.Equal((GameScreen.Playing, true, guest), (flow.Screen, flow.IsNewDuelRequested, flow.ChosenGuest));
            flow.Step(default);
            Assert.Equal((false, null), (flow.IsNewDuelRequested, flow.ChosenGuest));
        }
    }

    [Fact]
    public void FromTheGuestsOneGoesBackToTheMenuBefore()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        OpenGuests(flow);
        flow.Step(Back);
        Assert.Equal(GameScreen.Paused, flow.Screen);

        flow.ShowWinner(Side.Near, 1, 0, isAgainstComputer: true);
        flow.Step(Down);
        flow.Step(Select);
        flow.Step(new MenuInput { IsUpPressed = true });
        flow.Step(Select);
        Assert.Equal(GameScreen.DuelOver, flow.Screen);
    }

    [Fact]
    public void ThePauseMenuGoesThroughAllLevels()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.Pause();
        Assert.Equal("The computer plays: Normal", flow.GetNote());
        flow.Step(Down);
        flow.Step(Down);
        flow.Step(Down);

        foreach ((ComputerLevel level, string name) in new[] { (ComputerLevel.Hard, "Hard"), (ComputerLevel.Easy, "Easy"), (ComputerLevel.Normal, "Normal") })
        {
            flow.Step(Select);
            Assert.Equal((level, GameScreen.Paused, $"The computer plays: {name}"), (flow.Level, flow.Screen, flow.GetNote()));
        }
    }

    [Fact]
    public void AMenuWithoutLinesStopsTheGameAtTheStart()
    {
        MenusFile menus = TestFiles.Game.Menus;

        Assert.ThrowsAny<Exception>(() => Create(menus with { FarWon = menus.FarWon with { Items = [] } }));
    }

    private static void OpenGuests(GameFlow flow)
    {
        flow.Pause();
        flow.Step(Down);
        flow.Step(Down);
        flow.Step(Select);
        Assert.Equal(GameScreen.ChoosingGuest, flow.Screen);
    }

    private static GameFlow Create(MenusFile menus, ComputerLevel level = ComputerLevel.Normal)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        PlayerSettings settings = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
        return new GameFlow(menus, TestFiles.Game.Guests, new SettingsKeeper(new SafePlayerFiles(PlayerFiles.InMemory()), settings), level);
    }
}
