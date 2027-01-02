// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.CartoonArt;

/// <summary>
/// Draws shapes from one side: flat tones, with thin dark lines at their edge and between them. A second picture is their dark shape, which is a little
/// larger. Those of all pieces of a figure together make the line around it. It follows the line of sight of each point to the first shape that it meets.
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

    /// <summary>So many points beside each other look only for the parts that are near all of them, in each direction. Most parts are far away.</summary>
    private const int PointsPerBlock = 16;

    /// <summary>A shadow begins so far above the ground, or the ground itself would throw it.</summary>
    private const float ShadowStart = 0.1f;

    private readonly CartoonLook look;
    private readonly CartoonSight sight;
    private readonly IReadOnlyList<SolidCartoonPart> parts;
    private readonly SolidCartoonPart[] allParts;
    private readonly IReadOnlyList<Sphere> openPlaces;
    private readonly Sphere bounds;
    private readonly float pointsPerUnit;
    private readonly int margin;

    /// <param name="look">Its size, lines and tones.</param>
    /// <param name="sight">From where it is seen, and from where the light comes.</param>
    /// <param name="parts">The shapes.</param>
    /// <param name="openPlaces">Where the edge has no line.</param>
    public CartoonPainter(CartoonLook look, CartoonSight sight, IReadOnlyList<SolidCartoonPart> parts, IReadOnlyList<Sphere>? openPlaces = null)
    {
        this.look = look;
        this.sight = sight;
        this.parts = parts;
        allParts = [.. parts];
        this.openPlaces = openPlaces ?? [];
        bounds = parts.Select(part => part.Shape.Bounds).Aggregate((all, next) => all.Hold(next));
        pointsPerUnit = look.PixelsPerUnit * PointsPerPixel;
        margin = (int)MathF.Ceiling(look.Lines.Outside) + 1;
    }

    /// <summary>Draws the shapes, their dark shape and, when they stand on the ground, their shadow. Each picture is just as large as it needs to be.</summary>
    public CartoonDrawing Draw()
    {
        // All of it is in this circle, seen from any side.
        float radius = bounds.Radius + (margin / look.PixelsPerUnit);
        Vector2 middle = FindOnPicture(bounds.Center);
        int size = (int)MathF.Ceiling(2f * radius * look.PixelsPerUnit);

        // The place on which it hangs lies on a corner between pixels, so that mirrored pictures fit exactly.
        CartoonDrawing drawing = Draw(new PixelWindow(
            -(int)MathF.Round((radius - middle.X) * look.PixelsPerUnit), -(int)MathF.Round((radius + middle.Y) * look.PixelsPerUnit), size, size));
        return new CartoonDrawing(drawing.Inside.Crop(), drawing.Line.Crop(), drawing.Shadow);
    }

    /// <summary>Draws what can be seen in a part of the picture.</summary>
    /// <param name="window">That part. The lines at its own edge are not complete, so it has to be a little larger than what is needed.</param>
    public CartoonDrawing Draw(PixelWindow window)
    {
        Vector2 hangs = new Vector2(-window.Left, -window.Top) * PointsPerPixel;
        SeenPoint[,] points = Look(window.Width * PointsPerPixel, window.Height * PointsPerPixel, hangs);
        (bool[,] isEdgeOutside, bool[,] isEdgeInside) = FindEdges(points);
        return new CartoonDrawing(
            CreatePicture(DrawInside(points, isEdgeOutside, isEdgeInside, hangs), window),
            CreatePicture(DrawDarkShape(points, isEdgeOutside), window),
            sight.Ground is null ? null : CreatePicture(DrawShadow(points, sight.Ground), window));
    }

    private CartoonPicture CreatePicture(Color[,] colors, PixelWindow window)
    {
        return new CartoonPicture(Shrink(colors, window.Width, window.Height), -window.Left, -window.Top);
    }

    /// <summary>Gives a place on the picture, seen from where the piece hangs.</summary>
    private Vector2 FindOnPicture(Vector3 place)
    {
        Vector3 fromHere = place - sight.From;
        return new Vector2(Vector3.Dot(fromHere, sight.Directions.Right), Vector3.Dot(fromHere, sight.Directions.Up));
    }

    private SeenPoint[,] Look(int width, int height, Vector2 hangs)
    {
        SeenPoint[,] points = new SeenPoint[width, height];
        int blocksWide = (width + PointsPerBlock - 1) / PointsPerBlock;
        int blocksHigh = (height + PointsPerBlock - 1) / PointsPerBlock;
        Parallel.For(0, blocksWide * blocksHigh, block => LookAtBlock(points, block % blocksWide * PointsPerBlock, block / blocksWide * PointsPerBlock, hangs));
        return points;
    }

    private void LookAtBlock(SeenPoint[,] points, int left, int top, Vector2 hangs)
    {
        Vector3 middle = FindPlace(left + (PointsPerBlock / 2), top + (PointsPerBlock / 2), hangs);
        Vector3 corner = FindPlace(left, top, hangs);
        Vector3 otherCorner = FindPlace(left + PointsPerBlock, top, hangs);
        SolidCartoonPart[] seen = FindNear(middle, sight.Directions.Toward, Vector3.Distance(middle, corner));
        SolidCartoonPart[] shading = [];

        if (sight.Ground is not null)
        {
            Vector3 ground = FindOnGround(middle);
            float reach = MathF.Max(Vector3.Distance(ground, FindOnGround(corner)), Vector3.Distance(ground, FindOnGround(otherCorner)));
            shading = FindNear(ground, Vector3.Normalize(sight.Ground.TowardSun), reach);
        }

        for (int y = top; y < Math.Min(top + PointsPerBlock, points.GetLength(1)); y++)
        {
            for (int x = left; x < Math.Min(left + PointsPerBlock, points.GetLength(0)); x++)
            {
                Vector3 throughPlace = FindPlace(x + 0.5f, y + 0.5f, hangs);
                points[x, y] = LookAlong(throughPlace, seen) with { IsInShadow = sight.Ground is not null && IsInShadow(throughPlace, sight.Ground, shading) };
            }
        }
    }

    /// <summary>Gives a place in space that is seen at a point.</summary>
    private Vector3 FindPlace(float x, float y, Vector2 hangs)
    {
        Vector2 place = new Vector2(x - hangs.X, hangs.Y - y) / pointsPerUnit;
        return sight.From + (sight.Directions.Right * place.X) + (sight.Directions.Up * place.Y);
    }

    /// <summary>
    /// Finds the parts that a line can meet, or one beside it. Without ground it gives all of them: figures have few parts, and a line of sight
    /// that skips some takes other steps, which would change a pixel here and there in every picture that games already have.
    /// </summary>
    /// <param name="place">A place on the line.</param>
    /// <param name="direction">Where it goes. Its length is 1.</param>
    /// <param name="reach">How far the others are from it at most.</param>
    private SolidCartoonPart[] FindNear(Vector3 place, Vector3 direction, float reach)
    {
        return sight.Ground is null
            ? allParts
            : [.. parts.Where(part => Vector3.Cross(part.Shape.Bounds.Center - place, direction).Length() <= part.Shape.Bounds.Radius + reach + NearEnough)];
    }

    private SeenPoint LookAlong(Vector3 throughPlace, SolidCartoonPart[] near)
    {
        // Begins just before the ball around the piece, and ends behind it or on the ground.
        Vector3 towardViewer = sight.Directions.Toward;
        float middle = Vector3.Dot(bounds.Center - throughPlace, towardViewer);
        float height = middle + bounds.Radius;
        float end = MathF.Max(middle - bounds.Radius, sight.Ground is null ? float.MinValue : FindGround(throughPlace));

        for (int step = 0; step < MostStepsOfASight && height > end && near.Length > 0; step++)
        {
            Vector3 place = throughPlace + (towardViewer * height);
            (float distance, SolidCartoonPart? part) = FindNearest(place, near);

            if (part is not null && distance < NearEnough)
            {
                return SeePart(part, place, height);
            }

            height -= MathF.Max(distance * CarefulShare, NearEnough / 2f);
        }

        return SeenPoint.Nothing;
    }

    /// <summary>Gives how near the ground is to the viewer on a line of sight.</summary>
    private float FindGround(Vector3 throughPlace)
    {
        return -throughPlace.Y / sight.Directions.Toward.Y;
    }

    private Vector3 FindOnGround(Vector3 throughPlace)
    {
        return throughPlace + (sight.Directions.Toward * FindGround(throughPlace));
    }

    /// <summary>Says whether something is between the sun and the ground on a line of sight, also where something hides that ground.</summary>
    private bool IsInShadow(Vector3 throughPlace, CartoonGround ground, SolidCartoonPart[] near)
    {
        Vector3 place = FindOnGround(throughPlace);
        Vector3 towardSun = Vector3.Normalize(ground.TowardSun);
        float middle = Vector3.Dot(bounds.Center - place, towardSun);
        float way = MathF.Max(middle - bounds.Radius, ShadowStart);

        for (int step = 0; step < MostStepsOfASight && way < middle + bounds.Radius && near.Length > 0; step++)
        {
            float distance = FindNearest(place + (towardSun * way), near).Distance;

            if (distance < NearEnough)
            {
                return true;
            }

            way += MathF.Max(distance * CarefulShare, NearEnough / 2f);
        }

        return false;
    }

    private static (float Distance, SolidCartoonPart? Part) FindNearest(Vector3 place, SolidCartoonPart[] near)
    {
        float nearest = float.MaxValue;
        SolidCartoonPart? nearestPart = null;

        foreach (SolidCartoonPart part in near)
        {
            // Many parts are far away, and their bounds say that much faster.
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
        float brightness = Vector3.Dot(normal, sight.TowardLight) + part.Lighter;
        CartoonTone tone = brightness >= look.LightFrom ? CartoonTone.Light
            : brightness < look.DarkBelow ? CartoonTone.Dark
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
        (int width, int height) = (points.GetLength(0), points.GetLength(1));
        bool[,] isEdgeOutside = new bool[width, height];
        bool[,] isEdgeInside = new bool[width, height];

        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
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
        float width = look.Lines.Inside * PointsPerPixel;
        bool[,] isLineAtEdge = Widen(RemoveOpenPlaces(isEdgeOutside, hangs), width * EdgeShare);
        bool[,] isLineInside = Widen(isEdgeInside, width / 2f);
        return Paint(points, (x, y) => points[x, y].IsSeen && (isLineAtEdge[x, y] || isLineInside[x, y]), hasColors: true);
    }

    /// <summary>The line around the figure lies outside of it, so that it never makes thin parts thinner.</summary>
    private Color[,] DrawDarkShape(SeenPoint[,] points, bool[,] isEdgeOutside)
    {
        bool[,] isLine = Widen(isEdgeOutside, look.Lines.Outside * PointsPerPixel);
        return Paint(points, (x, y) => points[x, y].IsSeen || isLine[x, y], hasColors: false);
    }

    private Color[,] DrawShadow(SeenPoint[,] points, CartoonGround ground)
    {
        Color nothing = ground.Shadow with { Alpha = 0f };
        Color[,] colors = new Color[points.GetLength(0), points.GetLength(1)];

        for (int y = 0; y < colors.GetLength(1); y++)
        {
            for (int x = 0; x < colors.GetLength(0); x++)
            {
                colors[x, y] = points[x, y].IsInShadow ? ground.Shadow : nothing;
            }
        }

        return colors;
    }

    private Color[,] Paint(SeenPoint[,] points, Func<int, int, bool> isLine, bool hasColors)
    {
        Color[,] colors = new Color[points.GetLength(0), points.GetLength(1)];
        Color nothing = look.Lines.Color with { Alpha = 0f };

        for (int y = 0; y < colors.GetLength(1); y++)
        {
            for (int x = 0; x < colors.GetLength(0); x++)
            {
                colors[x, y] = isLine(x, y) ? look.Lines.Color : hasColors && points[x, y].IsSeen ? points[x, y].Color : nothing;
            }
        }

        return colors;
    }

    /// <summary>Where another piece goes on, such as at an elbow, a line would cut the arm in two.</summary>
    private bool[,] RemoveOpenPlaces(bool[,] isEdge, Vector2 hangs)
    {
        if (openPlaces.Count == 0)
        {
            return isEdge;
        }

        bool[,] left = (bool[,])isEdge.Clone();
        (Vector2 Place, float Radius)[] open = [.. openPlaces.Select(ball => (FindOnPicture(ball.Center), ball.Radius))];

        for (int y = 0; y < isEdge.GetLength(1); y++)
        {
            for (int x = 0; x < isEdge.GetLength(0); x++)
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
            && (point.Joint != other.Joint || MathF.Abs(point.Height - other.Height) > look.Lines.DepthForLine))
        {
            isEdgeInside[x, y] = true;
        }
    }

    /// <summary>Marks everything that is at most that far from a marked point.</summary>
    private static bool[,] Widen(bool[,] isMarked, float distance)
    {
        (int width, int height) = (isMarked.GetLength(0), isMarked.GetLength(1));
        bool[,] isWide = new bool[width, height];

        if (distance <= 0f)
        {
            return isWide;
        }

        int reach = (int)MathF.Ceiling(distance);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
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
        (int lastX, int lastY) = (isWide.GetLength(0) - 1, isWide.GetLength(1) - 1);

        for (int y = Math.Max(middleY - reach, 0); y <= Math.Min(middleY + reach, lastY); y++)
        {
            for (int x = Math.Max(middleX - reach, 0); x <= Math.Min(middleX + reach, lastX); x++)
            {
                float acrossSquared = ((x - middleX) * (x - middleX)) + ((y - middleY) * (y - middleY));
                isWide[x, y] |= acrossSquared <= distance * distance;
            }
        }
    }

    private static Image Shrink(Color[,] colors, int width, int height)
    {
        Image image = new(width, height);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image.SetPixel(x, y, FindAverage(colors, x * PointsPerPixel, y * PointsPerPixel));
            }
        }

        return image;
    }

    /// <summary>See-through points add no color, or edges would get the color of nothing.</summary>
    private static Color FindAverage(Color[,] colors, int left, int top)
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
            : colors[left, top];
    }

    /// <summary>What a line of sight meets.</summary>
    /// <param name="Color">The color there.</param>
    /// <param name="Joint">Which parts it belongs to. Below 0, there is nothing.</param>
    /// <param name="Height">How near it is to the viewer.</param>
    /// <param name="IsInShadow">Whether the sun does not come to the ground there.</param>
    private readonly record struct SeenPoint(Color Color, int Joint, float Height, bool IsInShadow = false)
    {
        public static SeenPoint Nothing => new(default, -1, 0f);

        public bool IsSeen => Joint >= 0;
    }
}

/// <summary>How everything in a picture looks.</summary>
/// <param name="PixelsPerUnit">How many pixels are as long as 1 in the file.</param>
/// <param name="Lines">The dark lines.</param>
/// <param name="LightFrom">A surface that gets at least this much light shows the light tone.</param>
/// <param name="DarkBelow">A surface that gets less than this shows the dark tone.</param>
internal sealed record CartoonLook(float PixelsPerUnit, CartoonLines Lines, float LightFrom, float DarkBelow)
{
    /// <summary>Reads how a figure looks.</summary>
    public static CartoonLook From(CartoonFigureFile file)
    {
        return new CartoonLook(file.PixelsPerUnit, file.Lines, file.Light.LightFrom, file.Light.DarkBelow);
    }
}

/// <summary>From where something is seen.</summary>
/// <param name="From">The place that the picture is drawn around.</param>
/// <param name="Directions">The ways to the viewer, and to the right and up on the picture.</param>
/// <param name="TowardLight">The way to the light that decides which tone shows, with a length of 1.</param>
/// <param name="Ground">The ground at height 0, which hides what is below it, or null without one.</param>
internal sealed record CartoonSight(Vector3 From, ViewDirections Directions, Vector3 TowardLight, CartoonGround? Ground = null)
{
    /// <summary>The light for something that turns a lot: a little from above, and most of it from the viewer.</summary>
    private static readonly Vector2 LightFromFront = new(0.3f, 1f);

    /// <summary>Finds out how the viewer sees a piece of a figure. The piece hangs still on the standing figure, and the viewer walks around it.</summary>
    /// <param name="file">The figure, for its light.</param>
    /// <param name="piece">The piece.</param>
    /// <param name="around">From where it is seen, in degrees around it. 0 is its front.</param>
    /// <param name="above">How far from above, in degrees.</param>
    public static CartoonSight Find(CartoonFigureFile file, CartoonPiece piece, float around, float above)
    {
        ViewDirections own = JointedPictures.GetDirections(around, above);
        ViewDirections turned = new(
            Vector3.Transform(own.Toward, piece.Hangs.Turn), Vector3.Transform(own.Right, piece.Hangs.Turn), Vector3.Transform(own.Up, piece.Hangs.Turn));
        Vector2 light = piece.Entry.IsLitFromFront == true ? LightFromFront : new Vector2(file.Light.From[0], file.Light.From[1]);
        return new CartoonSight(piece.Hangs.Place, turned, Vector3.Normalize((turned.Up * light.X) + (turned.Toward * light.Y)));
    }
}

/// <summary>The ground below things, on which their shadows fall.</summary>
/// <param name="TowardSun">The way to the sun. It can be another one than the way to the light, because shadows look best beside a thing and not behind it.</param>
/// <param name="Shadow">The color of a shadow. It is a little see-through.</param>
internal sealed record CartoonGround(Vector3 TowardSun, Color Shadow);

/// <summary>A part of a picture, in pixels from the place on which the drawn piece hangs. X counts to the right and Y down.</summary>
internal readonly record struct PixelWindow(int Left, int Top, int Width, int Height);

/// <summary>What the painter makes. All three hang on the same place.</summary>
/// <param name="Inside">The shapes with the lines between them.</param>
/// <param name="Line">Their dark shape, which is a little larger.</param>
/// <param name="Shadow">Their shadow on the ground, or null without ground.</param>
internal sealed record CartoonDrawing(CartoonPicture Inside, CartoonPicture Line, CartoonPicture? Shadow);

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

    /// <summary>Gives a picture of the same size in which only some of the pixels are left.</summary>
    /// <param name="isKept">Says whether a pixel stays, by its place from where the piece hangs. X counts to the right and Y down.</param>
    public CartoonPicture Keep(Func<int, int, bool> isKept)
    {
        Image kept = new(Image.Width, Image.Height);

        for (int y = 0; y < kept.Height; y++)
        {
            for (int x = 0; x < kept.Width; x++)
            {
                Color color = Image.GetPixel(x, y);
                kept.SetPixel(x, y, isKept(x - HangsX, y - HangsY) ? color : color with { Alpha = 0f });
            }
        }

        return this with { Image = kept };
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
