// 270101_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>Warnings and what they show, dashes against walls, and moments in which blows count.</summary>
public sealed class WarningTests
{
    [Fact]
    public void AWarningTurnsWithTheTargetUntilItStopsAiming()
    {
        Fight fight = TestFight.Create();
        Fighter rat = Add(fight, FightSide.Enemies, 0f, new WarnPart { Seconds = 0.5f, StopsAimingBefore = 0.2f }, TestFight.Strike(0.1f));
        rat.TurnTo(TestFight.Right);
        rat.Wish("attack");
        fight.Step(3);
        Assert.True(rat.IsAiming);
        rat.TurnTo(TestFight.Up);
        Assert.Equal(TestFight.Up, rat.Aim);

        fight.Step();
        Assert.False(rat.IsAiming);
        rat.TurnTo(TestFight.Right);
        Assert.Equal(TestFight.Up, rat.Aim);
    }

    [Fact]
    public void AWarningShowsExactlyWhatIsHit()
    {
        FightArea[] areas =
        [
            new CircleArea { Tiles = 2f },
            new SliceArea { Tiles = 2.5f, Degrees = 90f, TilesBehind = 0.2f },
            new StripArea { Tiles = 3f, TilesWide = 0.5f },
            new BoxArea { Tiles = 2f, TilesHigh = 1f, TilesUp = 0.3f },
            new BodyArea { TilesAround = 0.5f },
        ];

        foreach (FightArea area in areas)
        {
            CompareWithHits(new Vector2(0.8f, 0.6f), TestFight.Strike(0.1f, area));
            CompareWithHits(new Vector2(-1f, 0f), new DashPart { Seconds = 0.2f, Tiles = 1.5f }, TestFight.Strike(0.1f, area));
        }

        CompareWithHits(TestFight.Right, new DashPart { Seconds = 2f, Tiles = 3f, Damage = 1, TilesAround = 0.1f });
        CompareWithHits(TestFight.Up, new ShootPart { Seconds = 0.1f, Shot = "spit" });
    }

    [Fact]
    public void WarnedWaysEndAtWalls()
    {
        Fight fight = TestFight.Create((from, to) => from.X < 2f && to.X < 2f);
        Fighter boar = Add(fight, FightSide.Enemies, 0f, new WarnPart { Seconds = 1f }, new DashPart { Seconds = 1f, Tiles = 8f, Damage = 1 });
        boar.TurnTo(TestFight.Right);
        boar.Wish("attack");
        fight.Step(2);
        List<HitArea> areas = [];
        fight.FindWarnedAreas(boar, areas);

        HitArea strip = Assert.Single(areas);
        Assert.Equal(HitAreaShape.Strip, strip.Shape);
        Assert.InRange(strip.Place.X + strip.Tiles, 2f, 2.6f);

        fight.Step(12);
        fight.FindWarnedAreas(boar, areas);
        Assert.Empty(areas);
        Assert.NotNull(Fight.FindHitArea(boar));
    }

    [Fact]
    public void WhoeverRunsIntoAWallGoesOnWithTheMoveForIt()
    {
        Fight fight = TestFight.Create();
        MovesFile moves = TestFight.Moves(
            ("attack", [new DashPart { Seconds = 1f, Tiles = 10f, AtWall = "stunned" }, new RestPart { Seconds = 1f }]),
            ("stunned", [new RestPart { Seconds = 0.5f, IsOpen = true }]));
        Fighter boar = fight.Add(FightSide.Enemies, TestFight.Settings, moves, TestFight.Body, Vector2.Zero);
        boar.TurnTo(TestFight.Right);
        boar.Wish("attack");
        fight.Step(3);
        Assert.Equal("attack", boar.Move);

        // Now a wall holds it.
        fight.BeginStep();
        fight.EndStep();
        fight.Step();
        Assert.Equal(("stunned", TestFight.Right), (boar.Move, boar.Aim));
        fight.Step(6);
        Assert.Null(boar.Move);
    }

    [Fact]
    public void BlowsBounceOffUntilThereIsAnOpening()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f, TestFight.Strike(0.2f));
        FighterSettings hard = TestFight.Settings with { OnlyHitWhenOpen = true, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false } };
        Fighter boss = fight.Add(
            FightSide.Enemies, hard, TestFight.Moves(("open", [new RestPart { Seconds = 1f, IsOpen = true }])), TestFight.Body, new Vector2(1f, 0f));
        hero.Wish("attack");
        fight.Step();
        Assert.Equal((1, 0), (fight.Count(FightEventKind.Blocked), fight.Count(FightEventKind.Avoided)));
        Assert.True(boss.IsClosed);
        fight.Step();
        Assert.Equal((10, 0), (boss.Health, fight.Count(FightEventKind.Blocked)));

        boss.Wish("open");
        fight.Step(2);
        hero.Wish("attack");
        fight.Step(2);
        Assert.Equal(9, boss.Health);
    }

    private static Fighter Add(Fight fight, FightSide side, float x, params MovePart[] parts)
    {
        return fight.Add(side, TestFight.Settings, TestShots.Moves(parts), TestFight.Body, new Vector2(x, 0f));
    }

    /// <summary>Puts hundreds of small ones on the ground, and compares who is hit with what the warning showed.</summary>
    private static void CompareWithHits(Vector2 aim, params MovePart[] parts)
    {
        const float Apart = 0.37f;
        const float Edge = 6f;
        List<Vector2> places = [];

        for (float x = -Edge; x <= Edge; x += Apart)
        {
            for (float y = -Edge; y <= Edge; y += Apart)
            {
                places.Add(new Vector2(x, y));
            }
        }

        // A shot hits only the first one, so then each of them needs a fight of its own.
        IEnumerable<Vector2[]> groups = parts[^1] is ShootPart ? places.Where(place => MathF.Abs(place.X) < 1f).Chunk(1) : [[.. places]];
        Assert.NotEqual(0, groups.Sum(group => CompareWithHits(aim, group, parts)));
    }

    /// <returns>How many were hit.</returns>
    private static int CompareWithHits(Vector2 aim, Vector2[] places, MovePart[] parts)
    {
        const float Small = 0.01f;
        Fight fight = TestFight.Create();
        Fighter attacker = Add(fight, FightSide.Enemies, 0f, [new WarnPart { Seconds = 0.2f }, .. parts]);
        Fighter[] targets =
            [.. places.Select(place => fight.Add(FightSide.Players, TestFight.Settings, null, new Vector2(Small, Small), place))];
        attacker.TurnTo(aim);
        attacker.Wish("attack");
        fight.Step();
        List<HitArea> areas = [];
        fight.FindWarnedAreas(attacker, areas);
        fight.Step(30);

        // The targets are not quite points, the front of a shot is round, and a dash has gone a little at the end of its first step.
        float edge = parts[^1] switch
        {
            ShootPart => TestShots.Spit.Size / 2f,
            DashPart dash => dash.Tiles / dash.Seconds / TestFight.StepsPerSecond * 1.1f,
            _ => 2f * Small,
        };

        foreach (Fighter target in targets)
        {
            bool isHit = target.Health < target.MostHealth;
            bool canBeHit = areas.Exists(area => Holds(area, target.Center, slack: 2f * Small));
            bool mustBeHit = areas.Exists(area => Holds(area, target.Center, slack: -edge));
            Assert.True(isHit ? canBeHit : !mustBeHit, $"{parts[^1]} at {target.Center}: hit {isHit}, warned {areas[0]}");
        }

        return targets.Count(target => target.Health < target.MostHealth);
    }

    private static bool Holds(HitArea area, Vector2 place, float slack)
    {
        Vector2 way = place - area.Place;
        float along = Vector2.Dot(way, area.Direction);
        float across = MathF.Abs((way.X * area.Direction.Y) - (way.Y * area.Direction.X));

        return area.Shape switch
        {
            HitAreaShape.Circle => way.Length() <= area.Tiles + slack,
            HitAreaShape.Slice => way.Length() <= area.Tiles + slack
                && (MathF.Atan2(across, along) - (float.DegreesToRadians(area.Degrees) / 2f)) * way.Length() <= slack,
            _ => along >= -slack && along <= area.Tiles + slack && across <= (area.TilesWide / 2f) + slack,
        };
    }
}
