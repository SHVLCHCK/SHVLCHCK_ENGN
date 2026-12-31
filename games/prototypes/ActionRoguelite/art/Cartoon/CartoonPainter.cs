// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art.Cartoon;

/// <summary>
/// Draws a <see cref="CartoonFigure"/> from one side: flat tones, a dark line around it and thinner ones between its parts. It follows
/// the line of sight of each point to the first shape that it meets.
/// </summary>
internal sealed class CartoonPainter
{
    /// <summary>Each pixel is the average of this many points in each direction, for smooth edges.</summary>
    private const int PointsPerPixel = 4;

    private const int MostStepsOfASight = 160;
    private const float NearEnough = 0.02f;

    /// <summary>The distances of stretched shapes are not exact, so a line of sight goes a little less far than they say.</summary>
    private const float CarefulShare = 0.8f;

    /// <summary>How far apart the places are that show which way a surface faces.</summary>
    private const float NormalStep = 0.05f;

    private readonly CartoonFigure figure;
    private readonly float pointsPerUnit;
    private readonly Vector3 towardViewer;
    private readonly Vector3 upOnPicture;
    private readonly Vector3 rightOnPicture;
    private readonly Vector3 towardLight;
    private readonly int margin;

    /// <param name="figure">The figure.</param>
    /// <param name="degrees">How far it is turned to the right side of the picture. 0 is the front.</param>
    public CartoonPainter(CartoonFigure figure, float degrees)
    {
        this.figure = figure;
        CartoonFigureFile file = figure.File;
        pointsPerUnit = file.PixelsPerUnit * PointsPerPixel;
        margin = (int)MathF.Ceiling(file.Lines.Outside) + 1;

        // The figure stands still, and the viewer walks around it. At 0 degrees, the viewer is in front, and the figure's right is left.
        (float aroundSine, float aroundCosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        (float aboveSine, float aboveCosine) = MathF.SinCos(float.DegreesToRadians(file.DegreesFromAbove));
        Vector3 levelTowardViewer = new(aroundCosine, 0f, aroundSine);
        rightOnPicture = new Vector3(aroundSine, 0f, -aroundCosine);
        towardViewer = (levelTowardViewer * aboveCosine) + (Vector3.UnitY * aboveSine);
        upOnPicture = (Vector3.UnitY * aboveCosine) - (levelTowardViewer * aboveSine);
        towardLight = Vector3.Normalize((upOnPicture * file.Light.From[0]) + (towardViewer * file.Light.From[1]));
    }

    /// <summary>Draws the picture, just as large as the figure needs.</summary>
    public CartoonPicture Draw()
    {
        // The whole figure is in this circle, seen from any side.
        Sphere bounds = figure.Bounds;
        float radius = bounds.Radius + (margin / figure.File.PixelsPerUnit);
        Vector2 middle = new(Vector3.Dot(bounds.Center, rightOnPicture), Vector3.Dot(bounds.Center, upOnPicture));
        int size = (int)MathF.Ceiling(2f * radius * figure.File.PixelsPerUnit);

        // The ground below the figure lies on a corner between pixels, so that mirrored pictures fit exactly.
        int feetX = (int)MathF.Round((radius - middle.X) * figure.File.PixelsPerUnit);
        int feetY = (int)MathF.Round((radius + middle.Y) * figure.File.PixelsPerUnit);

        SeenPoint[,] points = Look(size * PointsPerPixel, new Vector2(feetX, feetY) * PointsPerPixel);
        Color[,] colors = AddLines(points);
        return new CartoonPicture(Shrink(colors, size), feetX, feetY).Crop();
    }

    private SeenPoint[,] Look(int size, Vector2 feet)
    {
        SeenPoint[,] points = new SeenPoint[size, size];

        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 place = new Vector2(x + 0.5f - feet.X, feet.Y - y - 0.5f) / pointsPerUnit;
                points[x, y] = LookAlong((rightOnPicture * place.X) + (upOnPicture * place.Y));
            }
        });

        return points;
    }

    private SeenPoint LookAlong(Vector3 throughPlace)
    {
        // Begins just before the ball around the figure, and ends behind it.
        Sphere bounds = figure.Bounds;
        float middle = Vector3.Dot(bounds.Center - throughPlace, towardViewer);
        float height = middle + bounds.Radius;
        float end = middle - bounds.Radius;

        for (int step = 0; step < MostStepsOfASight && height > end; step++)
        {
            Vector3 place = throughPlace + (towardViewer * height);
            (float distance, SolidCartoonPart? part) = FindNearest(place);

            if (part is not null && distance < NearEnough)
            {
                return SeePart(part, place, height);
            }

            height -= MathF.Max(distance * CarefulShare, NearEnough / 2f);
        }

        return SeenPoint.Nothing;
    }

    private (float Distance, SolidCartoonPart? Part) FindNearest(Vector3 place)
    {
        float nearest = float.MaxValue;
        SolidCartoonPart? nearestPart = null;

        foreach (SolidCartoonPart part in figure.Parts)
        {
            // Most parts are far away, and their bounds say that much faster.
            float atLeast = part.Shape.Bounds.GetDistance(place);

            if (atLeast >= nearest)
            {
                continue;
            }

            float distance = atLeast > part.Shape.Bounds.Radius ? atLeast : part.Shape.GetDistance(place);

            if (distance < nearest)
            {
                nearest = distance;
                nearestPart = part;
            }
        }

        return (nearest, nearestPart);
    }

    private SeenPoint SeePart(SolidCartoonPart part, Vector3 place, float height)
    {
        Vector3 normal = FindNormal(part.Shape, place);
        CartoonLight light = figure.File.Light;
        float brightness = Vector3.Dot(normal, towardLight) + part.Lighter;
        CartoonTone tone = brightness >= light.LightFrom ? CartoonTone.Light
            : brightness < light.DarkBelow ? CartoonTone.Dark
            : CartoonTone.Middle;

        return new SeenPoint(part.FindMark(place, normal) ?? part.Color.Get(tone), part.Joint, height);
    }

    private static Vector3 FindNormal(IRoundShape shape, Vector3 place)
    {
        Vector3 slope = new(
            shape.GetDistance(place + (Vector3.UnitX * NormalStep)) - shape.GetDistance(place - (Vector3.UnitX * NormalStep)),
            shape.GetDistance(place + (Vector3.UnitY * NormalStep)) - shape.GetDistance(place - (Vector3.UnitY * NormalStep)),
            shape.GetDistance(place + (Vector3.UnitZ * NormalStep)) - shape.GetDistance(place - (Vector3.UnitZ * NormalStep)));
        return slope.LengthSquared() > 0f ? Vector3.Normalize(slope) : Vector3.UnitY;
    }

    private Color[,] AddLines(SeenPoint[,] points)
    {
        int size = points.GetLength(0);
        CartoonLines lines = figure.File.Lines;
        bool[,] isEdgeOutside = new bool[size, size];
        bool[,] isEdgeInside = new bool[size, size];

        for (int y = 1; y < size - 1; y++)
        {
            for (int x = 1; x < size - 1; x++)
            {
                MarkEdge(points, x, y, x + 1, y, isEdgeOutside, isEdgeInside);
                MarkEdge(points, x, y, x, y + 1, isEdgeOutside, isEdgeInside);
            }
        }

        bool[,] isLineOutside = Widen(isEdgeOutside, lines.Outside * PointsPerPixel);
        bool[,] isLineInside = Widen(isEdgeInside, lines.Inside * PointsPerPixel / 2f);
        Color[,] colors = new Color[size, size];
        Color nothing = lines.Color with { Alpha = 0f };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                SeenPoint point = points[x, y];

                // The line around the figure lies outside of it, so that it never makes thin parts thinner.
                bool isLine = point.IsSeen ? isLineInside[x, y] : isLineOutside[x, y];
                colors[x, y] = isLine ? lines.Color : point.IsSeen ? point.Color : nothing;
            }
        }

        return colors;
    }

    private void MarkEdge(SeenPoint[,] points, int x, int y, int otherX, int otherY, bool[,] isEdgeOutside, bool[,] isEdgeInside)
    {
        SeenPoint point = points[x, y];
        SeenPoint other = points[otherX, otherY];

        if (point.IsSeen != other.IsSeen)
        {
            isEdgeOutside[point.IsSeen ? x : otherX, point.IsSeen ? y : otherY] = true;
        }
        else if (point.IsSeen
            && (point.Joint != other.Joint || MathF.Abs(point.Height - other.Height) > figure.File.Lines.DepthForLine))
        {
            isEdgeInside[x, y] = true;
        }
    }

    /// <summary>Marks everything that is at most that far from a marked point.</summary>
    private static bool[,] Widen(bool[,] isMarked, float distance)
    {
        int size = isMarked.GetLength(0);
        bool[,] isWide = new bool[size, size];

        if (distance <= 0f)
        {
            return isWide;
        }

        int reach = (int)MathF.Ceiling(distance);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (isMarked[x, y])
                {
                    MarkCircle(isWide, x, y, reach, distance);
                }
            }
        }

        return isWide;
    }

    private static void MarkCircle(bool[,] isWide, int middleX, int middleY, int reach, float distance)
    {
        int last = isWide.GetLength(0) - 1;

        for (int y = Math.Max(middleY - reach, 0); y <= Math.Min(middleY + reach, last); y++)
        {
            for (int x = Math.Max(middleX - reach, 0); x <= Math.Min(middleX + reach, last); x++)
            {
                float acrossSquared = ((x - middleX) * (x - middleX)) + ((y - middleY) * (y - middleY));
                isWide[x, y] |= acrossSquared <= distance * distance;
            }
        }
    }

    private Image Shrink(Color[,] colors, int size)
    {
        Image image = new(size, size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                image.SetPixel(x, y, FindAverage(colors, x * PointsPerPixel, y * PointsPerPixel));
            }
        }

        return image;
    }

    /// <summary>See-through points add no color, or edges would get the color of nothing.</summary>
    private Color FindAverage(Color[,] colors, int left, int top)
    {
        Vector4 sum = Vector4.Zero;

        for (int y = top; y < top + PointsPerPixel; y++)
        {
            for (int x = left; x < left + PointsPerPixel; x++)
            {
                Color color = colors[x, y];
                sum += new Vector4(new Vector3(color.Red, color.Green, color.Blue) * color.Alpha, color.Alpha);
            }
        }

        return sum.W > 0f
            ? new Color(sum.X / sum.W, sum.Y / sum.W, sum.Z / sum.W, sum.W / (PointsPerPixel * PointsPerPixel))
            : figure.File.Lines.Color with { Alpha = 0f };
    }

    /// <summary>What a line of sight meets.</summary>
    /// <param name="Color">The color there.</param>
    /// <param name="Joint">Which parts it belongs to. Below 0, there is nothing.</param>
    /// <param name="Height">How near it is to the viewer.</param>
    private readonly record struct SeenPoint(Color Color, int Joint, float Height)
    {
        public static SeenPoint Nothing => new(default, -1, 0f);

        public bool IsSeen => Joint >= 0;
    }
}

/// <summary>A drawn figure and the place in its picture where it stands.</summary>
/// <param name="Image">The picture.</param>
/// <param name="FeetX">The ground below the figure, in pixels from the left.</param>
/// <param name="FeetY">The same from the top.</param>
internal sealed record CartoonPicture(Image Image, int FeetX, int FeetY)
{
    /// <summary>Cuts off the empty edges.</summary>
    public CartoonPicture Crop()
    {
        int left = Image.Width;
        int top = Image.Height;
        int right = 0;
        int bottom = 0;

        for (int y = 0; y < Image.Height; y++)
        {
            for (int x = 0; x < Image.Width; x++)
            {
                if (Image.GetPixel(x, y).Alpha > 0f)
                {
                    (left, right) = (Math.Min(left, x), Math.Max(right, x + 1));
                    (top, bottom) = (Math.Min(top, y), Math.Max(bottom, y + 1));
                }
            }
        }

        Image cropped = new(right - left, bottom - top);

        for (int y = 0; y < cropped.Height; y++)
        {
            for (int x = 0; x < cropped.Width; x++)
            {
                cropped.SetPixel(x, y, Image.GetPixel(left + x, top + y));
            }
        }

        return new CartoonPicture(cropped, FeetX - left, FeetY - top);
    }
}
