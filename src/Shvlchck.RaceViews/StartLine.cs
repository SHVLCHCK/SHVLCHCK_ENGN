// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Races;
using Shvlchck.Roads;

namespace Shvlchck.RaceViews;

/// <summary>Makes the start line of a track: two rows of bright and dark fields across the road, for the picture of the world.</summary>
public static class StartLine
{
    private const int Rows = 2;
    private const int FieldsInARow = 12;

    /// <summary>How far above the road it is. Closer, the road would shine through from far away.</summary>
    private const float Height = 0.03f;

    /// <summary>Makes the shape. It follows the slope of the road, and its fields are as long as they are wide.</summary>
    /// <param name="track">The track.</param>
    /// <param name="bright">The color of every second field.</param>
    /// <param name="dark">The color of the others.</param>
    public static MeshData CreateMesh(RaceTrack track, Color bright, Color dark)
    {
        ArgumentNullException.ThrowIfNull(track);
        float length = 2f * track.Checkpoints[0].Place.HalfWidth / FieldsInARow;
        List<MeshVertex> corners = [];

        for (int row = 0; row < Rows; row++)
        {
            RoadPlace near = track.Line.GetPlace(track.LineDistance + ((row - (Rows / 2f)) * length));
            RoadPlace far = track.Line.GetPlace(track.LineDistance + ((row + 1 - (Rows / 2f)) * length));

            for (int field = 0; field < FieldsInARow; field++)
            {
                float left = ((2f * field) / FieldsInARow) - 1f;
                float right = ((2f * (field + 1)) / FieldsInARow) - 1f;
                Color color = (row + field) % 2 == 0 ? bright : dark;
                Vector3[] places = [Find(near, left), Find(near, right), Find(far, right), Find(near, left), Find(far, right), Find(far, left)];
                corners.AddRange(places.Select(place => new MeshVertex(place, Vector2.Zero, color)));
            }
        }

        return new MeshData([.. corners], [.. Enumerable.Range(0, corners.Count)]);
    }

    /// <summary>Finds a place across the road, from -1 at its left edge to 1 at its right one.</summary>
    private static Vector3 Find(RoadPlace place, float side)
    {
        return place.Middle + (place.ToRight * (side * place.HalfWidth)) + (Vector3.UnitY * Height);
    }
}
