// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Map;

/// <summary>Draws the map: boxes with round ends, joined by lines. What is missing has only a dashed edge and a dashed line.</summary>
internal sealed class MapPainter
{
    // The menus are on layer 0 and above.
    private const int LineLayer = -8;
    private const int EdgeLayer = -7;
    private const int BoxLayer = -6;
    private const int TextLayer = -5;

    /// <summary>The width and height of the picture of the round ends, in pixels.</summary>
    private const int RoundPixels = 96;

    private readonly MapLook look;
    private readonly Font font;
    private readonly SpriteSheet white;
    private readonly SpriteSheet round;

    public MapPainter(GameData data, MapLook look, GraphicsDevice graphics)
    {
        this.look = look;
        font = Font.Load(data, look.Font, graphics);
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        round = new SpriteSheet(graphics.CreateTexture(PaintCircle()), pixelsPerUnit: 1f);
    }

    /// <param name="frame">The frame.</param>
    /// <param name="menu">The map and what is selected.</param>
    /// <param name="textScale">The size of the words below the map that the player chose. The boxes stay as they are.</param>
    /// <param name="nameControls">Replaces names of actions in braces by keys.</param>
    public void Draw(Frame frame, MapMenu menu, float textScale, Func<string, string> nameControls)
    {
        frame.Clear(look.Background);
        DesignFit fit = DesignFit.Create(look.DesignWidth, look.DesignHeight, frame.ScreenSize);

        foreach (MapPlace place in menu.Map.Places)
        {
            DrawLine(frame, fit, place);
            DrawBox(frame, fit, place, isSelected: place == menu.Selected);
        }

        float top = look.Bottom;
        DrawWords(frame, fit, Describe(menu.Selected), look.Words, textScale, ref top);
        DrawWords(frame, fit, nameControls(look.Texts.Help), look.Help, textScale, ref top);
    }

    /// <summary>Says what is selected, for the line below the map.</summary>
    internal string Describe(MapPlace place)
    {
        if (place.Entry is not SpaceEntry entry)
        {
            return look.Texts.MiddleSays;
        }

        string pattern = place.State switch
        {
            MapState.Missing => look.Texts.Missing,
            MapState.Failing => look.Texts.Failing,
            _ => look.Texts.Built,
        };
        return pattern.Replace("{title}", entry.Title, StringComparison.Ordinal).Replace("{says}", entry.Says, StringComparison.Ordinal);
    }

    private void DrawLine(Frame frame, DesignFit fit, MapPlace place)
    {
        (Vector2 from, Vector2 to) = place.Line;

        if (from == to)
        {
            return;
        }

        if (place.State != MapState.Missing)
        {
            DrawStrip(frame, fit, from, to, place.State == MapState.Failing ? look.Failing : look.Line, LineLayer);
            return;
        }

        float length = Vector2.Distance(from, to);
        DrawDashes(frame, fit, length, at => Vector2.Lerp(from, to, at / length), look.MissingLine, LineLayer);
    }

    private void DrawBox(Frame frame, DesignFit fit, MapPlace place, bool isSelected)
    {
        MapBoxLook boxLook = GetLook(place);

        if (isSelected)
        {
            DrawPill(frame, fit, place.Box, 2f * look.LineWidth, look.Selected, EdgeLayer);
        }

        if (place.State == MapState.Missing)
        {
            // The background hides the edge of the selection inside the box.
            DrawPill(frame, fit, place.Box, 0f, look.Background, BoxLayer);
            DrawDashes(frame, fit, FindEdgeLength(place.Box), at => FindOnEdge(place.Box, at), look.MissingLine, TextLayer);
        }
        else
        {
            DrawPill(frame, fit, place.Box, 0f, place.State == MapState.Failing ? look.Failing : boxLook.Color, BoxLayer);
        }

        DrawTitle(frame, fit, place, boxLook);
    }

    private void DrawTitle(Frame frame, DesignFit fit, MapPlace place, MapBoxLook boxLook)
    {
        frame.DrawOnScreen(new Text(font, place.Entry?.Title ?? look.Texts.Middle)
        {
            LineHeight = boxLook.LineHeight * fit.Scale,
            Position = new Vector3(fit.ToScreen(place.Box.Center - new Vector2(0f, boxLook.LineHeight / 2f)), 0f),
            Alignment = TextAlignment.Center,
            Color = place.State == MapState.Missing ? look.MissingText : look.Text,
            Layer = TextLayer,
        });
    }

    private MapBoxLook GetLook(MapPlace place)
    {
        return place switch
        {
            { Entry: null } => look.Middle,
            { IsSubspace: true } => look.Subspace,
            { Side: MapSide.Above or MapSide.Below } => look.Alone,
            _ => look.Space,
        };
    }

    /// <summary>Writes one line in the middle. It gets smaller when it would be wider than the picture.</summary>
    private void DrawWords(Frame frame, DesignFit fit, string words, TextStyle style, float textScale, ref float top)
    {
        float lineHeight = style.LineHeight * textScale;
        float room = look.DesignWidth - (2f * look.Margin);
        lineHeight *= MathF.Min(1f, room / font.MeasureWidth(words, lineHeight));
        frame.DrawOnScreen(new Text(font, words)
        {
            LineHeight = lineHeight * fit.Scale,
            Position = new Vector3(fit.ToScreen(new Vector2(look.DesignWidth / 2f, top)), 0f),
            Alignment = TextAlignment.Center,
            Color = style.Color,
            Layer = TextLayer,
        });
        top += lineHeight;
    }

    /// <summary>Fills a box with round ends: a rectangle between two halves of a circle.</summary>
    private void DrawPill(Frame frame, DesignFit fit, MenuBox box, float larger, Color color, int layer)
    {
        float height = box.Height + (2f * larger);
        float inner = box.Width - box.Height;
        DrawPart(white, region: null, 0f, new Vector2(inner, height));
        DrawPart(round, new PixelRegion(0, 0, RoundPixels / 2, RoundPixels), -(inner / 2f) - (height / 4f), new Vector2(height / 2f, height));
        DrawPart(
            round,
            new PixelRegion(RoundPixels / 2, 0, RoundPixels / 2, RoundPixels),
            (inner / 2f) + (height / 4f),
            new Vector2(height / 2f, height));

        void DrawPart(SpriteSheet sheet, PixelRegion? region, float aside, Vector2 size)
        {
            frame.DrawOnScreen(new Sprite(sheet)
            {
                Region = region,
                Position = new Vector3(fit.ToScreen(box.Center + new Vector2(aside, 0f)), 0f),
                Size = size * fit.Scale,
                Tint = color,
                Layer = layer,
            });
        }
    }

    /// <summary>Draws dashes along a way. The gaps are as long as the dashes, and a dash ends exactly at the end of the way.</summary>
    private void DrawDashes(Frame frame, DesignFit fit, float length, Func<float, Vector2> findPlace, Color color, int layer)
    {
        int count = Math.Max(1, (int)MathF.Round(length / (2f * look.DashLength)));
        float dash = length / (2f * count);

        for (int index = 0; index < count; index++)
        {
            float begin = ((2f * index) + 1f) * dash;
            DrawStrip(frame, fit, findPlace(begin), findPlace(begin + dash), color, layer);
        }
    }

    private void DrawStrip(Frame frame, DesignFit fit, Vector2 from, Vector2 to, Color color, int layer)
    {
        Vector2 way = to - from;
        frame.DrawOnScreen(new Sprite(white)
        {
            Position = new Vector3(fit.ToScreen((from + to) / 2f), 0f),
            Size = new Vector2(way.Length(), look.LineWidth) * fit.Scale,

            // On the screen Y points down, but a sprite still turns counterclockwise.
            Rotation = -MathF.Atan2(way.Y, way.X),
            Tint = color,
            Layer = layer,
        });
    }

    private static float FindEdgeLength(MenuBox box)
    {
        return (2f * (box.Width - box.Height)) + (MathF.PI * box.Height);
    }

    /// <summary>Finds a place on the edge of a box with round ends, counted clockwise from the left end of its upper side.</summary>
    private static Vector2 FindOnEdge(MenuBox box, float distance)
    {
        float radius = box.Height / 2f;
        float straight = box.Width - box.Height;
        float bend = MathF.PI * radius;
        float half = straight + bend;
        float along = distance % (2f * half);
        bool isLowerHalf = along >= half;
        along -= isLowerHalf ? half : 0f;
        Vector2 fromCenter = new((straight / -2f) + along, -radius);

        if (along > straight)
        {
            (float sine, float cosine) = MathF.SinCos((along - straight) / radius);
            fromCenter = new Vector2((straight / 2f) + (radius * sine), -radius * cosine);
        }

        // The lower half is the upper one, turned around the center.
        return box.Center + (isLowerHalf ? -fromCenter : fromCenter);
    }

    /// <summary>Paints a white circle whose edge is soft for one pixel, so that it has no steps.</summary>
    private static Image PaintCircle()
    {
        Image picture = new(RoundPixels, RoundPixels);
        const float Radius = RoundPixels / 2f;

        for (int y = 0; y < RoundPixels; y++)
        {
            for (int x = 0; x < RoundPixels; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(Radius));
                picture.SetPixel(x, y, Color.White with { Alpha = Math.Clamp(Radius - distance, 0f, 1f) });
            }
        }

        return picture;
    }
}
