// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Menus;

namespace Shvlchck.TurnedEarth.Tests;

public sealed class GameFlowTests
{
    [Theory]
    [InlineData("Villagers", "The villagers won")]
    [InlineData("Raiders", "The raiders won")]
    public void TheResultSaysWhoHasWonAndInHowManyRounds(string winner, string heading)
    {
        GameFlow flow = Create(TestFiles.Game.Menus);

        flow.ShowWinner(Enum.Parse<Side>(winner), 7);

        Assert.Equal((GameScreen.BattleOver, heading, "Rounds: 7"), (flow.Screen, flow.Menu?.Screen.Heading, flow.GetNote()));
    }

    [Fact]
    public void TheResultCannotBeLeftWithThePauseButton()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.ShowWinner(Side.Raiders, 1);

        Assert.False(flow.Step(new MenuInput { IsPausePressed = true, IsBackPressed = true }));

        Assert.Equal(GameScreen.BattleOver, flow.Screen);
    }

    [Fact]
    public void AMenuWithoutLinesStopsTheGameAtTheStart()
    {
        MenusFile menus = TestFiles.Game.Menus;

        Assert.ThrowsAny<Exception>(() => Create(menus with { RaidersWon = menus.RaidersWon with { Items = [] } }));
    }

    [Fact]
    public void ThePauseMenuGoesThroughTheLevelsAndSaysWhichOneItIs()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.Step(new MenuInput { IsPausePressed = true });
        Assert.Equal("The computer plays: normal", flow.GetNote());

        // It is the third line.
        flow.Step(new MenuInput { IsDownPressed = true });
        flow.Step(new MenuInput { IsDownPressed = true });
        List<ComputerLevel> levels = [];

        for (int press = 0; press < 3; press++)
        {
            flow.Step(new MenuInput { IsSelectPressed = true });
            levels.Add(flow.Level);
        }

        Assert.Equal([ComputerLevel.Hard, ComputerLevel.Easy, ComputerLevel.Normal], levels);
        Assert.Equal((GameScreen.Paused, "The computer plays: normal"), (flow.Screen, flow.GetNote()));
    }

    [Fact]
    public void TheTitleOffersOnlyWhatThereIs()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.ShowTitle();
        Assert.Equal(
            [MenuAction.NewGame, MenuAction.Settings, MenuAction.Licenses, MenuAction.Quit],
            flow.Menu!.Screen.Items.Select(item => item.Action!.Value));

        flow.CanContinue = true;
        flow.WonBattles = ["The orchard"];
        flow.ShowTitle();

        Assert.Equal(
            [MenuAction.ContinueSaved, MenuAction.NewGame, MenuAction.Battles, MenuAction.Settings, MenuAction.Licenses, MenuAction.Quit],
            flow.Menu!.Screen.Items.Select(item => item.Action!.Value));
    }

    [Fact]
    public void AWonBattleIsChosenByItsLineAndBackLeadsToWhereThePlayerCameFrom()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.WonBattles = ["The orchard", "The mill"];
        flow.Step(new MenuInput { IsPausePressed = true });

        // Choosing a battle is the fourth line of the pause menu.
        Press(flow, downPresses: 3);
        Assert.Equal(GameScreen.Battles, flow.Screen);
        flow.Step(new MenuInput { IsBackPressed = true });
        Assert.Equal(GameScreen.Paused, flow.Screen);
        Press(flow, downPresses: 3);
        Press(flow, downPresses: 1);

        Assert.Equal((1, GameScreen.Playing), (flow.ChosenBattle!.Value, flow.Screen));
    }

    [Fact]
    public void CalmEffectsAreSwitchedInTheSettings()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.ShowTitle();
        Press(flow, downPresses: 1);
        Assert.Equal(GameScreen.Settings, flow.Screen);
        Assert.Equal(TestFiles.Game.Menus.Style.Off, flow.Menu!.Screen.Items[3].Value);

        Press(flow, downPresses: 3);

        Assert.True(flow.IsCalm);
        Assert.Equal((3, TestFiles.Game.Menus.Style.On), (flow.Menu!.SelectedIndex, flow.Menu.Screen.Items[3].Value));
    }

    [Fact]
    public void TheStoryCanBeBegunOnEachLevel()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);
        flow.ShowTitle();
        Press(flow, downPresses: 0);
        Assert.Equal(GameScreen.Difficulty, flow.Screen);

        // The level in use is selected, which is normal.
        Press(flow, downPresses: 1);

        Assert.Equal((true, ComputerLevel.Hard, GameScreen.Playing), (flow.IsNewGameRequested, flow.Level, flow.Screen));
    }

    [Fact]
    public void TheLastVictoryOfTheStoryShowsTheEnd()
    {
        GameFlow flow = Create(TestFiles.Game.Menus);

        flow.ShowWinner(Side.Villagers, 4, isLast: true);

        Assert.Equal((GameScreen.Ending, "The End"), (flow.Screen, flow.Menu?.Screen.Heading));
    }

    private static void Press(GameFlow flow, int downPresses)
    {
        for (int press = 0; press < downPresses; press++)
        {
            flow.Step(new MenuInput { IsDownPressed = true });
        }

        flow.Step(new MenuInput { IsSelectPressed = true });
    }

    private static GameFlow Create(MenusFile menus)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        PlayerSettings settings = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
        return new GameFlow(menus, new SettingsKeeper(new SafePlayerFiles(PlayerFiles.InMemory()), settings), ComputerLevel.Normal);
    }
}
