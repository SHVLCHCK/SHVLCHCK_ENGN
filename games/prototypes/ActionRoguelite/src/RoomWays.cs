// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>The ways that lead on from a room. They close when a fight begins, and open again when it is won.</summary>
internal sealed class RoomWays
{
    private readonly TileMap map;

    /// <param name="map">The map of the visit, which changes with the ways.</param>
    /// <param name="exits">The exits that lead on, from left to right.</param>
    public RoomWays(TileMap map, IReadOnlyList<RoomExit> exits)
    {
        this.map = map;
        Exits = exits;
        Set(isOpen: true);
    }

    /// <summary>The exits, in the same order as the ways of the plan.</summary>
    public IReadOnlyList<RoomExit> Exits { get; }

    public bool AreOpen { get; private set; }

    /// <summary>Opens or closes all ways.</summary>
    public void Set(bool isOpen)
    {
        AreOpen = isOpen;

        foreach (RoomExit exit in Exits)
        {
            Room.SetOpen(map, exit, isOpen);
        }
    }

    /// <summary>Finds the way in which somebody stands.</summary>
    /// <returns>Its number from left to right, or null.</returns>
    public int? Find(Vector2 place)
    {
        for (int way = 0; way < Exits.Count; way++)
        {
            if (AreOpen && Exits[way].Contains(place))
            {
                return way;
            }
        }

        return null;
    }

    /// <summary>Finds the nearest way, such as for the text that says where it leads.</summary>
    /// <param name="place">A place.</param>
    /// <param name="mostTiles">How far away it can be.</param>
    /// <returns>Its number from left to right, or null.</returns>
    public int? FindNear(Vector2 place, float mostTiles)
    {
        int? nearest = null;

        for (int way = 0; way < Exits.Count; way++)
        {
            float distance = Vector2.Distance(Exits[way].Threshold, place);

            if (distance <= mostTiles)
            {
                (nearest, mostTiles) = (way, distance);
            }
        }

        return nearest;
    }
}
