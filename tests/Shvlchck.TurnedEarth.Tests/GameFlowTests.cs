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

    private static GameFlow Create(MenusFile menus)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        PlayerSettings settings = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
        return new GameFlow(menus, new SettingsKeeper(new SafePlayerFiles(PlayerFiles.InMemory()), settings), ComputerLevel.Normal);
    }
}
