// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals.Tests;

/// <summary>Letters that are all half as wide as a line is high, so that a test can count them.</summary>
internal sealed class EvenLetters(float lineHeight = 10f) : IManualLetters
{
    public float Measure(ReadOnlySpan<char> text, TextLook look)
    {
        return text.Length * GetLineHeight(look) / 2f;
    }

    public float GetLineHeight(TextLook look)
    {
        return look == TextLook.Title ? lineHeight * 2f : lineHeight;
    }

    /// <summary>Makes a room in which pictures have the size of their files.</summary>
    public static ReadingLook CreateLook(GameManual manual, float width = 400f, float viewHeight = 200f, float lineHeight = 10f)
    {
        return new ReadingLook(
            new EvenLetters(lineHeight),
            (page, picture) => PictureFile.ReadSize(manual.Source.ReadPicture(page, picture)) is PictureFile file
                ? (picture.Width ?? file.Width, picture.Width is int wanted ? (float)file.Height * wanted / file.Width : file.Height)
                : throw new InvalidOperationException(picture.Source),
            width,
            viewHeight);
    }
}
