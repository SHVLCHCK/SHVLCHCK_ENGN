// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>Somebody who gets other settings and moves in the middle of a fight, such as by putting on a helmet.</summary>
public sealed class ChangeTests
{
    private readonly Fight fight = TestFight.Create();

    [Theory]
    [InlineData(15, 10, 15)]
    [InlineData(6, 6, 6)]
    public void NewHealthIsEmptyAndTooMuchIsLost(int most, int health, int expectedMost)
    {
        Fighter hero = Add();

        fight.Change(hero, TestFight.Settings with { Health = most }, hero.Moves);

        Assert.Equal((health, expectedMost), (hero.Health, hero.MostHealth));
    }

    [Fact]
    public void AMoveThatGoesOnEndsAsItBeganAndTheNextIsNew()
    {
        Fighter hero = Add();
        Fighter rat = fight.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(1f, 0f));
        hero.Wish("attack");
        fight.Step(1);
        fight.Change(hero, TestFight.Settings, TestFight.Moves(("attack", [TestFight.Strike(0.1f, damage: 4)])));
        fight.Step(3);
        Assert.Equal(9, rat.Health);

        hero.Wish("attack");
        fight.Step(3);
        Assert.Equal(5, rat.Health);
    }

    [Fact]
    public void AWishForAMoveThatIsGoneIsForgotten()
    {
        Fighter hero = Add();
        hero.Wish("attack");

        fight.Change(hero, TestFight.Settings, TestFight.Moves(("other", [TestFight.Strike(0.1f)])));
        fight.Step(2);

        Assert.Null(hero.Move);
    }

    [Fact]
    public void ABossWithStagesCannotChange()
    {
        Fighter hero = Add();

        Assert.Throws<ArgumentException>(() => fight.Change(hero, TestFight.Settings with { HealthOfStages = [5, 5] }, hero.Moves));
        Assert.Throws<ArgumentNullException>(() => fight.Change(hero, null!, hero.Moves));
    }

    private Fighter Add()
    {
        return fight.Add(FightSide.Players, TestFight.Settings, TestFight.Moves(("attack", [TestFight.Strike(0.2f)])), TestFight.Body, Vector2.Zero);
    }
}
