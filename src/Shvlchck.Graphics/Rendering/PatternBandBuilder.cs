// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Makes a band with a <see cref="MixedPattern"/> out of pieces, with the same corners as other bands.</summary>
internal static class PatternBandBuilder
{
    /// <summary>Adds the pieces of a band to a list.</summary>
    /// <param name="painting">How it looks.</param>
    /// <param name="points">Its way.</param>
    /// <param name="camera">The camera, to which it shows its broad side.</param>
    /// <param name="list">Where the pieces go.</param>
    public static void Add(in PatternPainting painting, ReadOnlySpan<RibbonPoint> points, in CameraPose camera, DrawList list)
    {
        PatternInstance look = PatternInstance.CreateLook(painting, hasGround: false);
        look.TopLeft.W = PatternInstance.PackChoices(painting.Pattern.Mix, PatternInstance.BandMask, painting.Pattern.Growth);
        float halfWidth = FindHalfWidth(points);

        if (halfWidth <= 0f)
        {
            return;
        }

        bool isInSpace = camera.Eye is not null;
        Pieces pieces = new(look, painting.Layer, list, halfWidth, isInSpace, isInSpace ? 0f : painting.Look.PixelSize);
        RibbonBuilder.Add(points, camera, ref pieces);
    }

    private static float FindHalfWidth(ReadOnlySpan<RibbonPoint> points)
    {
        float widest = 0f;

        foreach (ref readonly RibbonPoint point in points)
        {
            widest = MathF.Max(widest, point.Width);
        }

        return widest / 2f;
    }

    /// <summary>Puts the pieces of one band into the list, and counts how far along the band they are.</summary>
    /// <param name="look">What all pieces share.</param>
    /// <param name="layer">The draw layer.</param>
    /// <param name="list">Where the pieces go.</param>
    /// <param name="halfWidth">Half the width of the band. The pattern counts its way in this.</param>
    /// <param name="isInSpace">Whether the camera has a perspective view.</param>
    /// <param name="squareSize">How large a pixel of the art is in a flat world, or 0 when it is not drawn with squares.</param>
    private struct Pieces(
        PatternInstance look, int layer, DrawList list, float halfWidth, bool isInSpace, float squareSize) : IBandPieces, IBandSquares
    {
        private float along;
        private float nextAlong;

        public void Add(in BandCorners start, in BandCorners end, Color startColor, Color endColor)
        {
            nextAlong = along + (Vector3.Distance(FindMiddle(start), FindMiddle(end)) / halfWidth);

            if (squareSize > 0f)
            {
                RibbonBuilder.AddSquares(
                    ref this, new RibbonEdge(start.Right, start.Left, startColor), new RibbonEdge(end.Right, end.Left, endColor), squareSize);
            }
            else
            {
                PatternInstance piece = look;
                piece.SetCorners(start.Right, end.Right, start.Left, end.Left);
                piece.Area = new Vector4(along, -1f, nextAlong, 1f);

                // A pixel of the art lies along the band here, because the band can go any way in a world with depth.
                piece.Blocks.Z /= halfWidth;
                piece.Color = PackedColor.From(startColor);
                piece.EndColor = PackedColor.From(endColor);
                list.Add(piece, layer, isInSpace);
            }

            along = nextAlong;
        }

        public readonly void AddSquare(Vector3 middle, float halfSize, Vector2 place, Color color)
        {
            PatternInstance square = look;
            Vector3 toRight = new(halfSize, 0f, 0f);
            Vector3 toTop = new(0f, halfSize, 0f);
            square.SetCorners(middle - toRight - toTop, middle + toRight - toTop, middle - toRight + toTop, middle + toRight + toTop);

            // All of a square has the same color, so all its corners show the same place of the band.
            float across = (place.Y * 2f) - 1f;
            float here = float.Lerp(along, nextAlong, place.X);
            square.Area = new Vector4(here, across, here, across);
            square.Blocks.Z = 0f;
            square.Shape.W = 1f;
            square.Color = PackedColor.From(color);
            square.EndColor = square.Color;
            list.Add(square, layer, isInSpace);
        }

        private static Vector3 FindMiddle(in BandCorners corners)
        {
            return (corners.Left + corners.Right) / 2f;
        }
    }
}
