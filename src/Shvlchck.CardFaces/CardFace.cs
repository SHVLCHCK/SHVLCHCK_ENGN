// 270102_code
// 270102_documentation
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>One side of one card, ready to be drawn. <see cref="CardPainter.Create"/> makes it once, and a game keeps it while it shows the card.</summary>
public sealed class CardFace
{
    private readonly string fileName;
    private readonly Dictionary<string, (ReadyPart[] Below, ReadyPart[] Above)> marks;

    internal CardFace(string fileName, string name, CardFaceContent content, ReadyPart[] parts, Dictionary<string, (ReadyPart[] Below, ReadyPart[] Above)> marks)
    {
        this.fileName = fileName;
        this.marks = marks;
        Name = name;
        Content = content;
        Parts = parts;
        PicturePart = Array.Find(parts, part => part.Part.Picture is not null);
    }

    /// <summary>Gets the name of the face in the file, such as small.</summary>
    public string Name { get; }

    /// <summary>Gets what is printed on it.</summary>
    public CardFaceContent Content { get; }

    /// <summary>
    /// Gets the texts that need more room than they have, or an empty list when all of them can be read. A test should go through all cards of a game and
    /// look at this.
    /// </summary>
    public IReadOnlyList<string> TooLongTexts =>
        [.. Parts.Where(part => part.Text is { IsWhole: false }).Select(part => string.Join(" / ", part.Text!.Blocks.Select(block => block.Content)))];

    internal ReadyPart[] Parts { get; }

    internal ReadyPart? PicturePart { get; }

    /// <summary>Gives the height of the lines of a text, in units of the card, such as to check that the rules can be read.</summary>
    /// <param name="source">Which text.</param>
    /// <returns>The height, or null when the face does not show this text.</returns>
    public float? FindLineHeight(CardTextSource source)
    {
        foreach (ReadyPart part in Parts)
        {
            foreach (FittedBlock block in part.Text?.Blocks ?? [])
            {
                if (block.Source == source)
                {
                    return block.LineHeight;
                }
            }
        }

        return null;
    }

    internal (ReadyPart[] Below, ReadyPart[] Above) FindMark(string name)
    {
        return marks.TryGetValue(name, out (ReadyPart[], ReadyPart[]) mark) ? mark : throw CardStyleFinder.CreateMistake(fileName, "mark", name, marks.Keys);
    }
}
