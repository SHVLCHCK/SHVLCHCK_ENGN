// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.Spadework.Creatures;
using Shvlchck.Games.Spadework.Files;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Spadework.Tests.Creatures;

/// <summary>Compares the creatures of this game with those of the engine, which come from a file. They have to go the same ways.</summary>
public sealed class SameCreaturesTests
{
    private const int StepsPerSecond = 60;

    /// <summary>The way of a bee is calculated differently, so it can be rounded to the place beside it.</summary>
    private const float Tolerance = 2f * TileBox.SmallestMove;

    /// <summary>It has a pit, walls, slopes, a ledge, steps and a hole that is too small for a hop.</summary>
    private static readonly TileMap Map = MapDrawing.Read(
        "##################################",
        "#................................#",
        "#................................#",
        "#................................#",
        "#................................#",
        "#.............====...............#",
        "#..............................###",
        "#.......d#b...........##.......###",
        "#......d###b.........####.....####",
        "##########################.#######",
        "##########################.#######");

    [Theory]
    [InlineData(nameof(CreatureKind.Beetle), 4.5f, 2f)]
    [InlineData(nameof(CreatureKind.Beetle), 15.5f, 6f)]
    [InlineData(nameof(CreatureKind.Beetle), 28.5f, 2f)]
    [InlineData(nameof(CreatureKind.Frog), 4.5f, 2f)]
    [InlineData(nameof(CreatureKind.Frog), 15.5f, 6f)]
    [InlineData(nameof(CreatureKind.Frog), 28.5f, 2f)]
    [InlineData(nameof(CreatureKind.Frog), 14.5f, 8f)]
    [InlineData(nameof(CreatureKind.Bee), 6.5f, 6f)]
    public void TheyGoAsFarTurnAtTheSamePlacesAndHopAsHigh(string kindName, float x, float y)
    {
        CreatureKind kind = Enum.Parse<CreatureKind>(kindName);
        Vector2 feet = new(x, y);
        CreatureGroup old = new([new CreaturePlace(kind, feet)], CreateRules(), Map, StepsPerSecond);
        Side side = new(kind, feet);
        int turns = 0;

        for (int step = 0; step < 60 * StepsPerSecond; step++)
        {
            bool facedRight = old.All[0].FacesRight;
            old.Step();
            side.Step(new Vector2(1.5f, 2f), isOnGround: true);
            turns += old.All[0].FacesRight != facedRight ? 1 : 0;

            Assert.Equal(old.All[0].Feet.X, side.Enemy.Fighter.Feet.X, Tolerance);
            Assert.Equal(old.All[0].Feet.Y, side.Enemy.Fighter.Feet.Y, Tolerance);
            Assert.Equal((step, old.All[0].FacesRight), (step, side.Enemy.FacesRight));
            Assert.Equal(GetPosture(old.All[0].Action), side.Enemy.Posture);
        }

        Assert.InRange(turns, 4, 100);
    }

    [Theory]
    [InlineData(nameof(CreatureKind.Beetle))]
    [InlineData(nameof(CreatureKind.Frog))]
    [InlineData(nameof(CreatureKind.Bee))]
    public void JumpingOnThemHelpsAndTouchingThemHurts(string kindName)
    {
        CreatureKind kind = Enum.Parse<CreatureKind>(kindName);
        Vector2 feet = new(4.5f, kind == CreatureKind.Bee ? 6f : 2f);

        Side fromAbove = new(kind, feet);
        fromAbove.Step(feet + new Vector2(0f, 1.2f), isOnGround: false);
        fromAbove.Step(feet + new Vector2(0f, 0.5f), isOnGround: false);
        Assert.Equal((true, 3, 1.4f), (fromAbove.Enemy.Fighter.IsBeaten, fromAbove.Hero.Health, fromAbove.Hero.BounceTilesHigh));

        // It falls down and is gone after half a second, as in the game.
        for (int step = 0; step < 32; step++)
        {
            fromAbove.Step(new Vector2(1.5f, 2f), isOnGround: false);
        }

        Assert.True(fromAbove.Enemy.Fighter.IsGone);

        Side fromTheSide = new(kind, feet);
        fromTheSide.Step(feet + new Vector2(0.5f, 0f), isOnGround: true);
        Assert.Equal((false, 2), (fromTheSide.Enemy.Fighter.IsBeaten, fromTheSide.Hero.Health));
    }

    private static CreatureRules CreateRules()
    {
        using GameData data = GameData.OpenFolder(TestData.Folder);
        return CreaturesFile.Read(data).Rules;
    }

    private static EnemyPosture GetPosture(CreatureAction action)
    {
        return action switch
        {
            CreatureAction.Walk => EnemyPosture.Walking,
            CreatureAction.Turn => EnemyPosture.Turning,
            CreatureAction.Sit => EnemyPosture.Standing,
            CreatureAction.Crouch => EnemyPosture.Crouching,
            CreatureAction.Rise => EnemyPosture.Rising,
            CreatureAction.Fall => EnemyPosture.Falling,
            CreatureAction.Land => EnemyPosture.Landed,
            _ => EnemyPosture.Flying,
        };
    }

    /// <summary>One enemy of the engine, and a hero who is put anywhere.</summary>
    private sealed class Side
    {
        private readonly Fight fight = new(StepsPerSecond, Map.IsLineFree, isSeenFromTheSide: true);
        private readonly EnemyGroup enemies;

        public Side(CreatureKind kind, Vector2 feet)
        {
            using GameData data = GameData.OpenFolder(Path.Combine(AppContext.BaseDirectory, "Trials"));
            enemies = new EnemyGroup(fight, EnemiesFile.Load(data, "spadework.enemies.json"), Map, new RandomNumbers(1), StepsPerSecond);
            FighterSettings hero = new()
            {
                Health = 3,
                WhenHit = new WhenHit { DazedSeconds = 0.3f, StopsMove = true, SafeSeconds = 1.3f },
                BeatenSeconds = 1f,
                JumpsOn = new JumpOnTop { Damage = 1, BounceTilesHigh = 1.4f },
            };
            Hero = fight.Add(FightSide.Players, hero, null, new Vector2(0.625f, 1.875f), new Vector2(1.5f, 2f));
            Enemy = enemies.Add(kind.ToString().ToLowerInvariant(), feet);
        }

        public Fighter Hero { get; }

        public Enemy Enemy { get; }

        public void Step(Vector2 heroFeet, bool isOnGround)
        {
            Assert.True(fight.BeginStep());
            enemies.Step(Hero);
            Hero.MoveTo(heroFeet, isOnGround);
            fight.EndStep();
        }
    }
}
