// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Works with the outline of a building: a closed line from corner to corner, seen from above.</summary>
internal static class Outline
{
    /// <summary>
    /// Makes the corners run counterclockwise, whichever way they were given. Corners in the middle of a straight side are left out.
    /// </summary>
    public static IReadOnlyList<ExactPoint> Prepare(IEnumerable<OutlineCorner> corners)
    {
        List<ExactPoint> points = [.. corners.Select(corner => ExactPoint.From(new FlatVector(corner.X, corner.Z)))];

        for (int index = points.Count - 1; index >= 0 && points.Count >= 3; index--)
        {
            int current = index % points.Count;

            if (GetDoubleAreaAt(points, current) == 0)
            {
                points.RemoveAt(current);
            }
        }

        if (GetDoubleArea(points) < 0)
        {
            points.Reverse();
        }

        return points;
    }

    /// <summary>Whether two sides cross or touch each other, apart from neighbors, which share a corner.</summary>
    public static bool IsCrossingItself(IReadOnlyList<ExactPoint> corners)
    {
        for (int first = 0; first < corners.Count; first++)
        {
            for (int second = first + 2; second < corners.Count; second++)
            {
                bool areNeighbors = first == 0 && second == corners.Count - 1;

                if (!areNeighbors && AreCrossing(corners[first], corners[first + 1], corners[second], GetNext(corners, second)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>How far a place is from the area inside of the outline. In it, the distance is 0.</summary>
    public static double GetDistance(IReadOnlyList<ExactPoint> corners, FlatVector place)
    {
        double shortest = double.PositiveInfinity;
        bool isInside = false;

        for (int index = 0; index < corners.Count; index++)
        {
            FlatVector start = corners[index].ToFlat();
            FlatVector end = GetNext(corners, index).ToFlat();
            FlatVector along = end - start;
            double share = Math.Clamp(FlatVector.Dot(place - start, along) / FlatVector.Dot(along, along), 0.0, 1.0);
            shortest = Math.Min(shortest, (place - (start + (along * share))).Length);

            // A line from the place to the right crosses the outline an odd number of times when the place is inside.
            if (start.Z > place.Z != end.Z > place.Z && place.X < start.X + ((place.Z - start.Z) / along.Z * along.X))
            {
                isInside = !isInside;
            }
        }

        return isInside ? 0.0 : shortest;
    }

    /// <summary>Divides the area inside of the outline into triangles.</summary>
    /// <param name="corners">The corners counterclockwise. The outline does not cross itself.</param>
    public static IEnumerable<(ExactPoint First, ExactPoint Second, ExactPoint Third)> DivideIntoTriangles(
        IReadOnlyList<ExactPoint> corners)
    {
        List<ExactPoint> rest = [.. corners];

        // Every such outline has a corner that can be cut off, so this ends when only one triangle is left.
        while (rest.Count > 3)
        {
            int corner = Enumerable.Range(0, rest.Count).First(index => CanBeCutOff(rest, index));
            yield return (GetBefore(rest, corner), rest[corner], GetNext(rest, corner));
            rest.RemoveAt(corner);
        }

        if (GetDoubleArea(rest) > 0)
        {
            yield return (rest[0], rest[1], rest[2]);
        }
    }

    /// <summary>Whether the triangle at a corner is inside of the outline, with no other corner in it.</summary>
    private static bool CanBeCutOff(List<ExactPoint> corners, int index)
    {
        (ExactPoint before, ExactPoint corner, ExactPoint next) = (GetBefore(corners, index), corners[index], GetNext(corners, index));
        return ExactPoint.GetDoubleArea(before, corner, next) > 0
            && !corners.Any(other => other != before && other != corner && other != next
                && ExactPoint.GetDoubleArea(before, corner, other) >= 0
                && ExactPoint.GetDoubleArea(corner, next, other) >= 0
                && ExactPoint.GetDoubleArea(next, before, other) >= 0);
    }

    private static bool AreCrossing(ExactPoint start, ExactPoint end, ExactPoint otherStart, ExactPoint otherEnd)
    {
        bool isDivided = AreOnTwoSides(start, end, otherStart, otherEnd) && AreOnTwoSides(otherStart, otherEnd, start, end);
        return isDivided && AreRangesTouching(start.X, end.X, otherStart.X, otherEnd.X)
            && AreRangesTouching(start.Y, end.Y, otherStart.Y, otherEnd.Y);
    }

    private static bool AreOnTwoSides(ExactPoint start, ExactPoint end, ExactPoint first, ExactPoint second)
    {
        int firstSide = Math.Sign(ExactPoint.GetDoubleArea(start, end, first));
        int secondSide = Math.Sign(ExactPoint.GetDoubleArea(start, end, second));
        return firstSide * secondSide <= 0;
    }

    private static bool AreRangesTouching(int start, int end, int otherStart, int otherEnd)
    {
        return Math.Max(Math.Min(start, end), Math.Min(otherStart, otherEnd))
            <= Math.Min(Math.Max(start, end), Math.Max(otherStart, otherEnd));
    }

    private static long GetDoubleArea(List<ExactPoint> corners)
    {
        return corners.Select((corner, index) => ExactPoint.GetDoubleArea(corners[0], corner, GetNext(corners, index))).Sum();
    }

    private static long GetDoubleAreaAt(List<ExactPoint> corners, int index)
    {
        return ExactPoint.GetDoubleArea(GetBefore(corners, index), corners[index], GetNext(corners, index));
    }

    private static ExactPoint GetBefore(List<ExactPoint> corners, int index)
    {
        return corners[(index + corners.Count - 1) % corners.Count];
    }

    private static ExactPoint GetNext(IReadOnlyList<ExactPoint> corners, int index)
    {
        return corners[(index + 1) % corners.Count];
    }
}
