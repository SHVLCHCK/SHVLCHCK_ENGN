// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>A river that follows a line of points. It says where the water is and how it flows, and makes the mesh to draw it.</summary>
/// <remarks>
/// The water is faster in the middle and in narrow places, and goes around rocks. Draw it with a <see cref="Water"/> that has the mesh from
/// <see cref="CreateSurface"/> and this river as its <see cref="Water.River"/>. It does not make the banks or the painted water of a
/// waterfall. Only <see cref="Speed"/> can change after a river is made.
/// </remarks>
public sealed class River
{
    /// <summary>How many places there are on the line for each width of the river, to find the water at a place.</summary>
    private const float StationsPerWidth = 6f;
    private const int MostStations = 20000;

    /// <summary>At its bank the river still has this part of its usual speed, so that nothing that floats stays there forever.</summary>
    private const float SpeedAtBank = 0.3f;

    /// <summary>Just before a fall, the water is so many times faster than before.</summary>
    private const float FasterAtFall = 0.7f;

    /// <summary>How much steeper than this a river must be to get white by itself.</summary>
    private const float SteepForFoam = 0.03f;

    private readonly RiverRock[] rocks;
    private readonly Station[] stations;

    /// <param name="points">At least two points. The river is a smooth line through them.</param>
    /// <param name="rocks">The rocks in it.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when there are too few points, when one of the numbers is not possible, or when the water would have to flow upward.
    /// </exception>
    public River(ReadOnlySpan<RiverPoint> points, ReadOnlySpan<RiverRock> rocks = default)
    {
        Check(points);

        foreach (ref readonly RiverRock rock in rocks)
        {
            NumberCheck.ThrowIfNotFinite(rock.Place, nameof(RiverRock.Place));
            NumberCheck.ThrowIfNotAboveZero(rock.Radius, nameof(RiverRock.Radius));
        }

        this.rocks = rocks.ToArray();
        stations = CreateStations(points);
        Length = stations[^1].Distance;
        UsualWidth = FindUsualWidth();
        Area = FindArea();
    }

    /// <summary>Gets how long the river is, along its middle.</summary>
    public float Length { get; }

    /// <summary>Gets or sets how fast the water is where the river has its usual width, in units each second.</summary>
    /// <remarks>A quiet river has about 0.5 and rapids 3, when a unit is a meter.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Speed
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Speed));
            field = value;
        }
    } = 1f;

    /// <summary>Where the river is in the world. Its height is the one of its end, where a mirror is right.</summary>
    internal LevelArea Area { get; }

    private float UsualWidth { get; }

    /// <summary>Makes the mesh of the surface, with how the water flows in it.</summary>
    /// <param name="cellSize">How wide its triangles are at most. Rocks need some that are smaller than they are.</param>
    /// <returns>The shape. Its places are places in the world, so draw it without a <see cref="Water.Position"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    /// <exception cref="ArgumentException">Thrown when the mesh would have millions of corners.</exception>
    public MeshData CreateSurface(float cellSize = 0.25f)
    {
        NumberCheck.ThrowIfNotAboveZero(cellSize, nameof(cellSize));
        const int MostCorners = 4000000;
        int columns = Math.Max(2, (int)MathF.Ceiling(stations.Max(station => station.HalfWidth) * 2f / cellSize)) + 1;
        float rowsNeeded = (Length / cellSize) + stations.Length;

        if ((double)rowsNeeded * columns > MostCorners)
        {
            throw new ArgumentException(
                FormattableString.Invariant($"Cells of {cellSize} would give this river more than {MostCorners} corners. Choose larger ones."), nameof(cellSize));
        }

        List<MeshVertex> vertices = [];
        List<int> corners = [];

        for (int index = 0; index + 1 < stations.Length; index++)
        {
            if (stations[index + 1].IsBelowFall)
            {
                continue;
            }

            bool isFirst = index == 0 || stations[index].IsBelowFall;

            if (isFirst)
            {
                AddRow(vertices, stations[index], columns);
            }

            int rows = Math.Max(1, (int)MathF.Ceiling((stations[index + 1].Distance - stations[index].Distance) / cellSize));

            for (int row = 1; row <= rows; row++)
            {
                AddRow(vertices, Station.Blend(stations[index], stations[index + 1], (float)row / rows), columns);
                AddTriangles(corners, vertices.Count, columns);
            }
        }

        return new MeshData([.. vertices], [.. corners]);
    }

    /// <summary>Finds how high the water is at a place, which way it leans, and how fast it flows there.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <returns>The water, or null when the place is not in the river. Inside of a rock there is water, but it stands still.</returns>
    public WaterPoint? FindPoint(Vector2 place)
    {
        if (!Area.IsAboveOrBelow(new Vector3(place.X, 0f, place.Y)) || FindNearest(place) is not (Station station, float aside))
        {
            return null;
        }

        Vector2 flow = FindFlow(station, aside, place) * Speed;
        float rise = -station.Descent;
        return new WaterPoint(station.Height, station.Direction * rise, new Vector3(flow.X, Vector2.Dot(flow, station.Direction) * rise, flow.Y));
    }

    /// <summary>Whether there is water at an X and Z, and no rock.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    public bool IsWater(Vector2 place)
    {
        foreach (ref readonly RiverRock rock in rocks.AsSpan())
        {
            if (Vector2.DistanceSquared(rock.Place, place) < rock.Radius * rock.Radius)
            {
                return false;
            }
        }

        return FindPoint(place) is not null;
    }

    /// <summary>Gives a place in the middle of the river, such as to build its banks.</summary>
    /// <param name="distance">How far it is from the beginning, from 0 to <see cref="Length"/>. At a waterfall, it is the place above it.</param>
    /// <returns>The place.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside of the river.</exception>
    public RiverPlace GetPlace(float distance)
    {
        NumberCheck.ThrowIfOutside(distance, 0f, Length, nameof(distance));
        int next = 1;

        while (next < stations.Length - 1 && stations[next].Distance < distance)
        {
            next++;
        }

        float way = stations[next].Distance - stations[next - 1].Distance;
        Station station = Station.Blend(stations[next - 1], stations[next], way > 0f ? (distance - stations[next - 1].Distance) / way : 0f);
        return new RiverPlace(new Vector3(station.Middle.X, station.Height, station.Middle.Y), station.Direction, station.HalfWidth * 2f);
    }

    private static void Check(ReadOnlySpan<RiverPoint> points)
    {
        if (points.Length < 2)
        {
            throw new ArgumentException("A river needs at least two points.", nameof(points));
        }

        for (int index = 0; index < points.Length; index++)
        {
            NumberCheck.ThrowIfNotFinite(points[index].Position, nameof(RiverPoint.Position));
            NumberCheck.ThrowIfNotAboveZero(points[index].Width, nameof(RiverPoint.Width));
            NumberCheck.ThrowIfBelowZero(points[index].Fall, nameof(RiverPoint.Fall));

            if (index == 0)
            {
                continue;
            }

            Vector3 way = points[index].Position - points[index - 1].Position;

            if (new Vector2(way.X, way.Z).LengthSquared() < 0.000001f)
            {
                throw new ArgumentException($"The points {index - 1} and {index} of the river are at the same place.", nameof(points));
            }

            if (way.Y + points[index - 1].Fall > 0.0001f)
            {
                throw new ArgumentException(
                    $"The river would flow upward from point {index - 1} to point {index}. Lower the Y of the second one, also by the 'Fall' of the first.",
                    nameof(points));
            }
        }
    }

    /// <summary>Puts many places on a smooth line through the points. There are two at a waterfall, one above and one below it.</summary>
    private static Station[] CreateStations(ReadOnlySpan<RiverPoint> points)
    {
        List<Station> result = [];
        float distance = 0f;

        for (int index = 0; index + 1 < points.Length; index++)
        {
            RiverPoint from = points[index];
            RiverPoint to = points[index + 1];
            Vector2 start = ToGround(from.Position);
            Vector2 end = ToGround(to.Position);
            Vector2 leaving = FindDirection(points, index) * Vector2.Distance(start, end);
            Vector2 arriving = FindDirection(points, index + 1) * Vector2.Distance(start, end);
            float upper = from.Position.Y - from.Fall;
            int steps = Math.Clamp(
                (int)MathF.Ceiling(Vector2.Distance(start, end) / MathF.Min(from.Width, to.Width) * StationsPerWidth), 4, MostStations / points.Length);

            for (int step = index == 0 || from.Fall > 0f ? 0 : 1; step <= steps; step++)
            {
                float share = (float)step / steps;
                Vector2 middle = Bend(start, leaving, end, arriving, share);
                distance += step == 0 ? 0f : Vector2.Distance(middle, result[^1].Middle);
                result.Add(new Station
                {
                    Middle = middle,
                    Direction = Vector2.Normalize(BendDirection(start, leaving, end, arriving, share)),
                    Height = float.Lerp(upper, to.Position.Y, share),
                    HalfWidth = float.Lerp(from.Width, to.Width, share * share * (3f - (2f * share))) / 2f,
                    Distance = distance,
                    IsBelowFall = step == 0 && index > 0,
                });
            }
        }

        return FinishStations([.. result]);
    }

    /// <summary>Works out what depends on the places before and after each one.</summary>
    private static Station[] FinishStations(Station[] result)
    {
        for (int index = 0; index < result.Length; index++)
        {
            bool isAtEnd = index + 1 == result.Length || result[index + 1].IsBelowFall;
            int from = isAtEnd ? index - 1 : index;
            result[index].Descent = (result[from].Height - result[from + 1].Height) / MathF.Max(result[from + 1].Distance - result[from].Distance, 0.0001f);
            result[index].SinceFall = float.PositiveInfinity;
            result[index].UntilFall = float.PositiveInfinity;

            foreach (ref readonly Station other in result.AsSpan())
            {
                if (!other.IsBelowFall)
                {
                    continue;
                }

                float way = result[index].Distance - other.Distance;
                bool isBelow = way > 0f || result[index].IsBelowFall;
                ref float nearest = ref isBelow ? ref result[index].SinceFall : ref result[index].UntilFall;
                nearest = MathF.Min(nearest, MathF.Abs(way) / other.HalfWidth);
            }
        }

        return result;
    }

    private static Vector2 FindDirection(ReadOnlySpan<RiverPoint> points, int index)
    {
        Vector2 before = ToGround(points[Math.Max(index - 1, 0)].Position);
        Vector2 after = ToGround(points[Math.Min(index + 1, points.Length - 1)].Position);
        Vector2 way = after - before;
        return way.LengthSquared() > 0f ? Vector2.Normalize(way) : Vector2.UnitX;
    }

    /// <summary>A curve that leaves the start and reaches the end in given directions.</summary>
    private static Vector2 Bend(Vector2 start, Vector2 leaving, Vector2 end, Vector2 arriving, float share)
    {
        float square = share * share;
        float cube = square * share;
        return (start * ((2f * cube) - (3f * square) + 1f)) + (leaving * (cube - (2f * square) + share))
            + (end * ((3f * square) - (2f * cube))) + (arriving * (cube - square));
    }

    private static Vector2 BendDirection(Vector2 start, Vector2 leaving, Vector2 end, Vector2 arriving, float share)
    {
        float square = share * share;
        return ((start - end) * (6f * (square - share))) + (leaving * ((3f * square) - (4f * share) + 1f)) + (arriving * ((3f * square) - (2f * share)));
    }

    private static Vector2 ToGround(Vector3 position)
    {
        return new Vector2(position.X, position.Z);
    }

    private static void AddTriangles(List<int> corners, int count, int columns)
    {
        int row = count - columns;
        int before = row - columns;

        for (int column = 0; column + 1 < columns; column++)
        {
            corners.AddRange([before + column, row + column + 1, row + column, before + column, before + column + 1, row + column + 1]);
        }
    }

    private void AddRow(List<MeshVertex> vertices, in Station station, int columns)
    {
        for (int column = 0; column < columns; column++)
        {
            float aside = ((2f * column / (columns - 1)) - 1f) * station.HalfWidth;
            Vector2 place = station.Middle + (station.Aside * aside);
            Vector2 flow = FindFlow(station, aside, place);
            float foam = FindFoam(station, aside, place);
            vertices.Add(new MeshVertex(new Vector3(place.X, station.Height, place.Y), flow, new Color(foam, 0f, 0f))
            {
                Normal = Vector3.Normalize(new Vector3(station.Direction.X * station.Descent, 1f, station.Direction.Y * station.Descent)),
            });
        }
    }

    /// <summary>Finds the place on the middle that is nearest, and how far to its side a place is. It gives null for one beside the river.</summary>
    private (Station Station, float Aside)? FindNearest(Vector2 place)
    {
        float nearest = float.PositiveInfinity;
        int found = -1;
        float foundShare = 0f;

        for (int index = 0; index + 1 < stations.Length; index++)
        {
            if (stations[index + 1].IsBelowFall)
            {
                continue;
            }

            Vector2 way = stations[index + 1].Middle - stations[index].Middle;
            float share = Math.Clamp(Vector2.Dot(place - stations[index].Middle, way) / MathF.Max(way.LengthSquared(), 0.000001f), 0f, 1f);
            float distance = Vector2.DistanceSquared(place, stations[index].Middle + (way * share));

            // At a waterfall, two places are equally near. The one below it is where something lands.
            if (distance <= nearest)
            {
                nearest = distance;
                found = index;
                foundShare = share;
            }
        }

        Station station = Station.Blend(stations[found], stations[found + 1], foundShare);
        Vector2 toPlace = place - station.Middle;
        bool isBeyondEnd = MathF.Abs(Vector2.Dot(toPlace, station.Direction)) > 0.01f + (station.HalfWidth * 0.1f);
        float aside = Vector2.Dot(toPlace, station.Aside);
        return isBeyondEnd || MathF.Abs(aside) > station.HalfWidth ? null : (station, aside);
    }

    /// <summary>Gives how fast the water flows for a <see cref="Speed"/> of 1.</summary>
    private Vector2 FindFlow(in Station station, float aside, Vector2 place)
    {
        float toBank = aside / station.HalfWidth;

        // The same water goes through each place, so it is faster where there is less room.
        float speed = UsualWidth / (station.HalfWidth * 2f) * (SpeedAtBank + ((1f - SpeedAtBank) * 1.5f * MathF.Max(1f - (toBank * toBank), 0f)));
        speed *= 1f + (FasterAtFall * MathF.Exp(-2f * station.UntilFall));
        Vector2 straight = station.Direction * speed;
        Vector2 flow = straight;
        float left = 1f;

        foreach (ref readonly RiverRock rock in rocks.AsSpan())
        {
            Vector2 away = place - rock.Place;
            float squaredDistance = away.LengthSquared();
            float squaredRadius = rock.Radius * rock.Radius;

            if (squaredDistance <= squaredRadius * 0.98f)
            {
                return Vector2.Zero;
            }

            // Water that goes around something round: it stops in front of it, and is twice as fast at its sides.
            flow += (straight - (away * (2f * Vector2.Dot(straight, away) / squaredDistance))) * (squaredRadius / squaredDistance);
            left *= 1f - (0.75f * FindWake(rock, station.Direction, away));
        }

        return flow * left;
    }

    /// <summary>Gives how much of the quiet water behind a rock a place has, from 0 to 1.</summary>
    private static float FindWake(in RiverRock rock, Vector2 direction, Vector2 away)
    {
        float behind = Vector2.Dot(away, direction) / rock.Radius;

        if (behind <= 0f)
        {
            return 0f;
        }

        float aside = ((away.X * direction.Y) - (away.Y * direction.X)) / rock.Radius / (0.85f + (0.12f * behind));
        return MathF.Exp(-(aside * aside) - (behind / 5f)) * MathF.Min(behind, 1f);
    }

    /// <summary>Gives how much foam there is, from 0 to 1: below falls, around rocks and where the river is steep.</summary>
    private float FindFoam(in Station station, float aside, Vector2 place)
    {
        float toBank = MathF.Abs(aside) / station.HalfWidth;
        float foam = MathF.Exp(-1.1f * station.SinceFall) * 1.15f;
        foam = MathF.Max(foam, 0.55f * MathF.Exp(-4f * station.UntilFall));
        foam = MathF.Max(foam, MathF.Min((station.Descent - SteepForFoam) * 5f, 0.75f));
        foam = MathF.Max(foam, 0.24f * MathF.Max((toBank - 0.85f) / 0.15f, 0f));

        foreach (ref readonly RiverRock rock in rocks.AsSpan())
        {
            Vector2 away = place - rock.Place;
            float distance = away.Length() / rock.Radius;
            float front = Vector2.Dot(away, station.Direction) / rock.Radius;
            foam = MathF.Max(foam, 0.95f * FindWake(rock, station.Direction, away));
            foam = MathF.Max(foam, (front < 0.4f ? 0.8f : 0.4f) * MathF.Exp(-5f * MathF.Max(distance - 1f, 0f)));
        }

        return Math.Clamp(foam, 0f, 1f);
    }

    private float FindUsualWidth()
    {
        float sum = 0f;

        foreach (ref readonly Station station in stations.AsSpan())
        {
            sum += station.HalfWidth * 2f;
        }

        return sum / stations.Length;
    }

    private LevelArea FindArea()
    {
        Vector2 low = new(float.PositiveInfinity);
        Vector2 high = new(float.NegativeInfinity);

        foreach (ref readonly Station station in stations.AsSpan())
        {
            low = Vector2.Min(low, station.Middle - new Vector2(station.HalfWidth));
            high = Vector2.Max(high, station.Middle + new Vector2(station.HalfWidth));
        }

        return new LevelArea(low, high, stations[^1].Height);
    }

    /// <summary>One place on the middle of the river.</summary>
    private struct Station
    {
        public Vector2 Middle;
        public Vector2 Direction;
        public float Height;
        public float HalfWidth;

        /// <summary>How far it is from the beginning.</summary>
        public float Distance;

        /// <summary>How much the water goes down on each unit.</summary>
        public float Descent;

        /// <summary>How far it is from the last fall and to the next one, in halves of its width.</summary>
        public float SinceFall;
        public float UntilFall;

        /// <summary>Whether the place before it is straight above it.</summary>
        public bool IsBelowFall;

        public readonly Vector2 Aside => new(-Direction.Y, Direction.X);

        public static Station Blend(in Station from, in Station to, float share)
        {
            return new Station
            {
                Middle = Vector2.Lerp(from.Middle, to.Middle, share),
                Direction = Vector2.Normalize(Vector2.Lerp(from.Direction, to.Direction, share)),
                Height = float.Lerp(from.Height, to.Height, share),
                HalfWidth = float.Lerp(from.HalfWidth, to.HalfWidth, share),
                Distance = float.Lerp(from.Distance, to.Distance, share),
                Descent = float.Lerp(from.Descent, to.Descent, share),
                SinceFall = LerpWithoutEnd(from.SinceFall, to.SinceFall, share),
                UntilFall = LerpWithoutEnd(from.UntilFall, to.UntilFall, share),
            };
        }

        private static float LerpWithoutEnd(float from, float to, float share)
        {
            return float.IsInfinity(from) || float.IsInfinity(to) ? MathF.Min(from, to) : float.Lerp(from, to, share);
        }
    }
}
