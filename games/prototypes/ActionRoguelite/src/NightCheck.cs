// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.LevelPlans;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>
/// Goes through nights without playing them, and finds whatever could stop her: a way that leads nowhere, a sign that lies, or a heart in a wall.
/// It checks whether a night is right, not whether it is fun.
/// </summary>
/// <param name="tunnels">The rooms, and what makes the plans.</param>
/// <param name="fight">How large she is, and how far she reaches.</param>
internal sealed class NightCheck(Tunnels tunnels, FightFiles fight)
{
    /// <summary>In tiles: how far away from every way she has to begin, so that nobody goes on by mistake.</summary>
    private const float LeastFromWays = 3f;

    /// <summary>The same room is in thousands of nights, so what is wrong with it is only looked for once.</summary>
    private readonly Dictionary<(string Name, bool IsMirrored, int Ways), string[]> mistakesOfRooms = [];

    /// <summary>The rooms that were in one of the nights.</summary>
    public ISet<string> UsedRooms { get; } = new HashSet<string>();

    /// <summary>Finds all mistakes of a night. Each names the night, the place, the room and its file.</summary>
    /// <param name="number">The number of the night.</param>
    public IEnumerable<string> FindMistakes(int number)
    {
        LevelPlan plan = tunnels.MakePlan(number);

        foreach (LevelPlanMistake mistake in LevelPlanCheck.FindMistakes(plan, tunnels.File.Plan, tunnels.PlanRooms))
        {
            yield return Describe(plan, mistake.Place, mistake.Message);
        }

        foreach (LevelPlanPlace place in plan.Places)
        {
            UsedRooms.Add(place.Room);

            foreach (string mistake in FindMistakesOfRoom(place))
            {
                yield return Describe(plan, place, mistake);
            }
        }
    }

    private string[] FindMistakesOfRoom(LevelPlanPlace place)
    {
        (string, bool, int) key = (place.Room, place.IsMirrored, place.LeadsTo.Count);

        if (!mistakesOfRooms.TryGetValue(key, out string[]? mistakes))
        {
            mistakes = [.. FindMistakes(tunnels.GetRoom(place), place.LeadsTo.Count)];
            mistakesOfRooms.Add(key, mistakes);
        }

        return mistakes;
    }

    /// <summary>Finds what is wrong with a room.</summary>
    /// <param name="room">The room.</param>
    /// <param name="ways">How many ways lead on from it.</param>
    public IEnumerable<string> FindMistakes(Room room, int ways)
    {
        TileMap map = room.CreateMap();
        BoxSize box = fight.Heroine.Walk.Box;

        if (!IsFree(map, room.Start, box))
        {
            return [$"She begins in a wall or a pit, at {Write(room.Start)}."];
        }

        IReadOnlyList<RoomExit> exits = room.ChooseExits(ways);
        List<string> mistakes = [];

        if (exits.Count != ways)
        {
            mistakes.Add($"{ways} ways lead on, but only {exits.Count} of them have an exit.");
        }

        foreach (RoomExit exit in exits)
        {
            Room.SetOpen(map, exit, isOpen: true);
        }

        WayFinder fromStart = FindWays(map, room, box);
        AddMistakesOfWays(mistakes, room, exits, fromStart);
        AddMistakesOfPromises(mistakes, room, map, fromStart);
        AddMistakesOfHearts(mistakes, room, map, box, fromStart);
        return mistakes;
    }

    private static void AddMistakesOfWays(List<string> mistakes, Room room, IReadOnlyList<RoomExit> exits, WayFinder fromStart)
    {
        foreach (RoomExit exit in exits)
        {
            if (!CanReach(fromStart, exit.Threshold + new Vector2(-0.5f, 0.5f)) || !CanReach(fromStart, exit.Threshold + new Vector2(0.5f, 0.5f)))
            {
                mistakes.Add($"She cannot get to the way at {Write(exit.Threshold)}.");
            }

            if (Vector2.Distance(room.Start, exit.Threshold) < LeastFromWays)
            {
                mistakes.Add($"She begins less than {LeastFromWays} tiles away from the way at {Write(exit.Threshold)}.");
            }
        }
    }

    private void AddMistakesOfPromises(List<string> mistakes, Room room, TileMap map, WayFinder fromStart)
    {
        foreach (string promised in RoomKinds.GetPromise(room.File.Kind))
        {
            if (room.FindPlace(promised) is not Vector2 place)
            {
                mistakes.Add($"The sign promises '{room.File.Kind}', but there is no '{promised}'.");
            }
            else if (!ListTiles(map).Any(tile => Vector2.Distance(tile, place) <= fight.Fight.ReachesTiles && CanReach(fromStart, tile)))
            {
                mistakes.Add($"She cannot get to '{promised}' at {Write(place)}.");
            }
        }
    }

    /// <summary>Hearts may be behind a soft wall, and behind every soft wall there has to be one, or she would dig for nothing.</summary>
    private static void AddMistakesOfHearts(List<string> mistakes, Room room, TileMap map, BoxSize box, WayFinder fromStart)
    {
        TileMark[] softWalls = [.. room.SoftWalls];
        TileMap dug = map.Copy();

        foreach (TileMark wall in softWalls)
        {
            dug.SetShape(wall.Column, wall.Row, TileShape.Empty);
        }

        WayFinder afterDigging = FindWays(dug, room, box);

        foreach (Vector2 heart in room.Hearts)
        {
            if (!IsFree(map, heart, box))
            {
                mistakes.Add($"A heart lies in a wall, a pit or a soft wall, at {Write(heart)}.");
            }
            else if (!CanReach(afterDigging, heart))
            {
                mistakes.Add($"She cannot get to the heart at {Write(heart)}, also not through a soft wall.");
            }
        }

        if (softWalls.Length > 0 && room.Hearts.All(heart => CanReach(fromStart, heart)))
        {
            mistakes.Add("There is nothing behind the soft walls.");
        }
    }

    private static WayFinder FindWays(TileMap map, Room room, BoxSize box)
    {
        WayFinder ways = new(map, box);
        ways.SetGoal(room.Start);
        return ways;
    }

    private static bool CanReach(WayFinder fromStart, Vector2 place)
    {
        return fromStart.CountTilesLeft(place) != WayFinder.NoWay;
    }

    private static bool IsFree(TileMap map, Vector2 middle, BoxSize box)
    {
        Vector2 half = new Vector2(box.TilesWide, box.TilesHigh) / 2f;
        return new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) }
            .Select(corner => middle + (corner * half))
            .All(place => map.GetShape((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y)) == TileShape.Empty);
    }

    private static IEnumerable<Vector2> ListTiles(TileMap map)
    {
        return from row in Enumerable.Range(0, map.Rows)
               from column in Enumerable.Range(0, map.Columns)
               where map.GetShape(column, row) == TileShape.Empty
               select new Vector2(column + 0.5f, row + 0.5f);
    }

    private static string Describe(LevelPlan plan, LevelPlanPlace? place, string message)
    {
        return place is null
            ? $"Night {plan.Number}: {message}"
            : FormattableString.Invariant(
                $"Night {plan.Number}, level {place.Level + 1}, row {place.Row + 1}, {Room.GetFileName(place.Room)}{(place.IsMirrored ? " mirrored" : "")}: {message}");
    }

    private static string Write(Vector2 place)
    {
        return FormattableString.Invariant($"column {MathF.Floor(place.X)} and row {MathF.Floor(place.Y)}, counted from the lower left corner");
    }
}
