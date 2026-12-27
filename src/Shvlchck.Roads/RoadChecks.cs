// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>Finds the mistakes in the plan of a road that would make it impossible to build or to drive.</summary>
/// <remarks>It finds as many as it can at once. Some can only be found when others are corrected.</remarks>
internal sealed class RoadChecks
{
    /// <summary>The land has no more fields than this, so that a mistyped place cannot use up all memory.</summary>
    private const int MostFields = 60000;

    /// <summary>A corner may turn by less than this, in radians. It is a little less than turning back.</summary>
    private const double LargestTurn = 3.0;

    /// <summary>Two points must be at least this far apart, in meters.</summary>
    private const double LeastWay = 1.0;

    private readonly RoadPlan plan;
    private readonly RoadBuildSettings settings;
    private readonly IReadOnlyCollection<string>? surfaceNames;
    private readonly List<string> mistakes = [];

    private RoadChecks(RoadPlan plan, RoadBuildSettings settings, IReadOnlyCollection<string>? surfaceNames)
    {
        this.plan = plan;
        this.settings = settings;
        this.surfaceNames = surfaceNames;
    }

    /// <summary>Finds the mistakes in a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="settings">How the road is going to be built.</param>
    /// <param name="surfaceNames">The names of the surfaces that there are, or null to leave them unchecked.</param>
    /// <returns>A sentence or two for each mistake, which say what to change. The list is empty when there is none.</returns>
    public static IReadOnlyList<string> FindMistakes(
        RoadPlan plan, RoadBuildSettings settings, IReadOnlyCollection<string>? surfaceNames)
    {
        RoadChecks checks = new(plan, settings, surfaceNames);
        checks.CheckAll();
        return checks.mistakes;
    }

    /// <summary>Says which point is meant, by its number and its name.</summary>
    public static string Describe(RoadPlan plan, int index)
    {
        int number = index % plan.Points.Count;
        string? name = plan.Points[number].Name;
        return name is null ? string.Create(CultureInfo.InvariantCulture, $"point {number + 1}") : $"point '{name}'";
    }

    private void CheckAll()
    {
        CheckSurfaces();

        if (plan.Points.Count < 3)
        {
            mistakes.Add("A road needs at least 3 points.");
            return;
        }

        CheckNames();
        CheckStretches();

        if (!CheckWays() || !CheckCorners())
        {
            return;
        }

        RoadLine line = new(plan.Points, settings.PieceLength);
        LandRectangle rectangle = LandRectangle.Around(line, settings.LandMargin, settings.FieldSize);

        if ((long)rectangle.Columns * rectangle.Rows > MostFields)
        {
            mistakes.Add(Format(
                $"The land would have {(long)rectangle.Columns * rectangle.Rows} fields, and at most {MostFields} are allowed. Move the points closer together."));
            return;
        }

        CheckSlopes(line);
        CheckDistances(line);
        CheckBuildings(line);
    }

    private void CheckSurfaces()
    {
        if (surfaceNames is null)
        {
            return;
        }

        IEnumerable<string?> names =
        [
            plan.Surface, plan.EdgeSurface, plan.GroundSurface, .. (plan.Stretches ?? []).Select(stretch => stretch.Surface),
            .. (plan.Buildings ?? []).Select(building => building.Surface),
        ];

        foreach (string? name in names.Distinct())
        {
            if (name is not null && !surfaceNames.Contains(name))
            {
                mistakes.Add($"There is no surface with the name '{name}'. There are: {string.Join(", ", surfaceNames)}.");
            }
        }
    }

    private void CheckNames()
    {
        foreach (IGrouping<string?, RoadPoint> group in plan.Points.GroupBy(point => point.Name))
        {
            if (group.Key is not null && group.Count() > 1)
            {
                mistakes.Add($"More than one point has the name '{group.Key}'. Give each one a name of its own.");
            }
        }
    }

    private void CheckStretches()
    {
        foreach (RoadStretch stretch in plan.Stretches ?? [])
        {
            foreach (string name in new[] { stretch.From, stretch.To }.Distinct())
            {
                if (plan.Points.All(point => point.Name != name))
                {
                    mistakes.Add($"The stretch from '{stretch.From}' to '{stretch.To}' needs a point with the name '{name}', and there is none.");
                }
            }

            if (stretch.From == stretch.To)
            {
                mistakes.Add($"The stretch from '{stretch.From}' ends at the same point. For a whole round, use two stretches.");
            }
        }
    }

    private bool CheckWays()
    {
        int mistakesBefore = mistakes.Count;

        for (int index = 0; index < plan.Points.Count; index++)
        {
            if (GetWay(index).Length < LeastWay)
            {
                mistakes.Add($"{Capitalize(Describe(plan, index))} and {Describe(plan, index + 1)} are at the same place. Remove one of them.");
            }
        }

        return mistakes.Count == mistakesBefore;
    }

    /// <summary>Checks each corner by itself, and whether it leaves enough room for the next one.</summary>
    private bool CheckCorners()
    {
        int mistakesBefore = mistakes.Count;
        RoadCorner[] corners = RoadLine.CreateCorners(plan.Points);

        for (int index = 0; index < corners.Length; index++)
        {
            if (Math.Abs(corners[index].Turn) > LargestTurn)
            {
                mistakes.Add($"The road turns back at {Describe(plan, index)}. Use two points for a hairpin, one for each half of it.");
                continue;
            }

            CheckRadius(index, corners[index]);
            RoadCorner next = corners[(index + 1) % corners.Length];
            double way = GetWay(index).Length;
            double needed = corners[index].Reach + next.Reach;

            // Two corners that share a way half and half fit exactly, apart from the rounding.
            if (needed > way * 1.000001 && Math.Abs(next.Turn) <= LargestTurn)
            {
                mistakes.Add(Format(
                    $"The corners at {Describe(plan, index)} and {Describe(plan, index + 1)} do not fit between them: they need {needed:0.0} m, and the points are {way:0.0} m apart. Make a radius smaller, or move the points apart."));
            }
        }

        return mistakes.Count == mistakesBefore;
    }

    private void CheckRadius(int index, RoadCorner corner)
    {
        float width = plan.Points[index].Width;
        double leastRadius = (width / 2.0) + settings.EdgeWidth + settings.LeastInnerRadius;

        if (corner.Radius < leastRadius)
        {
            mistakes.Add(Format(
                $"The corner at {Describe(plan, index)} is too tight for a road that is {width:0.#} m wide: its radius is {corner.Radius:0.0} m, and it must be at least {leastRadius:0.0} m. Make the radius larger, move its neighbors away, or make the road narrower."));
        }
    }

    private void CheckSlopes(RoadLine line)
    {
        Dictionary<int, float> steepest = [];

        for (int index = 0; index < line.Places.Count; index++)
        {
            RoadPlace place = line.Places[index];
            RoadPlace next = line.Places[(index + 1) % line.Places.Count];
            float slope = MathF.Abs(next.Middle.Y - place.Middle.Y) / line.PieceLength;
            int point = GetPointBefore(line, place.Distance);
            steepest[point] = MathF.Max(steepest.GetValueOrDefault(point), slope);
        }

        foreach ((int point, float slope) in steepest.Where(entry => entry.Value > settings.SteepestSlope).OrderBy(entry => entry.Key))
        {
            mistakes.Add(Format(
                $"The road between {Describe(plan, point)} and {Describe(plan, point + 1)} is too steep: it rises or falls by {slope:0.00} m for each meter, and {settings.SteepestSlope:0.00} m is the most. Make the heights more alike, or move the points apart."));
        }
    }

    /// <summary>Finds places where two parts of the road are on top of each other, or too close together.</summary>
    private void CheckDistances(RoadLine line)
    {
        // For each two points of the plan, the closest places after them.
        Dictionary<(int First, int Second), (float Distance, float Least, RoadPlace Place)> closest = [];

        for (int first = 0; first < line.Places.Count; first++)
        {
            for (int second = first + 1; second < line.Places.Count; second++)
            {
                (RoadPlace place, RoadPlace other) = (line.Places[first], line.Places[second]);
                float halves = place.HalfWidth + other.HalfWidth + (settings.EdgeWidth * 2f);
                float least = halves + settings.LeastGap;
                float distance = GetFlatDistance(place.Middle, other.Middle);

                if (distance >= least || IsSamePart(line, place, other, least))
                {
                    continue;
                }

                (int, int) points = (GetPointBefore(line, place.Distance), GetPointBefore(line, other.Distance));

                if (!closest.TryGetValue(points, out var known) || distance < known.Distance)
                {
                    closest[points] = (distance, halves, place);
                }
            }
        }

        foreach (((int first, int second), (float distance, float halves, RoadPlace place)) in closest.OrderBy(entry => entry.Key))
        {
            string problem = distance < halves ? "crosses or touches" : "comes too close to";
            mistakes.Add(Format(
                $"The road after {Describe(plan, first)} {problem} the road after {Describe(plan, second)}, near x {place.Middle.X:0} and z {place.Middle.Z:0}. Their middle lines must be {halves + settings.LeastGap:0.0} m apart there, and are {distance:0.0} m apart. Move the points away from each other."));
        }
    }

    /// <summary>
    /// Whether two places are close because they follow each other along the road. On a half circle that is just wide enough, the
    /// way from one end to the other is half of pi times as long as the straight line between them.
    /// </summary>
    private static bool IsSamePart(RoadLine line, in RoadPlace place, in RoadPlace other, float least)
    {
        float way = MathF.Min(line.GetWayAhead(place.Distance, other.Distance), line.GetWayAhead(other.Distance, place.Distance));
        return way < least * MathF.PI / 2f;
    }

    /// <summary>The distance seen from above. A bridge over the road is not possible, however high it is.</summary>
    private static float GetFlatDistance(Vector3 first, Vector3 second)
    {
        return new Vector2(first.X - second.X, first.Z - second.Z).Length();
    }

    private void CheckBuildings(RoadLine line)
    {
        IReadOnlyList<RoadBuilding> buildings = plan.Buildings ?? [];

        for (int index = 0; index < buildings.Count; index++)
        {
            string name = Format($"Building {index + 1}");
            IReadOnlyList<ExactPoint> corners = Outline.Prepare(buildings[index].Outline);

            if (corners.Count < 3)
            {
                mistakes.Add($"{name} needs at least 3 corners that are not on one line.");
                continue;
            }

            if (Outline.IsCrossingItself(corners))
            {
                mistakes.Add($"The outline of {name.ToLowerInvariant()} crosses itself. Put its corners in order around it.");
                continue;
            }

            RoadPlace nearest = line.Places.MinBy(place => GetRoomBeside(place, corners));
            double room = GetRoomBeside(nearest, corners);

            if (room < settings.WallThickness)
            {
                string point = Describe(plan, GetPointBefore(line, nearest.Distance));
                mistakes.Add(Format(
                    $"{name} stands on the road after {point}, near x {nearest.Middle.X:0} and z {nearest.Middle.Z:0}. Move it {settings.WallThickness - room:0.0} m away from the road."));
            }
        }
    }

    private double GetRoomBeside(in RoadPlace place, IReadOnlyList<ExactPoint> corners)
    {
        double distance = Outline.GetDistance(corners, new FlatVector(place.Middle.X, place.Middle.Z));
        return distance - place.HalfWidth - settings.EdgeWidth;
    }

    /// <summary>The number of the last point before a place on the road.</summary>
    private static int GetPointBefore(RoadLine line, float distance)
    {
        int point = line.PointDistances.Count - 1;

        for (int index = 0; index < line.PointDistances.Count && line.PointDistances[index] <= distance; index++)
        {
            point = index;
        }

        return point;
    }

    private FlatVector GetWay(int index)
    {
        return RoadLine.GetFlatPlace(plan.Points, index + 1) - RoadLine.GetFlatPlace(plan.Points, index);
    }

    private static string Capitalize(string text)
    {
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    private static string Format(FormattableString text)
    {
        return text.ToString(CultureInfo.InvariantCulture);
    }
}
