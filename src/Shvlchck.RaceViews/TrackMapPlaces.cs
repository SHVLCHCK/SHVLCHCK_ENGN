// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Roads;

namespace Shvlchck.RaceViews;

/// <summary>Finds where the places of a track are on its map. The map looks down from above, with the far side of the world at its top.</summary>
internal sealed class TrackMapPlaces
{
    private readonly Vector2 corner;
    private readonly float unitsPerMeter;
    private readonly float border;

    public TrackMapPlaces(RoadLine line, TrackMapLook look)
    {
        Vector2 low = new(float.PositiveInfinity);
        Vector2 high = new(float.NegativeInfinity);

        foreach (RoadPlace place in line.Places)
        {
            low = Vector2.Min(low, LookDown(place.Middle));
            high = Vector2.Max(high, LookDown(place.Middle));
        }

        // The road with its edge and a dot fit on the map also at its outermost place.
        border = 1f + (MathF.Max(look.RoadWidth + (2f * look.EdgeWidth), MathF.Max(look.DotSize, look.PlayerDotSize)) / 2f);
        corner = low;
        Vector2 meters = high - low;
        unitsPerMeter = MathF.Max(look.Size - (2f * border), 1f) / MathF.Max(meters.X, meters.Y);
        Size = (meters * unitsPerMeter) + new Vector2(2f * border);
    }

    /// <summary>The size of the map in units of the data file.</summary>
    public Vector2 Size { get; }

    /// <summary>Finds a place of the world on the map, in units from its top left corner.</summary>
    public Vector2 Find(Vector3 position)
    {
        return ((LookDown(position) - corner) * unitsPerMeter) + new Vector2(border);
    }

    private static Vector2 LookDown(Vector3 position)
    {
        return new Vector2(position.X, position.Z);
    }
}
