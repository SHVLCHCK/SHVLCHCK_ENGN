// 261230_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>The small signs on controls.</summary>
internal enum Sign
{
    Check,
    ArrowDown,
    ArrowRight,
    Cross,
    Magnifier,
    Info,
}

/// <summary>Round corners, circles and signs, painted once for the size in which they are used, so that their edges are sharp.</summary>
internal sealed class Shapes : IDisposable
{
    /// <summary>How many places in each direction are looked at to find how much of a pixel is covered.</summary>
    private const int Fineness = 8;

    private const int WhiteSize = 4;

    /// <summary>How many steps the pictures have that fade out. The graphics card fills in what is between two steps.</summary>
    private const int FadeSteps = 256;

    private readonly PixelRegion[] signs = new PixelRegion[Enum.GetValues<Sign>().Length];
    private readonly SpriteSheet? sheet;

    /// <param name="graphics">The graphics card, or null when nothing will be drawn.</param>
    /// <param name="sizes">The sizes in pixels.</param>
    public Shapes(GraphicsDevice? graphics, ShapeSizes sizes)
    {
        Sizes = sizes;
        int discSize = 2 * sizes.CornerRadius;
        int knobSize = sizes.KnobSize;
        int focusSize = 2 * (sizes.CornerRadius + sizes.FocusWidth);
        int width = Math.Max(FadeSteps + 1, (sizes.SignSize + 1) * signs.Length);
        int height = WhiteSize + discSize + discSize + focusSize + knobSize + sizes.SignSize + 12;
        Image image = new(width + 3, Math.Max(height, FadeSteps));

        int top = 0;
        Paint(image, new PixelRegion(0, 0, WhiteSize, WhiteSize), _ => true);

        // The inner part, so that nothing beside it shines in.
        White = new PixelRegion(1, 1, WhiteSize - 2, WhiteSize - 2);
        top += WhiteSize + 1;

        FadeRight = new PixelRegion(0, top, FadeSteps, 1);
        FadeUp = new PixelRegion(width + 1, 0, 1, FadeSteps);
        PaintFades(image, top, width + 1);
        top += 3;

        Corner = new PixelRegion(0, top, discSize, discSize);
        Paint(image, Corner, place => place.Length() <= sizes.CornerRadius);
        top += discSize + 1;

        LineCorner = new PixelRegion(0, top, discSize, discSize);
        Paint(image, LineCorner, place => IsBetween(place.Length(), sizes.CornerRadius - sizes.LineWidth, sizes.CornerRadius));
        top += discSize + 1;

        FocusCorner = new PixelRegion(0, top, focusSize, focusSize);
        Paint(image, FocusCorner, place => IsBetween(place.Length(), sizes.CornerRadius, sizes.CornerRadius + sizes.FocusWidth));
        top += focusSize + 1;

        Knob = new PixelRegion(0, top, knobSize, knobSize);
        Paint(image, Knob, place => place.Length() <= knobSize / 2f);
        top += knobSize + 1;

        foreach (Sign sign in Enum.GetValues<Sign>())
        {
            PixelRegion region = new((int)sign * (sizes.SignSize + 1), top, sizes.SignSize, sizes.SignSize);
            signs[(int)sign] = region;
            Paint(image, region, place => IsInSign(sign, place / (sizes.SignSize / 2f)));
        }

        sheet = graphics is null ? null : new SpriteSheet(graphics.CreateTexture(image), pixelsPerUnit: 1f);
    }

    public ShapeSizes Sizes { get; }

    /// <summary>One color without an edge.</summary>
    public PixelRegion White { get; }

    /// <summary>Covered on the left, and see-through on the right.</summary>
    public PixelRegion FadeRight { get; }

    /// <summary>Covered at the bottom, and see-through at the top.</summary>
    public PixelRegion FadeUp { get; }

    /// <summary>A disc. Each quarter of it is a corner of a box.</summary>
    public PixelRegion Corner { get; }

    /// <summary>A ring for the corners of a line around a box.</summary>
    public PixelRegion LineCorner { get; }

    /// <summary>A ring for the line around the control that the keyboard steers.</summary>
    public PixelRegion FocusCorner { get; }

    /// <summary>The knob of a slider.</summary>
    public PixelRegion Knob { get; }

    public SpriteSheet Sheet => sheet ?? throw new InvalidOperationException(
        "The controls were made without a graphics card, so they cannot be drawn. Give the ToolScreen the graphics card.");

    public PixelRegion Find(Sign sign)
    {
        return signs[(int)sign];
    }

    public void Dispose()
    {
        sheet?.Texture.Dispose();
    }

    private static bool IsBetween(float value, float least, float most)
    {
        return value >= least && value <= most;
    }

    /// <summary>Says whether a place belongs to a sign. The sign reaches from -1 to 1, and Y points down.</summary>
    private static bool IsInSign(Sign sign, Vector2 place)
    {
        return sign switch
        {
            Sign.Check => IsNearLine(place, new(-0.7f, 0.05f), new(-0.2f, 0.55f), 0.17f)
                || IsNearLine(place, new(-0.2f, 0.55f), new(0.7f, -0.5f), 0.17f),
            Sign.ArrowDown => IsNearLine(place, new(-0.55f, -0.25f), new(0f, 0.3f), 0.14f)
                || IsNearLine(place, new(0f, 0.3f), new(0.55f, -0.25f), 0.14f),
            Sign.ArrowRight => IsNearLine(place, new(-0.25f, -0.55f), new(0.3f, 0f), 0.14f)
                || IsNearLine(place, new(0.3f, 0f), new(-0.25f, 0.55f), 0.14f),
            Sign.Cross => IsNearLine(place, new(-0.45f, -0.45f), new(0.45f, 0.45f), 0.13f)
                || IsNearLine(place, new(-0.45f, 0.45f), new(0.45f, -0.45f), 0.13f),
            Sign.Info => IsBetween(place.Length(), 0.8f, 1f)
                || Vector2.Distance(place, new(0f, -0.4f)) <= 0.14f
                || IsNearLine(place, new(0f, -0.08f), new(0f, 0.45f), 0.12f),
            _ => IsBetween((place - new Vector2(-0.2f, -0.2f)).Length(), 0.4f, 0.62f)
                || IsNearLine(place, new(0.25f, 0.25f), new(0.75f, 0.75f), 0.14f),
        };
    }

    private static bool IsNearLine(Vector2 place, Vector2 from, Vector2 to, float distance)
    {
        Vector2 line = to - from;
        float along = Math.Clamp(Vector2.Dot(place - from, line) / line.LengthSquared(), 0f, 1f);
        return Vector2.Distance(place, from + (along * line)) <= distance;
    }

    private static void PaintFades(Image image, int top, int left)
    {
        for (int step = 0; step < FadeSteps; step++)
        {
            Color color = Color.White with { Alpha = 1f - (step / (FadeSteps - 1f)) };

            // Three equal rows and columns, so that nothing beside them shines in.
            for (int beside = -1; beside <= 1; beside++)
            {
                image.SetPixel(step, top + beside, color);
                image.SetPixel(left + beside, FadeSteps - 1 - step, color);
            }
        }
    }

    /// <summary>Paints a shape in white, with smooth edges. The places that are asked for count from its middle.</summary>
    private static void Paint(Image image, PixelRegion region, Func<Vector2, bool> isInside)
    {
        Vector2 middle = new(region.Width / 2f, region.Height / 2f);

        for (int y = 0; y < region.Height; y++)
        {
            for (int x = 0; x < region.Width; x++)
            {
                int inside = 0;

                for (int place = 0; place < Fineness * Fineness; place++)
                {
                    Vector2 fine = new((place % Fineness) + 0.5f, (place / Fineness) + 0.5f);
                    inside += isInside(new Vector2(x, y) + (fine / Fineness) - middle) ? 1 : 0;
                }

                image.SetPixel(
                    region.X + x, region.Y + y, Color.White with { Alpha = inside / (float)(Fineness * Fineness) });
            }
        }
    }
}

/// <summary>The sizes of the shapes, in whole pixels.</summary>
internal readonly record struct ShapeSizes(int CornerRadius, int LineWidth, int FocusWidth, int KnobSize, int SignSize);
