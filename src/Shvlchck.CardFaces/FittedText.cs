// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>The texts of one part of a card, as large as the part allows.</summary>
internal sealed class FittedText
{
    /// <summary>Each try is this much smaller than the last one.</summary>
    private const float NextTry = 0.97f;

    private FittedText(IReadOnlyList<FittedBlock> blocks, float height, bool isWhole)
    {
        Blocks = blocks;
        Height = height;
        IsWhole = isWhole;
    }

    public IReadOnlyList<FittedBlock> Blocks { get; }

    /// <summary>The height of all blocks together.</summary>
    public float Height { get; }

    /// <summary>Whether all of it is inside of its part.</summary>
    public bool IsWhole { get; }

    /// <summary>Makes the text smaller until it fits, but not smaller than the part allows.</summary>
    public static FittedText Fit(Font font, CardTextPart part, Vector2 room, IReadOnlyList<(string Content, CardTextBlock Block, Color Color)> texts)
    {
        float size = part.Size;

        while (true)
        {
            FittedText text = Arrange(font, part, room, texts, size);

            if (text.IsWhole || size <= part.LeastSize)
            {
                return text;
            }

            size = MathF.Max(size * NextTry, part.LeastSize);
        }
    }

    private static FittedText Arrange(
        Font font, CardTextPart part, Vector2 room, IReadOnlyList<(string Content, CardTextBlock Block, Color Color)> texts, float size)
    {
        List<FittedBlock> blocks = [];
        float top = 0f;
        bool isWhole = true;

        foreach ((string content, CardTextBlock block, Color color) in texts)
        {
            float lineHeight = size * (block.Scale ?? 1f);
            IReadOnlyList<string> lines = new Text(font, content) { LineHeight = lineHeight, WrapWidth = room.X }.SplitIntoLines();
            top += blocks.Count > 0 ? (block.Gap ?? 0f) * lineHeight : 0f;
            blocks.Add(new FittedBlock(string.Join('\n', lines), top, lineHeight, color, block.Source));
            top += lines.Count * lineHeight;
            isWhole &= lines.Count <= (part.MostLines ?? int.MaxValue) && HasRoomForEachWord(font, content, lineHeight, room.X);
        }

        return new FittedText(blocks, top, isWhole && top <= room.Y + 0.01f);
    }

    /// <summary>A word that is wider than a line would be split in the middle.</summary>
    private static bool HasRoomForEachWord(Font font, string content, float lineHeight, float width)
    {
        foreach (string word in content.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (font.MeasureWidth(word, lineHeight) > width)
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>One text of a part with its line breaks.</summary>
/// <param name="Content">The text.</param>
/// <param name="Top">How far its top is below the top of the first text.</param>
/// <param name="LineHeight">The height of its lines.</param>
/// <param name="Color">Its color.</param>
/// <param name="Source">Which text of the card it is.</param>
internal readonly record struct FittedBlock(string Content, float Top, float LineHeight, Color Color, CardTextSource Source);
