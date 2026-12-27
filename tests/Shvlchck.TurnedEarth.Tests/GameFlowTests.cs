// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Files;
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

    private static GameFlow Create(MenusFile menus)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        PlayerSettings settings = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
        return new GameFlow(menus, new SettingsKeeper(new SafePlayerFiles(PlayerFiles.InMemory()), settings));
    }
}
