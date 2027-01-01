// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CartoonArt;

/// <summary>
/// Draws things that have only one side, such as chests and signs. Unlike the pieces of a figure, each is one picture with the line around it.
/// </summary>
internal static class CartoonThings
{
    /// <summary>Draws every thing of a file.</summary>
    /// <param name="textFiles">The folder with the file and with <c>colors.json</c>.</param>
    /// <param name="fileName">The file, such as <c>things.json</c>. It is written like the file of a figure, and each piece is a thing of its own.</param>
    /// <returns>The pictures, each under the name of its piece.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static IReadOnlyDictionary<string, Image> Draw(GameData textFiles, string fileName)
    {
        CartoonColorsFile colors = textFiles.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        return Draw(CartoonFigure.Load(textFiles, fileName, colors));
    }

    /// <summary>Draws every picture of a figure as a thing of its own, from the first of its sides.</summary>
    /// <returns>The pictures, each under the name of its piece.</returns>
    public static IReadOnlyDictionary<string, Image> Draw(CartoonFigure things)
    {
        return things.Pieces.ToDictionary(piece => piece.Key, piece => Draw(things.File, piece.Value));
    }

    private static Image Draw(CartoonFigureFile file, CartoonPiece piece)
    {
        (CartoonPicture inside, CartoonPicture line) = new CartoonPainter(file, piece, piece.Entry.Around[0], piece.Entry.Above[0]).Draw();
        return line.Cover(inside).Image;
    }
}
