// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Games.CallASpade.Art.Guests;

/// <summary>
/// Draws a guest from round shapes, from the back to the front. The light comes from the hearth, which is to the left. X goes right from
/// the middle of the guest, and Y goes up from the edge of the table.
/// </summary>
internal sealed class FigurePainter(PixelPicture picture, float originX, float originY)
{
    /// <summary>A surface that faces the light more than this is bright.</summary>
    private const float LightAbove = 0.84f;
    private const float DarkBelow = 0.24f;

    private static readonly Vector3 LightWay = Vector3.Normalize(new Vector3(-0.55f, 0.5f, 0.72f));

    /// <summary>Moves and turns everything that is drawn from now on, such as a head.</summary>
    public Matrix3x2 Place { get; set; } = Matrix3x2.Identity;

    /// <summary>Draws one part. Several shapes melt together like clay.</summary>
    /// <param name="ramp">Its colors.</param>
    /// <param name="blend">How far from each other shapes begin to melt together, in pixels.</param>
    /// <param name="shapes">The shapes.</param>
    public void Draw(Ramp ramp, float blend, params SoftShape[] shapes)
    {
        bool[] isInside = new bool[picture.Width * picture.Height];
        _ = Matrix3x2.Invert(Place, out Matrix3x2 back);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                SurfacePoint point = Melt(shapes, Vector2.Transform(new Vector2(x + 0.5f - originX, originY - y - 0.5f), back), blend);

                if (point.Distance < 0f)
                {
                    isInside[(y * picture.Width) + x] = true;
                }
            }
        }

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (isInside[(y * picture.Width) + x])
                {
                    SurfacePoint point = Melt(shapes, Vector2.Transform(new Vector2(x + 0.5f - originX, originY - y - 0.5f), back), blend);
                    picture[x, y] = IsBesideOtherPart(isInside, x, y) ? ramp.Line : ChooseTone(ramp, point.Slope);
                }
            }
        }
    }

    /// <summary>Draws a small thing pixel by pixel around a place that moves with the part. The pixels themselves are never turned.</summary>
    public void DrawPixel(float x, float y, int right, int up, Color color)
    {
        (int column, int row) = FindPixel(x, y);
        picture[column + right, row - up] = color;
    }

    /// <summary>Draws a dark line around everything, so that the guest stands out from the room.</summary>
    public void DrawOutline()
    {
        List<(int X, int Y)> edge = [];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                bool isBeside = picture.IsDrawn(x - 1, y) || picture.IsDrawn(x + 1, y) || picture.IsDrawn(x, y - 1) || picture.IsDrawn(x, y + 1);

                if (isBeside && !picture.IsDrawn(x, y))
                {
                    edge.Add((x, y));
                }
            }
        }

        foreach ((int x, int y) in edge)
        {
            picture[x, y] = Palette.Night;
        }
    }

    private static Color ChooseTone(Ramp ramp, Vector2 slope)
    {
        float toViewer = MathF.Sqrt(MathF.Max(0f, 1f - slope.LengthSquared()));
        float brightness = Vector3.Dot(new Vector3(slope, toViewer), LightWay);
        return brightness > LightAbove ? ramp.Light : brightness < DarkBelow ? ramp.Dark : ramp.Middle;
    }

    /// <summary>Joins shapes, so that the corner between two of them is filled.</summary>
    private static SurfacePoint Melt(SoftShape[] shapes, Vector2 place, float blend)
    {
        SurfacePoint first = shapes[0](place);
        float distance = first.Distance;
        Vector2 slope = first.Slope;

        for (int index = 1; index < shapes.Length; index++)
        {
            SurfacePoint next = shapes[index](place);
            float share = blend > 0f
                ? Math.Clamp(0.5f + ((distance - next.Distance) / (2f * blend)), 0f, 1f)
                : next.Distance < distance ? 1f : 0f;
            distance = float.Lerp(distance, next.Distance, share) - (blend * share * (1f - share));
            slope = Vector2.Lerp(slope, next.Slope, share);
        }

        return new SurfacePoint(distance, slope);
    }

    private bool IsBesideOtherPart(bool[] isInside, int x, int y)
    {
        return IsOtherPart(x - 1, y) || IsOtherPart(x + 1, y) || IsOtherPart(x, y - 1) || IsOtherPart(x, y + 1);

        bool IsOtherPart(int column, int row)
        {
            return picture.IsDrawn(column, row) && !isInside[(row * picture.Width) + column];
        }
    }

    private (int X, int Y) FindPixel(float x, float y)
    {
        Vector2 place = Vector2.Transform(new Vector2(x, y), Place);
        return ((int)MathF.Floor(place.X + originX), (int)MathF.Floor(originY - place.Y));
    }
}
