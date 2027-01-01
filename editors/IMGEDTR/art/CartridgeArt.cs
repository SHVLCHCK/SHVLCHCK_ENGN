// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.CartoonArt.Flat;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Fonts;

namespace Shvlchck.Editors.IMGEDTR.Art;

/// <summary>Draws the cartridge of the editor: a picture in a frame whose roof gets a new color, with somebody in pixel art and a cartoon bee.</summary>
/// <remarks>The case and our mark come from the cartridge of SFXEDTR, which also says Editor at its lower edge. The pictures are those of the library.</remarks>
internal static class CartridgeArt
{
    private const string Case = "editors/SFXEDTR/img/SFXEDTR-Cartridge.png";
    private const string Editor = "editors/IMGEDTR";

    /// <summary>Where the label is on the case. Its height is that of the square in which it is painted.</summary>
    private static readonly PixelRegion Label = new(61, 102, 225, 263);

    private static readonly Shape Mark = CreateBox(92.5f, 245.5f, 131.5f, 290f, 4f);

    private static readonly Color Night = FromBytes(22, 20, 48);
    private static readonly Color Dusk = FromBytes(96, 48, 110);
    private static readonly Color Wood = FromBytes(176, 112, 52);
    private static readonly Color WoodLight = FromBytes(226, 168, 92);
    private static readonly Color WoodDark = FromBytes(92, 54, 26);
    private static readonly Color SkyTop = FromBytes(108, 186, 232);
    private static readonly Color SkyLow = FromBytes(214, 240, 246);
    private static readonly Color Meadow = FromBytes(122, 176, 76);
    private static readonly Color MeadowDark = FromBytes(84, 138, 62);
    private static readonly Color NewRoof = FromBytes(66, 128, 224);

    private static readonly Color[] Paints =
    [
        FromBytes(232, 68, 72), FromBytes(250, 146, 52), FromBytes(252, 212, 76), FromBytes(104, 200, 92), FromBytes(66, 150, 236), FromBytes(156, 92, 214),
    ];

    private static readonly PaintStroke Stroke = new(Paints, 50f, [new(-30f, 236f), new(70f, 262f), new(130f, 120f), new(262f, 92f)]);

    /// <param name="engineFolder">The folder of the engine.</param>
    public static Image Draw(string engineFolder)
    {
        string data = Path.Combine(engineFolder, Editor, "src/data");
        Sketch sketch = new(Label.Height);
        sketch.Paint(place => Color.Blend(Night, Dusk, Math.Clamp((place.Y - 40f) / 220f, 0f, 1f)));
        DrawSparks(sketch);
        sketch.Paint(Stroke.GetColor);
        DrawFramedPicture(sketch, data);
        DrawBrush(sketch);
        DrawVisitors(sketch, data);
        DrawTitle(sketch, data);
        return PutIntoCase(sketch.Finish(), ReadPicture(Path.Combine(engineFolder, Case)));
    }

    private static void DrawSparks(Sketch sketch)
    {
        // The same places each time, so that the file changes only when the drawing does.
        Random random = new(7);

        for (int index = 0; index < 46; index++)
        {
            Vector2 place = new(random.NextSingle() * Label.Width, 8f + (random.NextSingle() * 245f));
            Color color = Color.Blend(Paints[index % Paints.Length], Color.White, 0.35f);
            sketch.Fill(Shapes.Circle(place.X, place.Y, 0.5f + random.NextSingle()), color with { Alpha = 0.75f });
        }
    }

    private static void DrawFramedPicture(Sketch sketch, string data)
    {
        Shape outside = CreateBox(24f, 88f, 201f, 222f, 3f);
        Shape inside = CreateBox(33f, 97f, 192f, 213f, 1f);
        sketch.Shade(CreateBox(28f, 96f, 205f, 228f, 4f), softness: 9f, darkness: 0.5f);
        sketch.Fill(outside, WoodDark);
        sketch.Fill(CreateBox(25.2f, 89.2f, 199.8f, 220.8f, 2f), Wood);
        sketch.Fill(CreateBox(25.2f, 89.2f, 199.8f, 92f, 1f), WoodLight);
        sketch.Fill(CreateBox(25.2f, 89.2f, 28f, 220.8f, 1f), WoodLight);
        sketch.Fill(CreateBox(31.6f, 95.6f, 193.4f, 214.4f, 1f), WoodDark);

        sketch.Paint(place => PaintLand(place) with { Alpha = inside(place) < 0f ? 1f : 0f });
        sketch.Put(ReadLibrary(data, "cartoon-apple-tree"), new PixelRegion(8, 8, 420, 387), new Vector2(27f, 102f), 0.2f, isSmooth: true, inside: inside);
        sketch.Put(ReadLibrary(data, "cartoon-cottage"), new PixelRegion(8, 8, 742, 486), new Vector2(55f, 107f), 0.215f, isSmooth: true, PaintRoof, inside);
        sketch.Put(ReadLibrary(data, "cartoon-flowers"), new PixelRegion(0, 0, 128, 128), new Vector2(138f, 181f), 0.26f, isSmooth: true, inside: inside);
    }

    private static Color PaintLand(Vector2 place)
    {
        float hill = 138f + (5f * MathF.Sin(place.X / 23f));
        return place.Y < hill
            ? Color.Blend(SkyTop, SkyLow, Math.Clamp((place.Y - 97f) / 40f, 0f, 1f))
            : Color.Blend(MeadowDark, Meadow, Math.Clamp((place.Y - hill) / 26f, 0f, 1f));
    }

    /// <summary>The red of the roof is blue on the right, as far as the brush has come.</summary>
    private static Color PaintRoof(Vector2 place, Color color)
    {
        float end = 118f + (2.2f * MathF.Sin(place.Y * 0.9f)) - ((place.Y - 130f) * 0.35f);
        bool isRoof = place.Y < 181f && color.Red > color.Green * 1.7f && color.Red > color.Blue * 1.5f;

        if (place.X < end || !isRoof)
        {
            return color;
        }

        float light = color.Red / 0.82f;
        return new Color(NewRoof.Red * light, NewRoof.Green * light, MathF.Min(1f, NewRoof.Blue * light));
    }

    private static void DrawBrush(Sketch sketch)
    {
        Vector2 tip = new(140f, 148f);
        Vector2 way = Vector2.Normalize(new Vector2(0.72f, 0.8f));
        Shape handle = CreateTaper(tip + (way * 46f), tip + (way * 128f), 9f, 5f);
        Shape metal = CreateTaper(tip + (way * 27f), tip + (way * 48f), 13f, 9.5f);
        Shape hair = Shapes.Together(CreateTaper(tip, tip + (way * 12f), 2f, 12f), CreateTaper(tip + (way * 11f), tip + (way * 29f), 12.5f, 13f));
        sketch.Shade(Shapes.Together(MoveBy(handle, 4f, 5f), MoveBy(metal, 4f, 5f), MoveBy(hair, 4f, 5f)), softness: 4f, darkness: 0.35f);

        Color line = FromBytes(20, 14, 24);
        FillWithLine(sketch, handle, FromBytes(206, 60, 62), line);
        sketch.Fill(MoveBy(CreateTaper(tip + (way * 52f), tip + (way * 124f), 2f, 1.2f), 1.8f, -1.8f), FromBytes(246, 138, 128));
        FillWithLine(sketch, hair, NewRoof, line);
        sketch.Fill(MoveBy(CreateTaper(tip + (way * 8f), tip + (way * 25f), 1.6f, 2.4f), 2.4f, -2.4f), FromBytes(150, 196, 250));
        FillWithLine(sketch, metal, FromBytes(176, 184, 200), line);
        sketch.Fill(MoveBy(CreateTaper(tip + (way * 29f), tip + (way * 46f), 2.6f, 2f), 2.6f, -2.6f), FromBytes(236, 240, 248));
    }

    private static void DrawVisitors(Sketch sketch, string data)
    {
        // Pixel art keeps its squares, each as large as a pixel of the cartridge.
        sketch.Shade(Shapes.Ellipse(36f, 245f, 17f, 4f), softness: 5f, darkness: 0.5f);
        sketch.Put(ReadLibrary(data, "talking-baker"), new PixelRegion(0, 0, 56, 92), new Vector2(8f, 165f), 1f, isSmooth: false);
        sketch.Put(ReadLibrary(data, "cartoon-bee"), new PixelRegion(0, 0, 144, 157), new Vector2(166f, 76f), 0.36f, isSmooth: true);
    }

    private static void DrawTitle(Sketch sketch, string data)
    {
        TrueTypeFont font = new(File.ReadAllBytes(Path.Combine(data, "fonts/roboto-bold.ttf")));
        const float Middle = 112.5f;
        Color shadow = Color.Black with { Alpha = 0.55f };
        sketch.Write(font, "IMGEDTR", new Vector2(Middle + 1f, 47f), 196f, shadow);
        sketch.Write(font, "IMGEDTR", new Vector2(Middle, 45.5f), 196f, Color.White);
        sketch.Write(font, "Image Editor", new Vector2(Middle + 0.7f, 72f), 128f, shadow);
        sketch.Write(font, "Image Editor", new Vector2(Middle, 71f), 128f, Color.White);
    }

    private static Image PutIntoCase(Image label, Image cartridge)
    {
        for (int y = 0; y < Label.Height; y++)
        {
            for (int x = 0; x < Label.Width; x++)
            {
                if (Mark(new Vector2(x + 0.5f, y + 0.5f)) > 0f)
                {
                    cartridge.SetPixel(Label.X + x, Label.Y + y, label.GetPixel(x, y));
                }
            }
        }

        return cartridge;
    }

    private static void FillWithLine(Sketch sketch, Shape shape, Color color, Color line)
    {
        sketch.Fill(place => shape(place) - 1.3f, line);
        sketch.Fill(shape, color);
    }

    private static Shape MoveBy(Shape shape, float right, float down)
    {
        return place => shape(place - new Vector2(right, down));
    }

    private static Shape CreateBox(float left, float top, float right, float bottom, float corner)
    {
        Vector2 middle = new((left + right) / 2f, (top + bottom) / 2f);
        Vector2 straight = new Vector2(right - left, bottom - top) / 2f - new Vector2(corner);
        return place =>
        {
            Vector2 beyond = Vector2.Abs(place - middle) - straight;
            return Vector2.Max(beyond, Vector2.Zero).Length() + MathF.Min(MathF.Max(beyond.X, beyond.Y), 0f) - corner;
        };
    }

    /// <summary>A bar between two places that is not equally thick at both ends.</summary>
    private static Shape CreateTaper(Vector2 from, Vector2 to, float thicknessFrom, float thicknessTo)
    {
        Vector2 way = Vector2.Normalize(to - from);
        Vector2 aside = new(-way.Y, way.X);
        return Shapes.Polygon(
            from + (aside * thicknessFrom / 2f), to + (aside * thicknessTo / 2f), to - (aside * thicknessTo / 2f), from - (aside * thicknessFrom / 2f));
    }

    private static Image ReadLibrary(string data, string name)
    {
        return ReadPicture(Path.Combine(data, "pictures", name, $"{name}.png"));
    }

    private static Image ReadPicture(string path)
    {
        return Image.FromPng(File.ReadAllBytes(path), path);
    }

    private static Color FromBytes(byte red, byte green, byte blue)
    {
        return new Color(red / 255f, green / 255f, blue / 255f);
    }
}
