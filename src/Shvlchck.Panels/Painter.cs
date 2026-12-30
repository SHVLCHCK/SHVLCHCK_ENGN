// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>Which of the two fonts a text has.</summary>
internal enum Lettering
{
    Normal,
    Bold,
    Heading,
}

/// <summary>
/// Remembers in a step what the controls look like, and draws it as often as a picture is needed. So a picture never changes anything, and
/// one that nobody touches makes no garbage.
/// </summary>
internal sealed class Painter
{
    /// <summary>One list for each layer, from the bottom up.</summary>
    private readonly List<List<PaintedThing>> layers = [];

    private List<PaintedThing> things = [];

    /// <summary>How many things will be drawn, for tests.</summary>
    public int Count => layers.Sum(layer => layer.Count);

    /// <summary>What new things can be seen in. Set it before painting.</summary>
    public ScreenArea Clip { get; set; }

    /// <summary>How much of new things can be seen, from 0 to 1.</summary>
    public float Strength { get; set; } = 1f;

    public ToolLook Look { get; private set; } = null!;

    /// <summary>Forgets everything that was painted.</summary>
    public void Begin(ToolLook look, ScreenArea screen)
    {
        Look = look;
        Clip = screen;
        Strength = 1f;

        foreach (List<PaintedThing> layer in layers)
        {
            layer.Clear();
        }

        SetLayer(0);
    }

    /// <summary>Goes to another layer. A higher one covers all lower ones.</summary>
    public void SetLayer(int layer)
    {
        while (layers.Count <= layer)
        {
            layers.Add([]);
        }

        things = layers[layer];
    }

    public void Draw(Frame frame)
    {
        foreach (List<PaintedThing> layer in layers)
        {
            foreach (ref readonly PaintedThing thing in CollectionsMarshal.AsSpan(layer))
            {
                Draw(frame, thing);
            }
        }
    }

    public void AddBox(ScreenArea area, Color color)
    {
        AddShape(Look.Shapes.White, area, color);
    }

    /// <summary>Paints a box with the round corners that all controls have.</summary>
    public void AddRoundBox(ScreenArea area, Color color)
    {
        int radius = FitRadius(area);
        AddCorners(Look.Shapes.Corner, area, radius, radius, color);
        AddBox(new ScreenArea(area.Left + radius, area.Top, area.Width - (2 * radius), radius), color);
        AddBox(new ScreenArea(area.Left, area.Top + radius, area.Width, area.Height - (2 * radius)), color);
        AddBox(new ScreenArea(area.Left + radius, area.Bottom - radius, area.Width - (2 * radius), radius), color);
    }

    /// <summary>Paints the line around a control, on its inner side.</summary>
    public void AddOutline(ScreenArea area, Color color)
    {
        int radius = FitRadius(area);
        AddFrame(Look.Shapes.LineCorner, area, radius, Look.Shapes.Sizes.LineWidth, color);
    }

    /// <summary>Paints the line that shows which control the keyboard steers. It is around the control, and not on it.</summary>
    public void AddFocus(ScreenArea area, Color color)
    {
        int width = Look.Shapes.Sizes.FocusWidth;
        ScreenArea around = area.Shrink(-width);
        AddFrame(Look.Shapes.FocusCorner, around, Look.Shapes.Sizes.CornerRadius + width, width, color);
    }

    public void AddKnob(Vector2 center, Color color)
    {
        AddAround(Look.Shapes.Knob, center, color);
    }

    public void AddSign(Sign sign, Vector2 center, Color color)
    {
        AddAround(Look.Shapes.Find(sign), center, color);
    }

    /// <summary>Paints a color that is full on the left and gone on the right, or full at the bottom and gone at the top.</summary>
    public void AddFade(ScreenArea area, Color color, bool isUpward)
    {
        AddShape(isUpward ? Look.Shapes.FadeUp : Look.Shapes.FadeRight, area, color);
    }

    public void AddText(
        string content,
        Vector2 place,
        Color color,
        Lettering lettering = Lettering.Normal,
        TextAlignment alignment = TextAlignment.Left,
        float? wrapWidth = null)
    {
        if (content.Length == 0 || Clip.IsEmpty)
        {
            return;
        }

        // Letters are sharp only at whole pixels.
        float width = alignment == TextAlignment.Left ? 0f : Look.MeasureWidth(content, lettering);
        float left = alignment switch
        {
            TextAlignment.Center => place.X - (width / 2f),
            TextAlignment.Right => place.X - width,
            _ => place.X,
        };
        things.Add(new PaintedThing(
            default,
            new ScreenArea(MathF.Round(left), MathF.Round(place.Y), 0f, 0f),
            Fade(color),
            Clip,
            content,
            lettering,
            wrapWidth,
            default));
    }

    /// <summary>Remembers a picture of the program.</summary>
    public void AddSprite(in Sprite sprite)
    {
        things.Add(new PaintedThing(default, default, Fade(sprite.Tint), Clip, null, default, null, sprite));
    }

    private void Draw(Frame frame, in PaintedThing thing)
    {
        if (thing.Content is string content)
        {
            Font font = Look.FindFont(thing.Lettering);
            frame.DrawOnScreen(new Text(font, content)
            {
                Position = new Vector3(thing.Area.Left, thing.Area.Top, 0f),
                LineHeight = Look.FindLineHeight(thing.Lettering),
                Color = thing.Color,
                Clip = thing.Clip,
                WrapWidth = thing.WrapWidth,
            });
        }
        else if (thing.Sprite.Sheet is not null)
        {
            frame.DrawOnScreen(thing.Sprite with { Tint = thing.Color }, thing.Clip);
        }
        else
        {
            frame.DrawOnScreen(
                new Sprite(Look.Shapes.Sheet)
                {
                    Region = thing.Region,
                    Position = new Vector3(thing.Area.Center, 0f),
                    Size = new Vector2(thing.Area.Width, thing.Area.Height),
                    Tint = thing.Color,
                },
                thing.Clip);
        }
    }

    private void AddShape(PixelRegion region, ScreenArea area, Color color)
    {
        if (!area.Intersect(Clip).IsEmpty)
        {
            things.Add(new PaintedThing(region, area, Fade(color), Clip, null, default, null, default));
        }
    }

    private void AddAround(PixelRegion region, Vector2 center, Color color)
    {
        float left = MathF.Round(center.X - (region.Width / 2f));
        float top = MathF.Round(center.Y - (region.Height / 2f));
        AddShape(region, new ScreenArea(left, top, region.Width, region.Height), color);
    }

    private void AddFrame(PixelRegion ring, ScreenArea area, int radius, int width, Color color)
    {
        if (width == 0)
        {
            return;
        }

        int corner = Math.Max(radius, width);
        AddCorners(ring, area, radius, corner, color);
        AddBox(new ScreenArea(area.Left + corner, area.Top, area.Width - (2 * corner), width), color);
        AddBox(new ScreenArea(area.Left + corner, area.Bottom - width, area.Width - (2 * corner), width), color);
        AddBox(new ScreenArea(area.Left, area.Top + corner, width, area.Height - (2 * corner)), color);
        AddBox(new ScreenArea(area.Right - width, area.Top + corner, width, area.Height - (2 * corner)), color);
    }

    /// <summary>Paints the four corners, each with a quarter of a round shape, or with a small box when nothing is round.</summary>
    private void AddCorners(PixelRegion round, ScreenArea area, int radius, int size, Color color)
    {
        for (int corner = 0; corner < 4; corner++)
        {
            bool isRight = (corner & 1) != 0;
            bool isBottom = (corner & 2) != 0;
            ScreenArea place = new(isRight ? area.Right - size : area.Left, isBottom ? area.Bottom - size : area.Top, size, size);

            // A small control has smaller corners, which show the outer part of the round shape.
            PixelRegion quarter = new(
                isRight ? round.X + round.Width - radius : round.X, isBottom ? round.Y + round.Height - radius : round.Y, radius, radius);
            AddShape(radius == 0 ? Look.Shapes.White : quarter, place, color);
        }
    }

    private int FitRadius(ScreenArea area)
    {
        return Math.Min(Look.Shapes.Sizes.CornerRadius, (int)(Math.Min(area.Width, area.Height) / 2f));
    }

    private Color Fade(Color color)
    {
        return color with { Alpha = color.Alpha * Strength };
    }

    /// <summary>A shape, a text or a picture of the program. Only one of them is set.</summary>
    private readonly record struct PaintedThing(
        PixelRegion Region,
        ScreenArea Area,
        Color Color,
        ScreenArea Clip,
        string? Content,
        Lettering Lettering,
        float? WrapWidth,
        Sprite Sprite);
}
