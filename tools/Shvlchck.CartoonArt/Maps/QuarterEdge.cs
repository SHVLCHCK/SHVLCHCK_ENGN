// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>Where a ground ends in each quarter of a tile. All quarters fit together, because the edge goes in and out by its place in the whole pattern.</summary>
/// <param name="edge">How the edge looks.</param>
/// <param name="seed">Another number gives another edge.</param>
/// <param name="patternSize">After how many pixels the pattern repeats.</param>
internal sealed class QuarterEdge(CartoonGroundEdge edge, int seed, int patternSize)
{
    private const int Tile = CartoonMapView.PixelsPerTile;
    private const int Half = Tile / 2;

    /// <summary>A place that is so deep inside is far away from every edge.</summary>
    private const float FarInside = 1000f;

    /// <summary>Finds the edge that is nearest to a place.</summary>
    /// <param name="quarterCase">What is around the quarter.</param>
    /// <param name="place">The place in the pattern. Y counts down.</param>
    public EdgePlace Find(QuarterCase quarterCase, Vector2 place)
    {
        Vector2 inTile = new(place.X % Tile, place.Y % Tile);
        bool isRight = inTile.X >= Half;
        bool isLower = inTile.Y >= Half;
        float fromSide = isRight ? Tile - inTile.X : inTile.X;
        float fromEnd = isLower ? Tile - inTile.Y : inTile.Y;
        float side = edge.Inset + GetUneven(place.Y, isRight ? 1 : 2);
        float end = edge.Inset + GetUneven(place.X, isLower ? 3 : 4);

        return quarterCase switch
        {
            QuarterCase.LevelEdge => new EdgePlace(fromEnd - end, isLower ? 0f : 1f),
            QuarterCase.UprightEdge => new EdgePlace(fromSide - side, 0f),
            QuarterCase.OuterCorner => FindInCorner(fromSide - side, fromEnd - end, isLower),
            QuarterCase.InnerCorner => FindAroundCorner(new Vector2(fromSide, fromEnd), new Vector2(side, end), isLower),
            _ => new EdgePlace(FarInside, 0f),
        };
    }

    private EdgePlace FindInCorner(float fromSide, float fromEnd, bool isLower)
    {
        float round = edge.Roundness;

        if (fromSide >= round || fromEnd >= round)
        {
            return fromSide < fromEnd ? new EdgePlace(fromSide, 0f) : new EdgePlace(fromEnd, isLower ? 0f : 1f);
        }

        Vector2 outward = new(round - fromSide, round - fromEnd);
        return new EdgePlace(round - outward.Length(), isLower ? 0f : outward.Y / outward.Length());
    }

    /// <summary>The other ground is only in the corner, and its edge comes from both neighbors.</summary>
    private static EdgePlace FindAroundCorner(Vector2 fromCorner, Vector2 edges, bool isLower)
    {
        if (edges.X <= 0f || edges.Y <= 0f)
        {
            return new EdgePlace(FarInside, 0f);
        }

        float away = fromCorner.Length();
        return new EdgePlace(away - (away / (fromCorner / edges).Length()), isLower ? 0f : fromCorner.Y / away);
    }

    /// <summary>Two waves that fit into the pattern a whole number of times.</summary>
    private float GetUneven(float along, int which)
    {
        float turn = along / patternSize * MathF.Tau;
        float start = (seed * 0.7f) + (which * 1.9f);
        return ((MathF.Sin((turn * 5f) + start) * 0.6f) + (MathF.Sin((turn * 11f) + (start * 2.3f)) * 0.4f)) * edge.Unevenness;
    }
}

/// <summary>A place beside an edge.</summary>
/// <param name="Depth">How far it is inside of the edge, in pixels. Below 0, it is outside.</param>
/// <param name="Upward">How much the edge faces up on the map: 1 at the upper side, and 0 at the others.</param>
internal readonly record struct EdgePlace(float Depth, float Upward);
