// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Fights;

namespace Shvlchck.FightViews;

/// <summary>One place at the edge of a sign.</summary>
/// <param name="Inner">The place inside of the sign that belongs to it, such as the middle of a circle.</param>
/// <param name="Outer">The place at the edge.</param>
internal readonly record struct AttackSignEdge(Vector2 Inner, Vector2 Outer);

/// <summary>
/// Finds the edge of the ground that an attack hits. A strike does not go through walls, so its area ends there, and there is a gap behind a pillar.
/// It uses the same question about free lines as the fight, so that a sign shows exactly what counts.
/// </summary>
/// <remarks>The object can be used again and again, and then makes no garbage.</remarks>
internal sealed class AttackSignOutline
{
    /// <summary>How many lines go from the middle to the edge of a whole circle.</summary>
    private const int LinesInCircle = 64;

    /// <summary>Each time, the place of a wall is known twice as well.</summary>
    private const int TimesToHalve = 10;

    /// <summary>When the edges of two lines side by side differ by more than this, in tiles, a corner is between them.</summary>
    private const float LeastJump = 0.12f;

    private readonly List<AttackSignEdge> edges = [];

    /// <summary>The edge. It is a closed way for a circle and a strip, and an open one for a slice.</summary>
    public ReadOnlySpan<AttackSignEdge> Edges => CollectionsMarshal.AsSpan(edges);

    /// <summary>Whether the sign has two straight sides that begin in the middle, as a slice has.</summary>
    public bool HasSides { get; private set; }

    /// <summary>Finds the edge of another area.</summary>
    /// <param name="area">The area.</param>
    /// <param name="isLineFree">Says whether nothing is between two places.</param>
    public void Find(in HitArea area, Func<Vector2, Vector2, bool> isLineFree)
    {
        edges.Clear();
        HasSides = area.Shape == HitAreaShape.Slice && area.Degrees < 360f;

        if (area.Shape == HitAreaShape.Strip)
        {
            AddStrip(area);
        }
        else
        {
            AddLines(area, HasSides ? area.Degrees : 360f, isLineFree);
        }
    }

    /// <summary>The way that a dash goes ends at walls already.</summary>
    private void AddStrip(in HitArea area)
    {
        Vector2 aside = new Vector2(-area.Direction.Y, area.Direction.X) * (area.TilesWide / 2f);
        Vector2 end = area.Place + (area.Direction * area.Tiles);
        edges.Add(new AttackSignEdge(area.Place, area.Place + aside));
        edges.Add(new AttackSignEdge(area.Place, area.Place - aside));
        edges.Add(new AttackSignEdge(end, end - aside));
        edges.Add(new AttackSignEdge(end, end + aside));
        edges.Add(edges[0]);
    }

    private void AddLines(in HitArea area, float degrees, Func<Vector2, Vector2, bool> isLineFree)
    {
        int count = Math.Max((int)MathF.Ceiling(LinesInCircle * degrees / 360f), 1);
        float middle = MathF.Atan2(area.Direction.Y, area.Direction.X);
        float first = middle - float.DegreesToRadians(degrees / 2f);
        float between = float.DegreesToRadians(degrees) / count;
        Line last = Measure(area, first, isLineFree);
        edges.Add(last.ToEdge(area.Place));

        for (int index = 1; index <= count; index++)
        {
            Line next = Measure(area, first + (between * index), isLineFree);

            if (MathF.Abs(next.Tiles - last.Tiles) > LeastJump)
            {
                AddCorner(area, last, next, isLineFree);
            }

            edges.Add(next.ToEdge(area.Place));
            last = next;
        }
    }

    /// <summary>Between two lines, the edge jumps at the corner of a wall. This finds the lines just before and just after it.</summary>
    private void AddCorner(in HitArea area, Line before, Line after, Func<Vector2, Vector2, bool> isLineFree)
    {
        for (int time = 0; time < TimesToHalve; time++)
        {
            Line between = Measure(area, (before.Angle + after.Angle) / 2f, isLineFree);

            if (MathF.Abs(between.Tiles - before.Tiles) < MathF.Abs(between.Tiles - after.Tiles))
            {
                before = between;
            }
            else
            {
                after = between;
            }
        }

        edges.Add(before.ToEdge(area.Place));
        edges.Add(after.ToEdge(area.Place));
    }

    /// <summary>Finds how far the area reaches in one direction.</summary>
    private static Line Measure(in HitArea area, float angle, Func<Vector2, Vector2, bool> isLineFree)
    {
        (float sine, float cosine) = MathF.SinCos(angle);
        Vector2 direction = new(cosine, sine);

        if (isLineFree(area.Place, area.Place + (direction * area.Tiles)))
        {
            return new Line(angle, direction, area.Tiles);
        }

        float free = 0f;
        float blocked = area.Tiles;

        for (int time = 0; time < TimesToHalve; time++)
        {
            float half = (free + blocked) / 2f;

            if (isLineFree(area.Place, area.Place + (direction * half)))
            {
                free = half;
            }
            else
            {
                blocked = half;
            }
        }

        return new Line(angle, direction, free);
    }

    /// <summary>A line from the middle to the edge.</summary>
    private readonly record struct Line(float Angle, Vector2 Direction, float Tiles)
    {
        public AttackSignEdge ToEdge(Vector2 middle)
        {
            return new AttackSignEdge(middle, middle + (Direction * Tiles));
        }
    }
}
