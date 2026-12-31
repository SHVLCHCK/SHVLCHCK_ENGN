// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Fights.Tests;

/// <summary>Shots and clouds that a game sends off by itself, without a move of anybody.</summary>
public sealed class SendingTests
{
    private static readonly MovesFile Moves = TestShots.With(TestShots.Spit, TestShots.Stink with { SecondsToGrow = 0f }, new RestPart { Seconds = 1f });

    [Fact]
    public void AShotFliesFromAnyPlaceAndBelongsToItsOwner()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter rat = Add(fight, FightSide.Enemies, 20f);
        fight.BeginStep();
        fight.SendShot(hero, Moves, "spit", new Vector2(17f, 0.5f), new Vector2(3f, 0f));
        Assert.Equal(1, fight.Count(FightEventKind.ShotFired));
        fight.EndStep();
        Assert.Equal(18f, fight.Shots[0].Place.X, precision: 4);
        fight.Step(2);
        FightEvent hit = fight.Events.ToArray().Single(happened => happened.Kind == FightEventKind.Hit);

        Assert.Equal((rat, hero, "spit", "spit"), (hit.Fighter, hit.Attacker, hit.Move, hit.Thing));
        Assert.Equal(9, rat.Health);
        Assert.Equal(10, hero.Health);
    }

    [Fact]
    public void ACloudThatGrowsInNoTimeIsABlowAroundAPlace()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter near = Add(fight, FightSide.Enemies, 21f);
        Fighter far = Add(fight, FightSide.Enemies, 30f);
        fight.BeginStep();
        fight.LeaveCloud(hero, Moves, "stink", new Vector2(20f, 0f));
        Assert.Equal(1, fight.Count(FightEventKind.CloudLeft));
        fight.EndStep();

        Assert.Equal((9, 10), (near.Health, far.Health));
    }

    [Fact]
    public void WhatIsWrongIsSaidInPlainWords()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter stranger = Add(TestFight.Create(), FightSide.Players, 0f);
        Assert.Contains("BeginStep", Assert.Throws<InvalidOperationException>(() => fight.LeaveCloud(hero, Moves, "stink", Vector2.Zero)).Message, StringComparison.Ordinal);
        fight.BeginStep();

        Assert.Contains("direction", Assert.Throws<ArgumentException>(() => fight.SendShot(hero, Moves, "spit", Vector2.Zero, Vector2.Zero)).Message, StringComparison.Ordinal);
        Assert.Contains("'spit'", Assert.Throws<ArgumentException>(() => fight.SendShot(hero, Moves, "bee", Vector2.Zero, TestFight.Right)).Message, StringComparison.Ordinal);
        Assert.Contains("'stink'", Assert.Throws<ArgumentException>(() => fight.LeaveCloud(hero, Moves, "fire", Vector2.Zero)).Message, StringComparison.Ordinal);
        Assert.Contains("not in the fight", Assert.Throws<ArgumentException>(() => fight.LeaveCloud(stranger, Moves, "stink", Vector2.Zero)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SendingMakesNoGarbage()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Add(fight, FightSide.Enemies, 3f, health: 1000000);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                if (fight.BeginStep())
                {
                    fight.SendShot(hero, Moves, "spit", new Vector2(1f, 0.5f), TestFight.Right);
                    fight.LeaveCloud(hero, Moves, "stink", new Vector2(3f, 0f));
                    fight.EndStep();
                }
            }
        });
    }

    private static Fighter Add(Fight fight, FightSide side, float x, int health = 10)
    {
        return fight.Add(side, TestFight.Settings with { Health = health }, null, TestFight.Body, new Vector2(x, 0f));
    }
}
