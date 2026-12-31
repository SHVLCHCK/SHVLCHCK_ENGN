// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies.Tests;

/// <summary>A crowd that keeps its size, and homes that fill again.</summary>
public sealed class CrowdAndHomesTests
{
    private static readonly IReadOnlyDictionary<char, string> Marks = new Dictionary<char, string> { ['a'] = "arrival", ['B'] = "boar" };

    private static readonly TileMap Map = MarkedMaps.Read(
        Marks,
        "####################",
        "#a................a#",
        "#..................#",
        "#..................#",
        "#..................#",
        "#B................B#",
        "####################");

    private static readonly EnemyCrowdSettings Rats = new()
    {
        Enemy = "rat", Sizes = [5, 20], ArrivesAt = "arrival", TilesFromHero = 4f, ArriveInSecond = 10f,
    };

    private static readonly EnemyHomesSettings Boars = new() { Kinds = ["boar"], SecondsUntilNew = 1f, TilesFromHero = 5f };

    private static readonly Vector2 HeroPlace = new(10f, 3f);

    [Fact]
    public void ACrowdIsThereAtOnceAndNotTooNear()
    {
        TestCrowd game = new(Map, HeroPlace);
        CreateCrowd().FillAtOnce(game.Enemies, HeroPlace, wanted: 20);

        Assert.Equal(20, game.Enemies.All.Length);
        Assert.All(game.Enemies.All.ToArray(), rat => Assert.True(Vector2.Distance(rat.Fighter.Feet, HeroPlace) >= Rats.TilesFromHero));
    }

    [Fact]
    public void ACrowdGrowsAndShrinksToTheWantedNumber()
    {
        TestCrowd game = new(Map, HeroPlace);
        EnemyCrowd crowd = CreateCrowd();
        StepCrowd(game, crowd, wanted: 8, steps: 30);
        Assert.InRange(crowd.Count(game.Enemies), 1, 6);

        StepCrowd(game, crowd, wanted: 8, steps: 60);
        Assert.Equal(8, crowd.Count(game.Enemies));

        StepCrowd(game, crowd, wanted: 3, steps: 30);
        Assert.Equal(3, crowd.Count(game.Enemies));
    }

    [Fact]
    public void WithoutAPlaceNobodyComes()
    {
        TileMap closed = MarkedMaps.Read(Marks, "####", "#..#", "####");
        TestCrowd game = new(closed, new Vector2(1.5f, 1.3f));
        EnemyCrowd crowd = new(Rats, closed, new RandomNumbers(1), TestCrowd.StepsPerSecond);
        crowd.FillAtOnce(game.Enemies, game.Hero.Feet, wanted: 5);
        StepCrowd(game, crowd, wanted: 5, steps: 60);

        Assert.False(crowd.CanArrive);
        Assert.Equal(0, crowd.Count(game.Enemies));
    }

    [Fact]
    public void AHomeFillsAgainAfterAWhileAndOnlyWhenTheHeroIsFar()
    {
        TestCrowd game = new(Map, HeroPlace);
        EnemyHomes homes = new(Boars, Map, TestCrowd.StepsPerSecond);
        homes.FillAll(game.Enemies);
        Assert.Equal((true, 2, 2), (homes.AreComplete, homes.ResidentCount, game.Enemies.All.Length));

        game.Fight.Remove(game.Enemies.All[0].Fighter);
        StepHomes(game, homes, HeroPlace, steps: 30);
        Assert.Equal(1, homes.ResidentCount);

        StepHomes(game, homes, hero: new Vector2(1.5f, 1.3f), steps: 60);
        Assert.Equal(1, homes.ResidentCount);

        StepHomes(game, homes, HeroPlace, steps: 2);
        Assert.Equal(2, homes.ResidentCount);
    }

    [Fact]
    public void AKindWithoutAHomeIsNoticed()
    {
        Assert.False(new EnemyHomes(Boars with { Kinds = ["boar", "rat"] }, Map, TestCrowd.StepsPerSecond).AreComplete);
    }

    /// <summary>Rats have only one stage, so none of them is a boss.</summary>
    [Fact]
    public void AUsualEnemyIsNoBoss()
    {
        TestCrowd game = new(Map, HeroPlace);
        game.Enemies.Add("rat", new Vector2(8f, 3f));
        game.StepSeconds(1f);

        Assert.Equal(EnemyActivity.Following, game.Enemies.All[0].Activity);
        Assert.Null(game.Enemies.FollowingBoss);
    }

    private static EnemyCrowd CreateCrowd()
    {
        return new EnemyCrowd(Rats, Map, new RandomNumbers(1), TestCrowd.StepsPerSecond);
    }

    private static void StepCrowd(TestCrowd game, EnemyCrowd crowd, int wanted, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            game.Fight.BeginStep();
            crowd.Step(game.Fight, game.Enemies, HeroPlace, wanted);
            game.Enemies.Step(game.Hero);
            game.Fight.EndStep();
        }
    }

    private static void StepHomes(TestCrowd game, EnemyHomes homes, Vector2 hero, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            game.Fight.BeginStep();
            homes.Step(game.Enemies, hero);
            game.Fight.EndStep();
        }
    }
}
