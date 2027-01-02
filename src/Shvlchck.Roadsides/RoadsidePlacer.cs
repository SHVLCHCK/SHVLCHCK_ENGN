// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>Goes through a plan and finds a place for each thing. What comes first gets the better places.</summary>
internal sealed class RoadsidePlacer
{
    /// <summary>A driver looks at the signs of a corner from about this far away.</summary>
    private const float WayToSigns = 45f;

    private readonly RoadsidePlan plan;
    private readonly RoadPlan road;
    private readonly Land land;
    private readonly RoadsideGround ground;
    private readonly RandomNumbers random;
    private readonly List<StandingThing> things = [];

    public RoadsidePlacer(RoadsidePlan plan, RoadPlan road, Land land)
    {
        this.plan = plan;
        this.road = road;
        this.land = land;
        ground = new RoadsideGround(land, plan.LeastSolidGap);
        random = new RandomNumbers(plan.Seed);
    }

    public IReadOnlyList<StandingThing> Things => things;

    /// <summary>The single things that have no room where the plan wants them. Somebody chose these places, so they are a mistake.</summary>
    public List<SingleThing> WithoutRoom { get; } = [];

    public void PlaceAll()
    {
        foreach (SingleThing thing in plan.Things ?? [])
        {
            if (!TryPlace(thing.Kind, new Vector2(thing.X, thing.Z), float.DegreesToRadians(thing.Degrees ?? 0f), size: 1f))
            {
                WithoutRoom.Add(thing);
            }
        }

        if (plan.CornerSigns is CornerSigns signs)
        {
            PlaceCornerSigns(signs);
        }

        foreach (ThingRow row in plan.Rows ?? [])
        {
            PlaceRow(row);
        }

        foreach (ThingGroup group in plan.Groups ?? [])
        {
            PlaceGroup(group);
        }
    }

    private void PlaceCornerSigns(CornerSigns signs)
    {
        for (int index = 0; index < road.Points.Count; index++)
        {
            if (road.Points[index].Radius is float radius && radius <= signs.MostRadius)
            {
                PlaceSignsAt(land.Line.PointDistances[index], signs);
            }
        }
    }

    private void PlaceSignsAt(float corner, CornerSigns signs)
    {
        RoadPlace middle = land.Line.GetPlace(corner);
        bool goesLeft = Vector3.Dot(middle.ToRight, land.Line.GetPlace(corner + 5f).Center - middle.Center) < 0f;
        float firstPlace = corner - ((signs.Count - 1) * signs.Gap / 2f);

        for (int number = 0; number < signs.Count; number++)
        {
            RoadPlace place = land.Line.GetPlace(firstPlace + (number * signs.Gap));
            Vector2 beside = ground.GetPlaceBeside(place, side: goesLeft ? 1f : -1f, signs.Distance);
            Vector3 driver = land.Line.GetPlace(place.Distance - WayToSigns).Center;
            TryPlace(signs.Kind, beside, GetTurnToward(new Vector2(driver.X, driver.Z) - beside), size: 1f, goesLeft);
        }
    }

    private void PlaceRow(ThingRow row)
    {
        float start = row.From is null ? 0f : land.GetDistanceOf(row.From);
        float length = row.To is null ? land.Line.Length : land.Line.GetWayAhead(start, land.GetDistanceOf(row.To));
        int count = (int)(length / row.Gap);

        for (int number = 0; number < count; number++)
        {
            // Half a gap is left at both ends, so a row around the whole road closes evenly.
            RoadPlace place = land.Line.GetPlace(start + ((number + 0.5f) * length / count));
            string kind = row.Kinds[number % row.Kinds.Count];
            float turn = GetTurnToward(new Vector2(-place.Forward.X, -place.Forward.Z));

            foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                if (row.Side == RowSide.Both || row.Side == (side < 0f ? RowSide.Left : RowSide.Right))
                {
                    TryPlace(kind, ground.GetPlaceBeside(place, side, row.Distance), turn, GetRandomSize(kind));
                }
            }
        }
    }

    private void PlaceGroup(ThingGroup group)
    {
        Vector2 middle = default;

        for (int number = 0; number < group.Count; number++)
        {
            if (number % (group.Together ?? 1) == 0)
            {
                RoadPlace place = land.Line.GetPlace(random.NextFloat(0f, land.Line.Length));
                middle = ground.GetPlaceBeside(place, random.NextBool() ? 1f : -1f, random.NextFloat(group.Nearest, group.Farthest));
            }

            // All ways are equally likely, so most things are close to the middle of their group.
            (float sine, float cosine) = MathF.SinCos(random.NextFloat(0f, MathF.Tau));
            Vector2 beside = middle + (new Vector2(cosine, sine) * random.NextFloat(0f, group.Spread ?? 0f));
            string kind = random.Pick(group.Kinds);
            float turn = random.NextFloat(0f, MathF.Tau);
            float size = GetRandomSize(kind);

            // Beside one part of the road can be close to another one.
            if (ground.GetWayFromRoad(beside) >= group.Nearest)
            {
                TryPlace(kind, beside, turn, size);
            }
        }
    }

    private float GetRandomSize(string kind)
    {
        float variation = plan.Kinds[kind].SizeVariation ?? 0f;
        return 1f + random.NextFloat(-variation, variation);
    }

    private bool TryPlace(string name, Vector2 place, float turn, float size, bool isForLeftCorner = false)
    {
        ThingKind kind = plan.Kinds[name];

        if (ground.TryTake(place, kind.Width * size, kind.Height * size, kind.Solid is not null) is not float height)
        {
            return false;
        }

        things.Add(new StandingThing
        {
            Kind = name,
            Foot = new Vector3(place.X, height, place.Y),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn),
            Size = size,
            Width = kind.Width * size,
            Height = kind.Height * size,
            Depth = (kind.Depth ?? kind.Width) * size,
            IsForLeftCorner = isForLeftCorner,
        });
        return true;
    }

    /// <summary>The turn in radians with which the front of a thing looks in a direction.</summary>
    private static float GetTurnToward(Vector2 direction)
    {
        return MathF.Atan2(direction.X, direction.Y);
    }
}
