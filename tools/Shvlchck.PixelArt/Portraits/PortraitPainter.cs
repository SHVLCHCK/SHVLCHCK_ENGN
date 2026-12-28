// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.PixelArt.Portraits;

/// <summary>
/// Draws a large person from round shapes, from the back to the front. The light comes from the upper left. X goes right from the middle of
/// the person, and Y goes up from their lower edge.
/// </summary>
/// <param name="picture">The picture.</param>
/// <param name="originX">The column of the picture where X is 0.</param>
/// <param name="originY">The row of the picture where Y is 0.</param>
internal sealed class PortraitPainter(PixelPicture picture, float originX, float originY)
{
    /// <summary>A surface that faces the light more than this is bright.</summary>
    private const float LightAbove = 0.84f;
    private const float ShineAbove = 0.985f;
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
        SurfacePoint[] points = FindPoints(shapes, blend);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                SurfacePoint point = points[(y * picture.Width) + x];

                if (point.Distance < 0f)
                {
                    picture[x, y] = IsBesideOtherPart(points, x, y) ? ramp.Line : ChooseTone(ramp, point.Slope);
                }
            }
        }
    }

    /// <summary>Makes what is already drawn in one material a tone darker inside some shapes, such as a neck below a chin.</summary>
    public void Shade(Ramp ramp, float blend, params SoftShape[] shapes)
    {
        Recolor(shapes, blend, color => color == ramp.Shine ? ramp.Light
            : color == ramp.Light ? ramp.Middle
            : color == ramp.Middle ? ramp.Dark
            : color);
    }

    /// <summary>Makes what is already drawn in one material a tone brighter inside some shapes, such as a strand of hair.</summary>
    public void Brighten(Ramp ramp, float blend, params SoftShape[] shapes)
    {
        Recolor(shapes, blend, color => color == ramp.Dark ? ramp.Middle : color == ramp.Middle ? ramp.Light : color);
    }

    /// <summary>Draws a small thing pixel by pixel around a place that moves with the part. The pixels themselves are never turned.</summary>
    public void DrawPixel(float x, float y, int right, int up, Color color)
    {
        (int column, int row) = FindPixel(x, y);
        picture[column + right, row - up] = color;
    }

    /// <summary>Draws a line that is one pixel thin, but only on what is already drawn, such as a fold in a shirt.</summary>
    public void DrawFold(Color color, params ReadOnlySpan<Vector2> places)
    {
        for (int index = 1; index < places.Length; index++)
        {
            (int fromX, int fromY) = FindPixel(places[index - 1].X, places[index - 1].Y);
            (int toX, int toY) = FindPixel(places[index].X, places[index].Y);
            int steps = Math.Max(1, Math.Max(Math.Abs(toX - fromX), Math.Abs(toY - fromY)));

            for (int step = 0; step <= steps; step++)
            {
                int x = (int)MathF.Round(float.Lerp(fromX, toX, (float)step / steps));
                int y = (int)MathF.Round(float.Lerp(fromY, toY, (float)step / steps));

                if (picture.IsDrawn(x, y))
                {
                    picture[x, y] = color;
                }
            }
        }
    }

    /// <summary>Draws a dark line around everything, so that the person stands out from what is behind.</summary>
    public void DrawOutline(Color color)
    {
        DrawOutline(_ => color);
    }

    /// <summary>Draws a line around everything, in a color that depends on that of the pixel beside it.</summary>
    /// <param name="chooseColor">Gives the color of the line beside a color.</param>
    /// <param name="isLeftOut">Says where there is no line, such as where an arm grows out of a shoulder. Null is a line everywhere.</param>
    public void DrawOutline(Func<Color, Color> chooseColor, Predicate<Vector2>? isLeftOut = null)
    {
        List<(int X, int Y, Color Color)> edge = [];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (!picture.IsDrawn(x, y) && FindDrawnNeighbor(x, y) is Color neighbor && isLeftOut?.Invoke(FindPlace(x, y)) is not true)
                {
                    edge.Add((x, y, chooseColor(neighbor)));
                }
            }
        }

        foreach ((int x, int y, Color color) in edge)
        {
            picture[x, y] = color;
        }
    }

    /// <summary>Makes what is drawn in one material clear again at some places, such as a sleeve below a shawl.</summary>
    public void Erase(Ramp ramp, Predicate<Vector2> isErased)
    {
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                Color color = picture[x, y];
                bool isMaterial = color == ramp.Line || color == ramp.Dark || color == ramp.Middle || color == ramp.Light || color == ramp.Shine;

                if (isMaterial && isErased(FindPlace(x, y)))
                {
                    picture[x, y] = default;
                }
            }
        }
    }

    private static Color ChooseTone(Ramp ramp, Vector2 slope)
    {
        float toViewer = MathF.Sqrt(MathF.Max(0f, 1f - slope.LengthSquared()));
        float brightness = Vector3.Dot(new Vector3(slope, toViewer), LightWay);
        return brightness > ShineAbove ? ramp.Shine
            : brightness > LightAbove ? ramp.Light
            : brightness < DarkBelow ? ramp.Dark
            : ramp.Middle;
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

    private void Recolor(SoftShape[] shapes, float blend, Func<Color, Color> chooseColor)
    {
        SurfacePoint[] points = FindPoints(shapes, blend);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (points[(y * picture.Width) + x].Distance < 0f && picture.IsDrawn(x, y))
                {
                    picture[x, y] = chooseColor(picture[x, y]);
                }
            }
        }
    }

    private SurfacePoint[] FindPoints(SoftShape[] shapes, float blend)
    {
        SurfacePoint[] points = new SurfacePoint[picture.Width * picture.Height];
        _ = Matrix3x2.Invert(Place, out Matrix3x2 back);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                Vector2 place = Vector2.Transform(new Vector2(x + 0.5f - originX, originY - y - 0.5f), back);
                points[(y * picture.Width) + x] = Melt(shapes, place, blend);
            }
        }

        return points;
    }

    private bool IsBesideOtherPart(SurfacePoint[] points, int x, int y)
    {
        return IsOtherPart(x - 1, y) || IsOtherPart(x + 1, y) || IsOtherPart(x, y - 1) || IsOtherPart(x, y + 1);

        bool IsOtherPart(int column, int row)
        {
            return picture.IsDrawn(column, row) && points[(row * picture.Width) + column].Distance >= 0f;
        }
    }

    private Color? FindDrawnNeighbor(int x, int y)
    {
        return picture.IsDrawn(x - 1, y) ? picture[x - 1, y]
            : picture.IsDrawn(x + 1, y) ? picture[x + 1, y]
            : picture.IsDrawn(x, y - 1) ? picture[x, y - 1]
            : picture.IsDrawn(x, y + 1) ? picture[x, y + 1]
            : null;
    }

    /// <summary>Finds the middle of a pixel.</summary>
    private Vector2 FindPlace(int x, int y)
    {
        return new Vector2(x + 0.5f - originX, originY - y - 0.5f);
    }

    private (int X, int Y) FindPixel(float x, float y)
    {
        Vector2 place = Vector2.Transform(new Vector2(x, y), Place);
        return ((int)MathF.Floor(place.X + originX), (int)MathF.Floor(originY - place.Y));
    }
}
