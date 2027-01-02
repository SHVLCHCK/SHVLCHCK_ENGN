// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>What came out of a recipe.</summary>
/// <param name="Sheets">The pictures, by what their file name has after the name of the picture: nothing for the first one.</param>
/// <param name="Texts">The files that say what is where in them, by the same endings.</param>
/// <param name="Size">How large it is in a game, as the card says it.</param>
/// <param name="Shown">What shows it where there is room for only one picture, in its own size.</param>
internal sealed record DrawnPicture(
    IReadOnlyDictionary<string, Image> Sheets, IReadOnlyDictionary<string, string> Texts, PictureSize Size, Image Shown)
{
    /// <summary>The ending of the only or the most important file.</summary>
    public const string First = "";

    /// <summary>Makes a picture of one sheet.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="text">The file that belongs to it, or null when it needs none.</param>
    /// <param name="size">How large it is in a game.</param>
    /// <param name="shown">What shows it where there is room for only one picture.</param>
    public static DrawnPicture Create(Image sheet, string? text, PictureSize size, Image shown)
    {
        Dictionary<string, string> texts = text is null ? [] : new() { [First] = text };
        return new DrawnPicture(new Dictionary<string, Image> { [First] = sheet }, texts, size, shown);
    }

    /// <summary>Makes a picture that is nothing but itself.</summary>
    public static DrawnPicture Create(Image picture)
    {
        return Create(picture, text: null, GetSize(picture), picture);
    }

    /// <summary>Gives the size of an image.</summary>
    public static PictureSize GetSize(Image image)
    {
        return new PictureSize { Width = image.Width, Height = image.Height };
    }
}
