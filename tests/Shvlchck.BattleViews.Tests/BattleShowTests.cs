// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Battles.Tests;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Grids;
using Shvlchck.MapViews;
using Shvlchck.Tests.Shared;

namespace Shvlchck.BattleViews.Tests;

/// <summary>The picture is a little behind the rules, and shows one thing after the other.</summary>
public sealed class BattleShowTests
{
    private const int StepsPerSecond = 60;

    [Fact]
    public void SomebodyGoesAlongTheWholeWay()
    {
        Battle battle = TestBattle.Draw("S..\n...\n..r");
        BattleShow show = Create(battle);
        ShownFighter smith = show.Fighters[battle.Find("smith").Number];
        GridPlace goal = new(1, 1);
        List<GridPlace> way = [];
        battle.CopyWay(battle.Find("smith").Number, goal, way);
        show.Step(battle.Do(BattleCommand.Go(battle.Find("smith").Number, goal)), way);

        Assert.True(show.IsShowing);
        Assert.Equal("walk", smith.Motion.Movement);
        Assert.InRange(Vector2.Distance(smith.Place, new Vector2(0f, 2f)), 0.01f, 0.5f);

        // Two tiles take 0.2 seconds.
        Finish(show, mostSteps: 14);
        Assert.Equal(new Vector2(1f, 1f), smith.Place);
        Assert.Equal(new Vector2(1f, 1f), smith.PreviousPlace);
    }

    [Fact]
    public void TheHealthChangesOnlyWhenTheHitShows()
    {
        Battle battle = TestBattle.Draw("Sb.\n...\n...");
        BattleShow show = Create(battle);
        ShownFighter boar = show.Fighters[battle.Find("boar").Number];
        show.Step(battle.Act("smith", "hammer", "boar"), []);

        Assert.Equal((4, 2), (boar.Health, battle.Find("boar").Health));
        Assert.Contains(show.Begun, one => one.Kind == BattleEventKind.Acted);
        Assert.Equal("act", show.Fighters[battle.Find("smith").Number].Motion.Movement);

        Finish(show, mostSteps: 200);
        Assert.Equal((2, new Vector2(2f, 2f)), (boar.Health, boar.Place));
    }

    [Fact]
    public void WhoeverIsOutLeavesAtTheEndOfTheirMovement()
    {
        Battle battle = TestBattle.Draw("Sr.\n...\nb..");
        BattleShow show = Create(battle);
        ShownFighter rat = show.Fighters[battle.Find("rat").Number];
        show.Step(battle.Act("smith", "hammer", "rat"), []);

        Assert.True(rat.IsHere);
        Finish(show, mostSteps: 300);
        Assert.False(rat.IsHere);
    }

    private static void Finish(BattleShow show, int mostSteps)
    {
        int steps = 0;

        while (show.IsShowing)
        {
            Assert.InRange(++steps, 1, mostSteps);
            show.Step([], []);
        }

        show.Step([], []);
    }

    private static BattleShow Create(Battle battle)
    {
        using TemporaryFolder folder = new();
        SmallFigure.Write(folder.FullPath, "walk", "act", "hurt", "out");
        MapFigureAnimations animations = MapFigureAnimations.Load(GameData.OpenFolder(folder.FullPath), ["figure.json"], "stand", "walk", "act", "hurt", "out");
        return new BattleShow(
            battle,
            fighter => new ShownFighter(new MapFigureMotion(animations, ShownFighter.Stand, StepsPerSecond), TestLook.Look.Figures[fighter.Name]),
            TestLook.Look.Seconds,
            StepsPerSecond);
    }
}
