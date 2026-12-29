// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A small picture of every painted pattern, all of them on one sheet. It is drawn once, when somebody first sees one of them.</summary>
internal sealed class PatternPictures(GraphicsDevice graphics)
{
    private const int Columns = 6;
    private const int CellSize = 96;

    /// <summary>The part of its cell that a pattern fills.</summary>
    private const float Filled = 0.94f;

    /// <summary>A moment at which patterns that move look like themselves.</summary>
    private const float Moment = 2.3f;

    private const float Chance = 0.37f;

    private static readonly EffectPattern[] Patterns = Enum.GetValues<EffectPattern>();
    private static readonly Color Background = new(0.063f, 0.075f, 0.122f);
    private static readonly Color Dim = new(0.247f, 0.561f, 0.91f);
    private static readonly Color Bright = new(0.918f, 0.98f, 1f);

    private DrawnPicture? drawn;
    private SpriteSheet? sheet;
    private bool isDrawn;

    private static int Rows => (Patterns.Length + Columns - 1) / Columns;

    /// <summary>Gives the picture of a pattern. It is empty for a moment when it is the first one.</summary>
    public Sprite CreateSprite(EffectPattern pattern)
    {
        drawn ??= new DrawnPicture(graphics, Columns * CellSize, Rows * CellSize);
        sheet ??= new SpriteSheet(drawn.Texture, pixelsPerUnit: 1f);
        int index = Array.IndexOf(Patterns, pattern);
        return new Sprite(sheet) { Region = new PixelRegion(index % Columns * CellSize, index / Columns * CellSize, CellSize, CellSize) };
    }

    /// <summary>Draws the sheet when it is new. Call it while the program draws.</summary>
    public void Draw()
    {
        if (drawn is not null && !isDrawn)
        {
            drawn.Draw(DrawSheet);
            isDrawn = true;
        }
    }

    private static void DrawSheet(Frame frame)
    {
        frame.Clear(Background);
        frame.UseCamera(new Camera { View = CameraView.Flat, ViewHeight = Rows });

        for (int index = 0; index < Patterns.Length; index++)
        {
            Vector2 place = new((index % Columns) + 0.5f - (Columns / 2f), (Rows / 2f) - 0.5f - (index / Columns));
            MixedPattern pattern = new(FindForm(Patterns[index])) { Repeat = FindRepeat(Patterns[index]) };
            frame.Draw(new PatternPainting(pattern, new Vector2(Filled))
            {
                Position = new Vector3(place, 0f),
                Color = Dim,
                HotColor = Bright,
                Seconds = Moment,
                Chance = Chance,
            });
        }
    }

    /// <summary>The engine draws the patterns by the same names. A test makes sure that none is missing.</summary>
    private static PatternForm FindForm(EffectPattern pattern)
    {
        return Enum.Parse<PatternForm>(pattern.ToString());
    }

    /// <summary>How often each pattern repeats so that one can tell in a small picture what it is.</summary>
    private static float FindRepeat(EffectPattern pattern)
    {
        return pattern switch
        {
            EffectPattern.Drips => 2f,
            EffectPattern.Runes => 2f,
            EffectPattern.Honeycomb => 4f,
            EffectPattern.Seal => 5f,
            EffectPattern.RuneRing => 10f,
            EffectPattern.Rays => 12f,
            EffectPattern.Gleam => 1.5f,
            _ => 3f,
        };
    }
}
