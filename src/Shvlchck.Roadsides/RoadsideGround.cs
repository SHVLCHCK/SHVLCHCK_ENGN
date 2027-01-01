// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>Says whether something has room at a place, and remembers what stands there already.</summary>
internal sealed class RoadsideGround
{
    /// <summary>What is lower than this never hides the road.</summary>
    private const float LeastHidingHeight = 1.1f;

    /// <summary>What is narrower than this needs no place of its own, such as a blade of grass.</summary>
    private const float LeastOwnWidth = 1f;

    /// <summary>How close two things may be, where 1 means that they just touch. The crowns of two trees grow into each other.</summary>
    private const float LeastCloseness = 0.7f;

    private readonly Land land;
    private readonly float leastSolidGap;
    private readonly TrianglesFromAbove fields;
    private readonly TrianglesFromAbove walls;
    private readonly DriverViews views;
    private readonly List<(Vector2 Place, float Radius)> taken = [];

    public RoadsideGround(Land land, float leastSolidGap)
    {
        this.land = land;
        this.leastSolidGap = leastSolidGap;
        fields = new TrianglesFromAbove(land.Fields);
        walls = new TrianglesFromAbove(land.Walls);
        views = new DriverViews(land.Line);
    }

    /// <summary>How far a place is from the outer side of the road's edge. Below 0, it is on the road.</summary>
    public float GetWayFromRoad(Vector2 place)
    {
        RoadPlace nearest = land.Line.FindNearest(new Vector3(place.X, 0f, place.Y)).Place;
        return Vector2.Distance(place, new Vector2(nearest.Center.X, nearest.Center.Z)) - nearest.HalfWidth - land.Strip.EdgeWidth;
    }

    /// <summary>A place beside the road, at a distance from the outer side of its edge.</summary>
    /// <param name="place">The place on the road.</param>
    /// <param name="side">1 for the right side, and -1 for the left one.</param>
    /// <param name="distance">How far it is from the edge.</param>
    public Vector2 GetPlaceBeside(in RoadPlace place, float side, float distance)
    {
        Vector3 beside = place.Center + (place.ToRight * side * (place.HalfWidth + land.Strip.EdgeWidth + distance));
        return new Vector2(beside.X, beside.Z);
    }

    /// <summary>Takes a place for a thing, and gives the height of the ground there. Without room, it gives null and takes nothing.</summary>
    /// <param name="place">The place. X goes to the right, and Y is the Z of the world.</param>
    /// <param name="width">How wide the thing is.</param>
    /// <param name="height">How high it is.</param>
    /// <param name="isSolid">Whether it stops a car.</param>
    public float? TryTake(Vector2 place, float width, float height, bool isSolid)
    {
        float radius = width / 2f;
        bool needsOwnPlace = width >= LeastOwnWidth;
        float leastWay = isSolid ? MathF.Max(radius, leastSolidGap) : radius;

        if (GetWayFromRoad(place) < leastWay
            || (needsOwnPlace && !IsFree(place, radius))
            || !IsOnFields(place, radius)
            || fields.FindHeight(place) is not float ground
            || (height > LeastHidingHeight && views.IsHiddenBy(new Vector3(place.X, ground, place.Y), radius, height)))
        {
            return null;
        }

        if (needsOwnPlace)
        {
            taken.Add((place, radius));
        }

        return ground;
    }

    private bool IsFree(Vector2 place, float radius)
    {
        return taken.TrueForAll(other => Vector2.Distance(place, other.Place) >= (radius + other.Radius) * LeastCloseness);
    }

    /// <summary>Whether there is ground and no wall or building in the middle and at eight places around it.</summary>
    private bool IsOnFields(Vector2 place, float radius)
    {
        const int Around = 8;

        for (int number = 0; number <= Around; number++)
        {
            (float sine, float cosine) = MathF.SinCos(MathF.Tau * number / Around);
            Vector2 look = place + (number == Around ? Vector2.Zero : new Vector2(cosine, sine) * radius);

            if (fields.FindHeight(look) is null || walls.FindHeight(look) is not null)
            {
                return false;
            }
        }

        return true;
    }
}
