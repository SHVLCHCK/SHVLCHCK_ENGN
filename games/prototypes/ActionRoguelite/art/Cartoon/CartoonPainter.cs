// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art.Cartoon;

/// <summary>
/// Draws a <see cref="CartoonPiece"/> from one side: flat tones, with thin dark lines at its edge and between its parts. A second picture is its dark shape,
/// which is a little larger. Those of all pieces together make the line around the whole figure. It follows the line of sight of each point to the first
/// shape that it meets.
/// </summary>
internal sealed class CartoonPainter
{
    /// <summary>Each pixel is the average of this many points in each direction, for smooth edges.</summary>
    private const int PointsPerPixel = 4;

    private const int MostStepsOfASight = 160;
    private const float NearEnough = 0.02f;

    /// <summary>The distances of stretched shapes are not exact, so a line of sight goes a little less far than they say.</summary>
    private const float CarefulShare = 0.8f;

    /// <summary>The line at the edge of a piece lies inside of it, so it is a little thinner than one between two parts.</summary>
    private const float EdgeShare = 0.75f;

    /// <summary>How far apart the places are that show which way a surface faces.</summary>
    private const float NormalStep = 0.05f;

    /// <summary>The light for something that turns a lot: a little from above, and most of it from the viewer.</summary>
    private static readonly Vector2 LightFromFront = new(0.3f, 1f);

    private readonly CartoonFigureFile file;
    private readonly CartoonPiece piece;
    private readonly float pointsPerUnit;
    private readonly Vector3 towardViewer;
    private readonly Vector3 upOnPicture;
    private readonly Vector3 rightOnPicture;
    private readonly Vector3 towardLight;
    private readonly int margin;

    /// <param name="file">The figure, for its lines and light.</param>
    /// <param name="piece">What is drawn.</param>
    /// <param name="around">From where it is seen, in degrees around it. 0 is its front.</param>
    /// <param name="above">How far from above, in degrees.</param>
    public CartoonPainter(CartoonFigureFile file, CartoonPiece piece, float around, float above)
    {
        this.file = file;
        this.piece = piece;
        pointsPerUnit = file.PixelsPerUnit * PointsPerPixel;
        margin = (int)MathF.Ceiling(file.Lines.Outside) + 1;

        // The piece hangs still on the standing figure, and the viewer walks around it.
        ViewDirections own = PartViews.GetDirections(around, above);
        rightOnPicture = Vector3.Transform(own.Right, piece.Hangs.Turn);
        towardViewer = Vector3.Transform(own.Toward, piece.Hangs.Turn);
        upOnPicture = Vector3.Transform(own.Up, piece.Hangs.Turn);
        Vector2 light = piece.Entry.IsLitFromFront == true ? LightFromFront : new Vector2(file.Light.From[0], file.Light.From[1]);
        towardLight = Vector3.Normalize((upOnPicture * light.X) + (towardViewer * light.Y));
    }

    /// <summary>Draws the piece and its dark shape, each just as large as it needs to be.</summary>
    public (CartoonPicture Inside, CartoonPicture Line) Draw()
    {
        // All of it is in this circle, seen from any side.
        Sphere bounds = piece.Bounds;
        float radius = bounds.Radius + (margin / file.PixelsPerUnit);
        Vector2 middle = FindOnPicture(bounds.Center);
        int size = (int)MathF.Ceiling(2f * radius * file.PixelsPerUnit);

        // The place on which it hangs lies on a corner between pixels, so that mirrored pictures fit exactly.
        int hangsX = (int)MathF.Round((radius - middle.X) * file.PixelsPerUnit);
        int hangsY = (int)MathF.Round((radius + middle.Y) * file.PixelsPerUnit);
        Vector2 hangs = new Vector2(hangsX, hangsY) * PointsPerPixel;

        SeenPoint[,] points = Look(size * PointsPerPixel, hangs);
        (bool[,] isEdgeOutside, bool[,] isEdgeInside) = FindEdges(points);
        return (
            new CartoonPicture(Shrink(DrawInside(points, isEdgeOutside, isEdgeInside, hangs), size), hangsX, hangsY).Crop(),
            new CartoonPicture(Shrink(DrawDarkShape(points, isEdgeOutside), size), hangsX, hangsY).Crop());
    }

    /// <summary>Gives a place on the picture, seen from where the piece hangs.</summary>
    private Vector2 FindOnPicture(Vector3 place)
    {
        Vector3 fromHere = place - piece.Hangs.Place;
        return new Vector2(Vector3.Dot(fromHere, rightOnPicture), Vector3.Dot(fromHere, upOnPicture));
    }

    private SeenPoint[,] Look(int size, Vector2 hangs)
    {
        SeenPoint[,] points = new SeenPoint[size, size];

        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 place = new Vector2(x + 0.5f - hangs.X, hangs.Y - y - 0.5f) / pointsPerUnit;
                points[x, y] = LookAlong(piece.Hangs.Place + (rightOnPicture * place.X) + (upOnPicture * place.Y));
            }
        });

        return points;
    }

    private SeenPoint LookAlong(Vector3 throughPlace)
    {
        // Begins just before the ball around the piece, and ends behind it.
        Sphere bounds = piece.Bounds;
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

        foreach (SolidCartoonPart part in piece.Parts)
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
        CartoonLight light = file.Light;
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

    private (bool[,] Outside, bool[,] Inside) FindEdges(SeenPoint[,] points)
    {
        int size = points.GetLength(0);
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

        return (isEdgeOutside, isEdgeInside);
    }

    /// <summary>The line at the edge shows where the piece lies in front of another one.</summary>
    private Color[,] DrawInside(SeenPoint[,] points, bool[,] isEdgeOutside, bool[,] isEdgeInside, Vector2 hangs)
    {
        float width = file.Lines.Inside * PointsPerPixel;
        bool[,] isLineAtEdge = Widen(RemoveOpenPlaces(isEdgeOutside, hangs), width * EdgeShare);
        bool[,] isLineInside = Widen(isEdgeInside, width / 2f);
        return Paint(points, (x, y) => points[x, y].IsSeen && (isLineAtEdge[x, y] || isLineInside[x, y]), hasColors: true);
    }

    /// <summary>The line around the figure lies outside of it, so that it never makes thin parts thinner.</summary>
    private Color[,] DrawDarkShape(SeenPoint[,] points, bool[,] isEdgeOutside)
    {
        bool[,] isLine = Widen(isEdgeOutside, file.Lines.Outside * PointsPerPixel);
        return Paint(points, (x, y) => points[x, y].IsSeen || isLine[x, y], hasColors: false);
    }

    private Color[,] Paint(SeenPoint[,] points, Func<int, int, bool> isLine, bool hasColors)
    {
        int size = points.GetLength(0);
        Color[,] colors = new Color[size, size];
        Color nothing = file.Lines.Color with { Alpha = 0f };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                colors[x, y] = isLine(x, y) ? file.Lines.Color : hasColors && points[x, y].IsSeen ? points[x, y].Color : nothing;
            }
        }

        return colors;
    }

    /// <summary>Where another piece goes on, such as at an elbow, a line would cut the arm in two.</summary>
    private bool[,] RemoveOpenPlaces(bool[,] isEdge, Vector2 hangs)
    {
        int size = isEdge.GetLength(0);
        bool[,] left = (bool[,])isEdge.Clone();
        (Vector2 Place, float Radius)[] open = [.. piece.OpenPlaces.Select(ball => (FindOnPicture(ball.Center), ball.Radius))];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 place = new Vector2(x + 0.5f - hangs.X, hangs.Y - y - 0.5f) / pointsPerUnit;
                left[x, y] &= !open.Any(ball => Vector2.Distance(place, ball.Place) < ball.Radius);
            }
        }

        return left;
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
            && (point.Joint != other.Joint || MathF.Abs(point.Height - other.Height) > file.Lines.DepthForLine))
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
            : file.Lines.Color with { Alpha = 0f };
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

/// <summary>A drawn piece and the place in its picture on which it hangs.</summary>
/// <param name="Image">The picture.</param>
/// <param name="HangsX">That place, in pixels from the left. It can be outside of the picture.</param>
/// <param name="HangsY">The same from the top.</param>
internal sealed record CartoonPicture(Image Image, int HangsX, int HangsY)
{
    /// <summary>Lays another picture over this one, with both hanging on the same place. It must not be larger.</summary>
    public CartoonPicture Cover(CartoonPicture other)
    {
        Image both = new(Image.Width, Image.Height);

        for (int y = 0; y < both.Height; y++)
        {
            for (int x = 0; x < both.Width; x++)
            {
                (int otherX, int otherY) = (x - HangsX + other.HangsX, y - HangsY + other.HangsY);
                bool isInside = otherX >= 0 && otherX < other.Image.Width && otherY >= 0 && otherY < other.Image.Height;
                both.SetPixel(x, y, Mix(Image.GetPixel(x, y), isInside ? other.Image.GetPixel(otherX, otherY) : default));
            }
        }

        return this with { Image = both };
    }

    /// <summary>Gives the color of a pixel that covers another one, also when both are partly see-through.</summary>
    private static Color Mix(Color below, Color above)
    {
        float alpha = above.Alpha + (below.Alpha * (1f - above.Alpha));

        if (alpha <= 0f)
        {
            return below;
        }

        float share = above.Alpha / alpha;
        return new Color(
            float.Lerp(below.Red, above.Red, share), float.Lerp(below.Green, above.Green, share), float.Lerp(below.Blue, above.Blue, share), alpha);
    }

    /// <summary>
    /// Makes a picture smaller that has only one color. The place on which it hangs stays on a corner between pixels, so empty pixels are added where that
    /// needs them.
    /// </summary>
    /// <param name="times">How many times smaller it gets.</param>
    public CartoonPicture Shrink(int times)
    {
        int emptyLeft = FindMissing(-HangsX, times);
        int emptyTop = FindMissing(-HangsY, times);
        Image small = new((Image.Width + emptyLeft + times - 1) / times, (Image.Height + emptyTop + times - 1) / times);

        for (int y = 0; y < small.Height; y++)
        {
            for (int x = 0; x < small.Width; x++)
            {
                small.SetPixel(x, y, Image.GetPixel(0, 0) with { Alpha = FindAverageAlpha((x * times) - emptyLeft, (y * times) - emptyTop, times) });
            }
        }

        return new CartoonPicture(small, (HangsX + emptyLeft) / times, (HangsY + emptyTop) / times);
    }

    /// <summary>Gives how many pixels must be added in front of a place, so that it lies on a corner of the smaller picture.</summary>
    private static int FindMissing(int place, int times)
    {
        return ((place % times) + times) % times;
    }

    private float FindAverageAlpha(int left, int top, int size)
    {
        float sum = 0f;

        for (int y = Math.Max(top, 0); y < Math.Min(top + size, Image.Height); y++)
        {
            for (int x = Math.Max(left, 0); x < Math.Min(left + size, Image.Width); x++)
            {
                sum += Image.GetPixel(x, y).Alpha;
            }
        }

        return sum / (size * size);
    }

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

        return new CartoonPicture(cropped, HangsX - left, HangsY - top);
    }
}
