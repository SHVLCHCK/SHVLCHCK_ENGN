// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Graphics.Tests;

/// <summary>A sign on the ground must show exactly what is hit, also at a wall and beside a pillar.</summary>
public sealed class AttackSignOutlineTests
{
    /// <summary>In tiles. Nobody sees a smaller difference, and the edge is only drawn with straight pieces.</summary>
    private const float NearTheEdge = 0.03f;

    private static readonly TileMap Map = MapDrawing.Read(
        "#########",
        "#.......#",
        "#...#...#",
        "#.......#",
        "#.......#",
        "#########");

    /// <summary>Lets a real attack hit people on a fine grid, and compares who was hit with the sign.</summary>
    [Theory]
    [InlineData(3.2f, 2.4f, "circle")]
    [InlineData(1.5f, 1.4f, "circle")]
    [InlineData(4.5f, 2.5f, "circle")]
    [InlineData(3.2f, 3.4f, "slice")]
    public void ASignCoversExactlyWhatIsHit(float x, float y, string shape)
    {
        MovesFile moves = CreateMoves(shape);
        Fight fight = new(60, Map.IsLineFree);
        FighterSettings settings = new() { Health = 5, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 1f };
        Fighter attacker = fight.Add(FightSide.Enemies, settings, moves, new Vector2(0.02f), new Vector2(x, y));
        attacker.TurnTo(new Vector2(1f, 0.4f));
        List<Fighter> targets = [.. CreateGrid().Select(place => fight.Add(FightSide.Players, settings, null, new Vector2(0.002f), place))];
        attacker.Wish("blow");
        fight.BeginStep();
        List<HitArea> areas = [];
        fight.FindWarnedAreas(attacker, areas);
        AttackSignOutline outline = new();
        outline.Find(Assert.Single(areas), Map.IsLineFree);

        for (int step = 0; step < 30; step++)
        {
            fight.EndStep();
            fight.BeginStep();
        }

        int hitCount = 0;

        foreach (Fighter target in targets)
        {
            bool isHit = target.Health < target.MostHealth;
            hitCount += isHit ? 1 : 0;

            if (FindDistanceToEdge(outline, target.Middle) > NearTheEdge)
            {
                Assert.True(isHit == IsInside(outline, target.Middle), $"Somebody at {target.Middle} is {(isHit ? "hit" : "not hit")}, but the sign says otherwise.");
            }
        }

        Assert.InRange(hitCount, 50, targets.Count - 50);
    }

    [Fact]
    public void AnotherSignInTheSameObjectMakesNoGarbage()
    {
        AttackSignOutline outline = new();
        HitArea area = new(HitAreaShape.Circle, new Vector2(3.2f, 2.4f), Vector2.UnitX, 1.7f, 0f, 360f);
        Func<Vector2, Vector2, bool> isLineFree = Map.IsLineFree;

        GarbageCheck.AssertMakesNone(() => outline.Find(area, isLineFree));
    }

    private static IEnumerable<Vector2> CreateGrid()
    {
        return from row in Enumerable.Range(0, 80)
               from column in Enumerable.Range(0, 140)
               let place = new Vector2(1.013f + (column * 0.05f), 1.017f + (row * 0.05f))
               where place.X < 7.99f && place.Y < 4.99f && Map.GetShape((int)place.X, (int)place.Y) == TileShape.Empty
               select place;
    }

    /// <summary>The sign is made of triangles from its middle to its edge.</summary>
    private static bool IsInside(AttackSignOutline outline, Vector2 place)
    {
        ReadOnlySpan<AttackSignEdge> edges = outline.Edges;

        for (int index = 1; index < edges.Length; index++)
        {
            Vector2 middle = edges[index].Inner;
            float first = Cross(edges[index - 1].Outer - middle, place - middle);
            float second = Cross(place - middle, edges[index].Outer - middle);
            float third = Cross(edges[index].Outer - edges[index - 1].Outer, place - edges[index - 1].Outer);

            if (first >= 0f && second >= 0f && third >= 0f)
            {
                return true;
            }
        }

        return false;
    }

    private static float FindDistanceToEdge(AttackSignOutline outline, Vector2 place)
    {
        ReadOnlySpan<AttackSignEdge> edges = outline.Edges;
        float nearest = float.MaxValue;

        for (int index = 1; index < edges.Length; index++)
        {
            nearest = MathF.Min(nearest, FindDistance(edges[index - 1].Outer, edges[index].Outer, place));
        }

        return outline.HasSides
            ? MathF.Min(nearest, MathF.Min(FindDistance(edges[0].Inner, edges[0].Outer, place), FindDistance(edges[^1].Inner, edges[^1].Outer, place)))
            : nearest;
    }

    private static float FindDistance(Vector2 from, Vector2 to, Vector2 place)
    {
        Vector2 way = to - from;
        float squared = way.LengthSquared();
        float share = squared < 1e-9f ? 0f : Math.Clamp(Vector2.Dot(place - from, way) / squared, 0f, 1f);
        return Vector2.Distance(place, from + (way * share));
    }

    private static float Cross(Vector2 first, Vector2 second)
    {
        return (first.X * second.Y) - (first.Y * second.X);
    }

    private static MovesFile CreateMoves(string shape)
    {
        FightArea area = shape == "slice" ? new SliceArea { Tiles = 1.7f, Degrees = 110f } : new CircleArea { Tiles = 1.7f };
        MovePart[] blow = [new WarnPart { Seconds = 0.2f }, new StrikePart { Seconds = 0.1f, Damage = 1, Area = area }];
        return new MovesFile { Moves = new Dictionary<string, IReadOnlyList<MovePart>> { ["blow"] = blow } };
    }
}
