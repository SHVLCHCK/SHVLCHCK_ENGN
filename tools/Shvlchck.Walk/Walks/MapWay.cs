// 270101_code
// 270101_documentation
using Shvlchck.Games.Spaces.Map;

namespace Shvlchck.Walk.Walks;

/// <summary>Finds which arrow keys lead from one box of the map to another.</summary>
internal static class MapWay
{
    private static readonly MapSide[] Directions = [MapSide.Above, MapSide.Below, MapSide.Left, MapSide.Right];

    /// <summary>Finds the shortest way.</summary>
    /// <param name="map">The map.</param>
    /// <param name="from">The box that is selected.</param>
    /// <param name="to">The box to reach.</param>
    /// <returns>The directions in their order, or null when the arrow keys do not lead there.</returns>
    public static IReadOnlyList<MapSide>? Find(SpaceMap map, MapPlace from, MapPlace to)
    {
        Dictionary<MapPlace, IReadOnlyList<MapSide>> ways = new(ReferenceEqualityComparer.Instance) { [from] = [] };
        Queue<MapPlace> open = new([from]);

        while (open.TryDequeue(out MapPlace? place))
        {
            if (ReferenceEquals(place, to))
            {
                return ways[place];
            }

            foreach (MapSide direction in Directions)
            {
                MapPlace next = map.FindNext(place, direction);

                if (ways.TryAdd(next, [.. ways[place], direction]))
                {
                    open.Enqueue(next);
                }
            }
        }

        return null;
    }
}
