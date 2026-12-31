// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies.Tests;

/// <summary>Noticing somebody, waiting, attacking, giving up and going home.</summary>
public sealed class MindTests
{
    private static readonly HeroWish Left = new(new Vector2(-1f, 0f));

    [Fact]
    public void AtHomeItStrollsAndNobodyIsAfterTheHero()
    {
        TrialArena arena = new(TestWalk.CreateField(40, 12), hero: new Vector2(2f, 6f));
        Vector2 home = new(30f, 6f);
        Enemy rat = arena.Enemies.Add("rat", home);
        float farthest = 0f;
        float way = 0f;

        arena.StepSeconds(30f, afterStep: () =>
        {
            farthest = MathF.Max(farthest, Vector2.Distance(rat.Fighter.Feet, home));
            way += rat.Velocity.Length() / TrialArena.StepsPerSecond;
            Assert.InRange(rat.Velocity.Length(), 0f, 1.7f);
            Assert.False(arena.Enemies.IsAnyoneFollowing);
        });

        Assert.InRange(farthest, 0.5f, 1.5f * 1.5f);
        Assert.InRange(way, 3f, 40f);
        Assert.Equal((EnemyActivity.AtHome, home), (rat.Activity, rat.Home));
    }

    [Fact]
    public void ItNoticesOnlyWhomItSeesOrWhoHitsIt()
    {
        TileMap map = TestWalk.ReadMap(
            "..........",
            "....#.....",
            "....#.....",
            "....#.....");
        TrialArena arena = new(map, hero: new Vector2(2.5f, 1.3f));
        Enemy toad = arena.Enemies.Add("toad", new Vector2(6.5f, 1.3f));
        arena.StepSeconds(1f);
        Assert.Equal(EnemyActivity.AtHome, toad.Activity);

        int noticed = 0;
        arena.StepSeconds(0.6f, new HeroWish(new Vector2(0f, 1f)));
        arena.StepUntil(() => toad.Activity == EnemyActivity.Following, new HeroWish(new Vector2(1f, 0f)));
        noticed += toad.HasJustNoticed ? 1 : 0;
        arena.StepSeconds(1f, afterStep: () => noticed += toad.HasJustNoticed ? 1 : 0);
        Assert.Equal(1, noticed);
        Assert.True(arena.Enemies.IsAnyoneFollowing);

        TrialArena behind = new(TestWalk.CreateField(12, 5), hero: new Vector2(2f, 2f), file: ChangeRat(rat =>
            rat with { Before = new StandBefore(), Notices = new EnemyNotices { WithinTiles = 0.1f, GivesUpBeyondTiles = 9f } }));
        Enemy blindRat = behind.Enemies.Add("rat", new Vector2(3f, 2f));
        behind.StepSeconds(1f, new HeroWish(new Vector2(0.001f, 0f)));
        Assert.Equal(EnemyActivity.AtHome, blindRat.Activity);
        behind.Step(new HeroWish(new Vector2(0.001f, 0f), "swing"));
        behind.StepSeconds(0.3f);
        Assert.Equal(EnemyActivity.Following, blindRat.Activity);
    }

    [Fact]
    public void ItGivesUpFarAwayAndGoesHomeAroundWalls()
    {
        TileMap map = TestWalk.ReadMap(
            "..............................",
            "..............................",
            "....................#####.....",
            "....................#.........",
            "....................#.........",
            "....................#####.....",
            "..............................",
            "..............................");
        EnemiesFile file = ChangeRat(rat => rat with { Notices = new EnemyNotices { WithinTiles = 6f, GivesUpBeyondTiles = 8f } });
        TrialArena arena = new(map, hero: new Vector2(27f, 1.3f), health: 1000, file: file);
        Vector2 home = new(21.5f, 4.3f);
        Enemy rat = arena.Enemies.Add("rat", home);
        arena.StepUntil(() => rat.HasJustNoticed, new HeroWish(new Vector2(0f, 1f)));
        arena.StepSeconds(1f, new HeroWish(new Vector2(0f, -1f)));
        arena.StepUntil(() => rat.HasJustGivenUp, Left);
        Assert.False(arena.Enemies.IsAnyoneFollowing);

        arena.StepUntil(() => rat.Activity == EnemyActivity.AtHome, Left);
        Assert.InRange(Vector2.Distance(rat.Fighter.Feet, home), 0f, 0.5f);
    }

    [Fact]
    public void OnlySomeAttackAtOnceAndTheOthersWaitAtTheirDistance()
    {
        TrialArena arena = new(TestWalk.CreateField(30, 20), hero: new Vector2(15f, 10f), health: 100000);

        for (int index = 0; index < 12; index++)
        {
            arena.Enemies.Add("rat", new Vector2(11f + (index % 4 * 2.5f), index < 6 ? 7f : 13f));
        }

        arena.StepSeconds(3f);
        int most = 0;
        int attacks = 0;
        float distances = 0f;
        int count = 0;

        arena.StepSeconds(20f, afterStep: () =>
        {
            Fighter[] rats = [.. arena.Enemies.All.ToArray().Select(rat => rat.Fighter)];
            most = Math.Max(most, rats.Count(rat => rat.Part is WarnPart or DashPart));
            attacks += Count(arena, FightEventKind.MoveBegan);
            distances += rats.Where(rat => rat.Move is null).Sum(rat => Vector2.Distance(rat.Middle, arena.Hero.Middle));
            count += rats.Count(rat => rat.Move is null);
        });

        Assert.Equal(2, most);
        Assert.InRange(attacks, 20, 80);
        Assert.InRange(distances / count, 1.9f, 4f);
    }

    [Fact]
    public void AKindCanHaveItsOwnNumberOfAttackers()
    {
        EnemiesFile file = ChangeRat(rat => rat with { MostAttackersAtOnce = 1 });
        TrialArena arena = new(TestWalk.CreateField(20, 12), hero: new Vector2(10f, 6f), health: 100000, file: file);
        arena.Enemies.Add("rat", new Vector2(7f, 6f));
        arena.Enemies.Add("rat", new Vector2(13f, 6f));
        arena.Enemies.Add("toad", new Vector2(10f, 2f));
        bool togetherWithToad = false;

        arena.StepSeconds(30f, afterStep: () =>
        {
            string[] attackers = [.. arena.Enemies.All.ToArray().Where(enemy => enemy.Fighter.Part is not (null or RestPart)).Select(enemy => enemy.Name)];
            Assert.InRange(attackers.Count(name => name == "rat"), 0, 1);
            togetherWithToad |= attackers.Length == 2;
        });

        Assert.True(togetherWithToad);
    }

    [Fact]
    public void WhoeverWaitsStepsBackWhenSheComesCloser()
    {
        EnemiesFile file = ChangeRat(rat => rat with { Attacks = null });
        TrialArena arena = new(TestWalk.CreateField(30, 12), hero: new Vector2(10f, 6f), file: file);
        Enemy rat = arena.Enemies.Add("rat", new Vector2(14f, 6f));
        arena.StepSeconds(2f);
        Assert.InRange(rat.Fighter.Feet.X, 12.3f, 12.8f);

        arena.StepSeconds(1f, new HeroWish(new Vector2(0.6f, 0f)));
        Assert.True(rat.Fighter.Feet.X > 13f);
        Assert.True(rat.Fighter.Aim.X < -0.9f);
    }

    [Fact]
    public void ABeatenHeroIsLeftAlone()
    {
        TrialArena arena = new(TestWalk.CreateField(30, 12), hero: new Vector2(10f, 6f), health: 1);
        Enemy[] rats = [arena.Enemies.Add("rat", new Vector2(14f, 6f)), arena.Enemies.Add("rat", new Vector2(6f, 6f))];
        arena.StepUntil(() => arena.Hero.IsBeaten);
        arena.StepSeconds(1.5f);
        Assert.All(rats, rat => Assert.True(rat.Fighter.Move is null && rat.Activity != EnemyActivity.Following));
    }

    [Fact]
    public void AnEnemyWithoutNoticesFollowsAtOnceAndAttacksToo()
    {
        EnemiesFile file = ChangeRat(rat => rat with { Notices = null, Before = null });
        TrialArena arena = new(TestWalk.CreateField(60, 12), hero: new Vector2(5f, 6f), file: file);
        Enemy rat = arena.Enemies.Add("rat", new Vector2(55f, 6f));
        Assert.Equal(EnemyActivity.Following, rat.Activity);
        arena.StepUntil(() => arena.Hero.Health < 5);
    }

    [Fact]
    public void ManyWhoGiveUpAtTheSameTimeAllGetHome()
    {
        string wall = new string('#', 19) + "." + new string('#', 20);
        TileMap map = TestWalk.ReadMap([.. Enumerable.Repeat(new string('.', 40), 9), wall, .. Enumerable.Repeat(new string('.', 40), 9)]);
        EnemiesFile file = ChangeRat(rat => rat with { Notices = new EnemyNotices { WithinTiles = 40f, GivesUpBeyondTiles = 60f } });
        TrialArena arena = new(map, hero: new Vector2(19.5f, 8.5f), health: 1, file: file);

        for (int index = 0; index < 60; index++)
        {
            arena.Enemies.Add("rat", new Vector2(1.5f + (index % 18 * 2f), 11.3f + (index / 18 * 2f)));
        }

        arena.StepUntil(() => arena.Hero.IsBeaten, mostSeconds: 60f);
        arena.StepSeconds(40f);
        Assert.All(arena.Enemies.All.ToArray(), rat => Assert.True(
            rat.Activity == EnemyActivity.AtHome && Vector2.Distance(rat.Fighter.Feet, rat.Home) < 3f, $"{rat.Activity} at {rat.Fighter.Feet}, home {rat.Home}"));
    }

    private static int Count(TrialArena arena, FightEventKind kind)
    {
        return arena.Fight.Events.ToArray().Count(happened => happened.Kind == kind);
    }

    private static EnemiesFile ChangeRat(Func<EnemySettings, EnemySettings> change)
    {
        Dictionary<string, EnemySettings> enemies = new(TrialArena.DeepSett.Enemies);
        enemies["rat"] = change(enemies["rat"]);
        return TrialArena.DeepSett with { Enemies = enemies };
    }
}
