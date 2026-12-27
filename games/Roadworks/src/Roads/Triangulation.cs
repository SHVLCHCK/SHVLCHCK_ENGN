// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Covers a rectangle with triangles whose corners are at given points, without a hole and without an overlap.</summary>
/// <remarks>
/// It makes the triangles as even as the points allow: no other point is inside of the circle through the corners of a triangle.
/// Because of that, two points become the ends of an edge whenever nothing else is in the circle around the way between them.
/// That is how the borders of a road become edges, although this class knows nothing about roads.
/// </remarks>
internal sealed class Triangulation
{
    private readonly List<ExactPoint> points = [];

    /// <summary>
    /// The triangles, by their sides. A side goes from one point to another one, and its value is the third point, to its left. Each
    /// triangle is in here three times, once for each side. Its neighbor has the same side in the other direction.
    /// </summary>
    private readonly Dictionary<(int From, int To), int> thirdPoints = [];

    private (int From, int To) lastSide;

    /// <summary>Starts with the corners of the rectangle, which get the numbers 0 to 3.</summary>
    public Triangulation(ExactPoint lowest, ExactPoint highest)
    {
        points.Add(lowest);
        points.Add(new ExactPoint(highest.X, lowest.Y));
        points.Add(highest);
        points.Add(new ExactPoint(lowest.X, highest.Y));
        AddTriangle(0, 1, 2);
        AddTriangle(0, 2, 3);
    }

    public IReadOnlyList<ExactPoint> Points => points;

    /// <summary>All triangles, with their corners counterclockwise.</summary>
    /// <remarks>They are in order of their corners, so the same points always give the same list.</remarks>
    public IReadOnlyList<(int First, int Second, int Third)> GetTriangles()
    {
        return
        [
            .. thirdPoints.Where(side => side.Key.From < side.Key.To && side.Key.From < side.Value)
                .Select(side => (First: side.Key.From, Second: side.Key.To, Third: side.Value))
                .Order(),
        ];
    }

    public bool HasSide(int from, int to)
    {
        return thirdPoints.ContainsKey((from, to));
    }

    /// <summary>Adds a point inside of the rectangle or on its border, and returns its number.</summary>
    /// <returns>The number of the point. A point that is there already keeps its number.</returns>
    public int AddPoint(ExactPoint point)
    {
        (int first, int second, int third) = FindTriangleAt(point);

        foreach (int corner in new[] { first, second, third })
        {
            if (points[corner] == point)
            {
                return corner;
            }
        }

        int number = points.Count;
        points.Add(point);

        foreach ((int from, int to) in RemoveTrianglesAround(point, first, second, third))
        {
            // A point on the border of the rectangle is on the same line as that side, which it only divides.
            if (ExactPoint.GetDoubleArea(points[from], points[to], point) > 0)
            {
                AddTriangle(from, to, number);
            }
        }

        return number;
    }

    /// <summary>Removes all triangles on the left of some sides, up to the next of these sides in the other direction.</summary>
    /// <param name="sides">Sides that go all the way around the part to remove, with that part to their left.</param>
    public void RemovePart(IEnumerable<(int From, int To)> sides)
    {
        HashSet<(int From, int To)> border = [.. sides];
        Stack<(int From, int To)> open = new(border);

        while (open.TryPop(out (int From, int To) side))
        {
            if (!thirdPoints.TryGetValue(side, out int third))
            {
                continue;
            }

            RemoveTriangle(side.From, side.To, third);

            foreach ((int from, int to) in new[] { (side.To, third), (third, side.From) })
            {
                if (!border.Contains((from, to)))
                {
                    open.Push((to, from));
                }
            }
        }
    }

    /// <summary>Walks from triangle to triangle toward the point. The way is short when points are added next to each other.</summary>
    private (int First, int Second, int Third) FindTriangleAt(ExactPoint point)
    {
        (int from, int to) = lastSide;

        if (ExactPoint.GetDoubleArea(points[from], points[to], point) < 0)
        {
            (from, to) = (to, from);
        }

        while (true)
        {
            int third = thirdPoints[(from, to)];

            if (ExactPoint.GetDoubleArea(points[to], points[third], point) < 0)
            {
                from = third;
            }
            else if (ExactPoint.GetDoubleArea(points[third], points[from], point) < 0)
            {
                to = third;
            }
            else
            {
                return (from, to, third);
            }
        }
    }

    /// <summary>Removes every triangle whose circle the point is in, and returns the sides around the space that is left.</summary>
    private List<(int From, int To)> RemoveTrianglesAround(ExactPoint point, int first, int second, int third)
    {
        List<(int From, int To)> around = [];
        Stack<(int From, int To)> open = new([(first, second), (second, third), (third, first)]);
        RemoveTriangle(first, second, third);

        while (open.TryPop(out (int From, int To) side))
        {
            bool hasNeighbor = thirdPoints.TryGetValue((side.To, side.From), out int beyond);

            if (hasNeighbor && ExactPoint.IsInCircle(points[side.To], points[side.From], points[beyond], point))
            {
                RemoveTriangle(side.To, side.From, beyond);
                open.Push((side.From, beyond));
                open.Push((beyond, side.To));
            }
            else
            {
                around.Add(side);
            }
        }

        return around;
    }

    private void AddTriangle(int first, int second, int third)
    {
        thirdPoints.Add((first, second), third);
        thirdPoints.Add((second, third), first);
        thirdPoints.Add((third, first), second);
        lastSide = (third, first);
    }

    private void RemoveTriangle(int first, int second, int third)
    {
        thirdPoints.Remove((first, second));
        thirdPoints.Remove((second, third));
        thirdPoints.Remove((third, first));
    }
}
