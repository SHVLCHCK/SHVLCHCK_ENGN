// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;
using EnemyGroup = Shvlchck.Enemies.EnemyGroup;
using OldEnemy = Shvlchck.Games.DeepSett.Fighting.Enemy;

namespace Shvlchck.DeepSett.Tests.Fighting;

/// <summary>
/// Plays the same against the enemies of this game and against those of the engine, which come from files. What helps against the ones has to
/// help against the others. They need not be equal in every digit.
/// </summary>
public sealed class SameEnemiesTests
{
    private const int StepsPerSecond = Arena.StepsPerSecond;
    private static readonly string[] Field = ["..............", "..............", "..S..E........", "..............", ".............."];

    public static TheoryData<string> Kinds => ["rat", "boar", "toad"];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void WhoeverDoesNothingIsHurtAfterAboutTheSameTime(string kind)
    {
        // How long an enemy waits is chosen by chance, so many fights are compared.
        float[] seconds = [.. CreateSides(kind, Field, seeds: 40).Select(side => side.Average(duel => StepUntil(duel, () => duel.HeroHealth < 5)))];
        Assert.InRange(seconds[1] / seconds[0], 0.8f, 1.25f);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void AStepAsideHelpsWhenTheWarningNoLongerAims(string kind)
    {
        foreach (IDuel duel in CreateSides(kind, Field, seeds: 5).SelectMany(side => side))
        {
            StepUntil(duel, () => duel.Warns);
            Vector2 aim = duel.EnemyAim;
            StepUntil(duel, () => duel.StepsUntilAttack <= 9);

            // Until this attack is over.
            Repeat(duel, StepsPerSecond, () => new Keys(new Vector2(-aim.Y, aim.X)));
            Assert.Equal(5, duel.HeroHealth);
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ARollGetsHerThroughAnAttack(string kind)
    {
        foreach (IDuel[] side in CreateSides(kind, Field, seeds: 1))
        {
            Assert.All(side, duel =>
            {
                StepUntil(duel, () => duel.Attacks && Vector2.Distance(duel.AttackPlace, duel.HeroFeet) < 1.4f);
                Vector2 toAttack = duel.EnemyFeet - duel.HeroFeet;
                duel.Step(new Keys(Vector2.Normalize(toAttack), IsRolling: true));
                Repeat(duel, 20, () => new Keys(Vector2.Normalize(toAttack)));
                Assert.Equal(5, duel.HeroHealth);
            });
        }
    }

    [Theory]
    [InlineData("rat", 2)]
    [InlineData("boar", 4)]
    [InlineData("toad", 2)]
    public void ItTakesTheSameNumberOfBlows(string kind, int blows)
    {
        foreach (IDuel duel in CreateSides(kind, ["....", ".SE.", "...."], seeds: 1).SelectMany(side => side))
        {
            int hits = 0;
            int health = duel.EnemyHealth;

            for (int step = 0; step < 20 * StepsPerSecond && health > 0; step++)
            {
                Vector2 way = duel.EnemyFeet - duel.HeroFeet;
                bool isNear = way.Length() < 1.4f;
                duel.Step(new Keys(Vector2.Normalize(way) * (isNear ? 0.01f : 1f), IsSwinging: isNear && step % 24 == 0));
                hits += duel.EnemyHealth < health ? 1 : 0;
                health = duel.EnemyHealth;
            }

            Assert.Equal((0, blows), (health, hits));
        }
    }

    [Fact]
    public void ABoarThatRunsIntoAWallCanBeHitForAWhile()
    {
        foreach (IDuel duel in CreateSides("boar", [".........", ".S..E....", "........."], seeds: 1).SelectMany(side => side))
        {
            StepUntil(duel, () => duel.Warns && duel.StepsUntilAttack <= 12);
            Repeat(duel, 40, () => new Keys(new Vector2(0f, 1f)));
            Vector2 atWall = duel.EnemyFeet;
            Assert.InRange(atWall.X, 0.4f, 1f);
            Repeat(duel, 70, () => default);
            Assert.InRange(Vector2.Distance(atWall, duel.EnemyFeet), 0f, 0.05f);
            Assert.False(duel.Warns);
            Repeat(duel, 90, () => default);
            Assert.InRange(Vector2.Distance(atWall, duel.EnemyFeet), 0.1f, 9f);
        }
    }

    [Fact]
    public void ASwingSweepsTheSpitOfAToadAway()
    {
        foreach (IDuel duel in CreateSides("toad", Field, seeds: 1).SelectMany(side => side))
        {
            StepUntil(duel, () => duel.Attacks && Vector2.Distance(duel.AttackPlace, duel.HeroFeet) < 1.7f);
            duel.Step(new Keys(Vector2.Normalize(duel.EnemyFeet - duel.HeroFeet) * 0.01f, IsSwinging: true));
            Repeat(duel, 30, () => default);
            Assert.Equal((5, false), (duel.HeroHealth, duel.Attacks));
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void WhoeverRunsFarEnoughIsLeftAlone(string kind)
    {
        string[] rows = [new string('.', 60), "..........E..S" + new string('.', 46), new string('.', 60)];

        foreach (IDuel duel in CreateSides(kind, rows, seeds: 1).SelectMany(side => side))
        {
            Vector2 home = duel.EnemyFeet;
            StepUntil(duel, () => duel.IsFollowing);
            Repeat(duel, 9 * StepsPerSecond, () => new Keys(new Vector2(1f, 0f)));
            Assert.False(duel.IsFollowing);
            Repeat(duel, 25 * StepsPerSecond, () => default);
            Assert.InRange(Vector2.Distance(duel.EnemyFeet, home), 0f, 3f);
        }
    }

    /// <returns>First the duels of this game, and then those of the engine.</returns>
    private static IDuel[][] CreateSides(string kind, string[] rows, int seeds)
    {
        string[] drawing = [.. rows.Select(row => row.Replace('E', kind[0]))];
        return
        [
            [.. Enumerable.Range(1, seeds).Select(seed => new OldDuel(drawing, seed))],
            [.. Enumerable.Range(1, seeds).Select(seed => new NewDuel(kind, drawing, seed))],
        ];
    }

    /// <returns>How many seconds it took.</returns>
    private static float StepUntil(IDuel duel, Func<bool> isReached)
    {
        for (int step = 0; step < 30 * StepsPerSecond; step++)
        {
            if (isReached())
            {
                return (float)step / StepsPerSecond;
            }

            duel.Step(default);
        }

        throw new Xunit.Sdk.XunitException($"It did not happen in {duel}.");
    }

    private static void Repeat(IDuel duel, int steps, Func<Keys> choose)
    {
        for (int step = 0; step < steps; step++)
        {
            duel.Step(choose());
        }
    }

    private readonly record struct Keys(Vector2 Way, bool IsSwinging = false, bool IsRolling = false);

    /// <summary>One hero against one enemy, whoever calculates it.</summary>
    private interface IDuel
    {
        Vector2 HeroFeet { get; }

        int HeroHealth { get; }

        Vector2 EnemyFeet { get; }

        Vector2 EnemyAim { get; }

        int EnemyHealth { get; }

        bool IsFollowing { get; }

        bool Warns { get; }

        int StepsUntilAttack { get; }

        /// <summary>Gets whether something is on its way that hurts: the enemy or its spit.</summary>
        bool Attacks { get; }

        Vector2 AttackPlace { get; }

        void Step(Keys keys);
    }

    private sealed class OldDuel(string[] rows, int seed) : IDuel
    {
        private readonly AreaRun run = Arena.Start(TestRules.Usual, Arena.Draw(rows), seed);
        private OldEnemy? last;

        public Vector2 HeroFeet => run.Hero.Feet;

        public int HeroHealth => run.Hero.HitsLeft;

        public Vector2 EnemyFeet => Enemy.Walker.Feet;

        public Vector2 EnemyAim => Enemy.Aim;

        public int EnemyHealth => Enemy.HitsLeft;

        public bool IsFollowing => Enemy.State is not (EnemyState.AtHome or EnemyState.GoingHome);

        public bool Warns => Enemy.State == EnemyState.Warning;

        public int StepsUntilAttack => Enemy.StepsUntilAttack ?? int.MaxValue;

        public bool Attacks => run.Spits.All.Count > 0 || (Enemy.Kind != EnemyKind.Toad && Enemy.State == EnemyState.Attacking);

        public Vector2 AttackPlace => run.Spits.All.Count > 0 ? run.Spits.All[0].Place : EnemyFeet;

        /// <summary>Gets the enemy, also after it is gone.</summary>
        private OldEnemy Enemy => last = run.Enemies.All.FirstOrDefault() ?? last!;

        public void Step(Keys keys)
        {
            _ = Enemy;
            run.Step(new HeroInput(keys.Way, IsSwingPressed: keys.IsSwinging, IsRollPressed: keys.IsRolling));
        }
    }

    private sealed class NewDuel : IDuel
    {
        private readonly Fight fight;
        private readonly EnemyGroup enemies;
        private readonly Walker walker;
        private readonly Fighter hero;
        private readonly Shvlchck.Enemies.Enemy enemy;

        public NewDuel(string kind, string[] rows, int seed)
        {
            TileMap map = Arena.Draw(rows).Map;
            RunRules rules = TestRules.Usual;
            using GameData data = GameData.OpenFolder(Path.Combine(AppContext.BaseDirectory, "Trials"));
            fight = new Fight(StepsPerSecond, map.IsLineFree);
            EnemiesFile file = EnemiesFile.Load(data, "deep-sett.enemies.json", MovesFile.Load(data, "deep-sett.moves.json"));
            enemies = new EnemyGroup(fight, file, map, new RandomNumbers(seed), StepsPerSecond);
            enemy = enemies.Add(kind, FindMark(map, kind));
            walker = new Walker(map, rules.Walk, FindMark(map, "start"), StepsPerSecond);
            FighterSettings settings = new()
            {
                Health = 5,
                WhenHit = new WhenHit { DazedSeconds = 0.25f, StopsMove = true, SafeSeconds = 1.2f },
                BeatenSeconds = 2f,
                RememberSeconds = 0.2f,
            };
            Vector2 body = new(rules.Walk.Box.TilesWide, rules.Walk.Box.TilesHigh);
            hero = fight.Add(FightSide.Players, settings, MovesFile.Load(data, "heroine.moves.json"), body, walker.Feet);
        }

        public Vector2 HeroFeet => hero.Feet;

        public int HeroHealth => hero.Health;

        public Vector2 EnemyFeet => enemy.Fighter.Feet;

        public Vector2 EnemyAim => enemy.Fighter.Aim;

        public int EnemyHealth => enemy.Fighter.Health;

        public bool IsFollowing => enemy.Activity == EnemyActivity.Following;

        public bool Warns => enemy.Fighter.Part is WarnPart;

        public int StepsUntilAttack => enemy.Fighter.Part is WarnPart warn
            ? (int)MathF.Round((1f - enemy.Fighter.PartProgress) * warn.Seconds * StepsPerSecond)
            : int.MaxValue;

        public bool Attacks => fight.Shots.Length > 0 || enemy.Fighter.Part is DashPart;

        public Vector2 AttackPlace => fight.Shots.Length > 0 ? fight.Shots[0].Place : EnemyFeet;

        public void Step(Keys keys)
        {
            if (keys.Way != Vector2.Zero)
            {
                hero.TurnTo(keys.Way);
            }

            if (keys.IsSwinging || keys.IsRolling)
            {
                hero.Wish(keys.IsRolling ? "roll" : "swing");
            }

            if (!fight.BeginStep())
            {
                return;
            }

            if (hero.IsCarried)
            {
                walker.Glide(hero.Velocity, helpsAroundCorners: true);
            }
            else
            {
                walker.StepWithoutTurning(keys.Way, hero.SpeedShare);
            }

            hero.MoveTo(walker.Feet);
            enemies.Step(hero);
            fight.EndStep();
        }

        private static Vector2 FindMark(TileMap map, string name)
        {
            return map.Marks.Single(mark => mark.Name == name).BottomCenter;
        }
    }
}
