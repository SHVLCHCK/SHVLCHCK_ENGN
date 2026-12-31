// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.MapRooms;

/// <summary>Where something can be that only makes a room look lived in.</summary>
[JsonConverter(typeof(DataEnumConverter<WallThingPlace>))]
public enum WallThingPlace
{
    /// <summary>On the side of a wall that the viewer sees, with its back to the wall.</summary>
    BackWall,

    /// <summary>On top of a wall, behind which nobody can be.</summary>
    WallTop,

    /// <summary>On the front of a pillar.</summary>
    Pillar,
}

/// <summary>Something that stands or hangs around in a room. Use it as the type of a property in a data file.</summary>
public sealed record WallThing
{
    /// <summary>Gets the name of its model.</summary>
    [DataValue("The name of its model.")]
    public required string Model { get; init; }

    /// <summary>Gets where it is.</summary>
    [DataValue("Where it is.")]
    public required WallThingPlace At { get; init; }

    /// <summary>Gets how many tiles of a wall it needs beside each other, or null for one.</summary>
    [DataValue("How many tiles of a wall it needs beside each other. Leave it out for one.", Minimum = 1, Maximum = 8)]
    public int? TilesWide { get; init; }

    /// <summary>Gets how likely it is at a place where it fits, from 0 to 1.</summary>
    [DataValue("How likely it is at a place where it fits, compared to the others there. The rest of the way to 1 stays empty.", Minimum = 0, Maximum = 1)]
    public required float Share { get; init; }

    /// <summary>How many tiles it needs.</summary>
    internal int CountTiles()
    {
        return TilesWide ?? 1;
    }
}

/// <summary>A thing at its place.</summary>
/// <param name="Thing">What it is.</param>
/// <param name="Place">Where the middle of its lower side is on the map. At a wall, it is on the line between the wall and the ground.</param>
/// <param name="IsOnWall">Whether it stands on top of the wall instead of on the ground.</param>
/// <param name="FirstColumn">The first tile of the wall that it needs.</param>
/// <param name="Row">The row of that tile.</param>
public readonly record struct PlacedWallThing(WallThing Thing, Vector2 Place, bool IsOnWall, int FirstColumn, int Row);

/// <summary>
/// Chooses where things stand and hang in a room. They are only at walls and on them, so they never block a way.
/// </summary>
public static class WallThings
{
    /// <summary>Places the things of a room. The same number always gives the same places.</summary>
    /// <param name="map">The room, with everything that is solid.</param>
    /// <param name="pillars">The tiles that are pillars. Nothing else is placed on them.</param>
    /// <param name="keepFree">The tiles of walls that have to stay empty, such as those beside a door and behind a torch.</param>
    /// <param name="things">What there is.</param>
    /// <param name="chance">A number that chooses the places.</param>
    /// <returns>The things at their places, in an order that is always the same.</returns>
    public static IReadOnlyList<PlacedWallThing> Place(
        TileMap map, IReadOnlySet<(int Column, int Row)> pillars, IReadOnlySet<(int Column, int Row)> keepFree, IReadOnlyList<WallThing> things, int chance)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(pillars);
        ArgumentNullException.ThrowIfNull(keepFree);
        ArgumentNullException.ThrowIfNull(things);
        List<PlacedWallThing> placed = [];

        foreach (WallThingPlace place in Enum.GetValues<WallThingPlace>())
        {
            WallThing[] fitting = [.. things.Where(thing => thing.At == place)];

            for (int row = 0; row < map.Rows; row++)
            {
                PlaceInRow(row, place, fitting);
            }
        }

        return placed;

        void PlaceInRow(int row, WallThingPlace place, WallThing[] fitting)
        {
            int column = 0;

            while (column < map.Columns)
            {
                // Only what fits at this place takes part, so a narrow piece of wall does not stay empty because of something wide.
                WallThing? chosen = Choose([.. fitting.Where(thing => Fits(thing, column, row, place))], FindShare(column, row, (int)place, chance));

                if (chosen is null)
                {
                    column++;
                    continue;
                }

                bool isOnWall = place == WallThingPlace.WallTop;
                Vector2 middle = new(column + (chosen.CountTiles() / 2f), isOnWall ? row + 0.5f : row);
                placed.Add(new PlacedWallThing(chosen, middle, isOnWall, column, row));
                column += chosen.CountTiles();
            }
        }

        bool Fits(WallThing thing, int column, int row, WallThingPlace place)
        {
            return Enumerable.Range(column, thing.CountTiles()).All(tile => IsFree(tile, row, place));
        }

        bool IsFree(int column, int row, WallThingPlace place)
        {
            bool isPillar = pillars.Contains((column, row));

            if (column >= map.Columns || map.GetShape(column, row) != TileShape.Solid || keepFree.Contains((column, row))
                || isPillar != (place == WallThingPlace.Pillar))
            {
                return false;
            }

            // Something on a wall may only hide more wall.
            return place == WallThingPlace.WallTop
                ? row > 0 && (row == map.Rows - 1 || map.GetShape(column, row + 1) == TileShape.Solid)
                : row > 0 && map.GetShape(column, row - 1) == TileShape.Empty;
        }
    }

    private static WallThing? Choose(IReadOnlyList<WallThing> fitting, float share)
    {
        foreach (WallThing thing in fitting)
        {
            if (share < thing.Share)
            {
                return thing;
            }

            share -= thing.Share;
        }

        return null;
    }

    /// <summary>Gives a number from 0 to 1 that looks like chance and is always the same for the same tile.</summary>
    private static float FindShare(int column, int row, int question, int chance)
    {
        uint mixed = unchecked((uint)((column * 374761393) + (row * 668265263) + (question * 1274126177) + (chance * 1103515245)));
        mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
        mixed = unchecked((mixed ^ (mixed >> 16)) * 2246822519u);
        return (mixed ^ (mixed >> 15)) / ((float)uint.MaxValue + 1f);
    }
}
