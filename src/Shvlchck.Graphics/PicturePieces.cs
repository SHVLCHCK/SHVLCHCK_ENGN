// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A picture with several pieces on the graphics card, such as a chest that is shut or open, ready to draw by the role of each piece. Dispose it to
/// free the picture.
/// </summary>
/// <remarks>
/// A map draws such pieces by itself when its <c>ground.json</c> names them. This is for everything else.<br/>
/// <code>
/// chest = PicturePieces.Load(start.Data, "pictures/cartoon-chest/cartoon-chest.json", devices.Graphics, TextureFilter.Smooth);
/// frame.Draw(new Sprite(chest.Sheet) { Region = chest.GetRegion("shut"), Size = new Vector2(1.2f, 1f) });
/// </code>
/// </remarks>
public sealed class PicturePieces : IDisposable
{
    private readonly string fileName;

    private PicturePieces(string fileName, PicturePiecesFile file, SpriteSheet sheet)
    {
        this.fileName = fileName;
        File = file;
        Sheet = sheet;
    }

    /// <summary>Gets what the file says about each piece, such as how many tiles of ground it covers.</summary>
    public PicturePiecesFile File { get; }

    /// <summary>Gets the picture for <see cref="Sprite"/>. One unit of the world is one tile of a map, or one pixel when it does not belong on a map.</summary>
    public SpriteSheet Sheet { get; }

    /// <summary>Loads the file with the pieces, and copies its picture to the graphics card. Do this once, such as in <c>Load</c>.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the pieces, such as <c>pictures/cartoon-chest/cartoon-chest.json</c>.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="filter">How the picture looks when it is drawn larger. Pixel art needs the usual value, and a cartoon <see cref="TextureFilter.Smooth"/>.</param>
    /// <returns>The pieces.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake, or a piece is outside of its picture.</exception>
    public static PicturePieces Load(GameData data, string fileName, GraphicsDevice graphics, TextureFilter filter = TextureFilter.Pixelated)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);

        (PicturePiecesFile file, Image picture) = data.ReadChecked(() => ReadPieces(data, fileName));
        return new PicturePieces(fileName, file, new SpriteSheet(graphics.CreateTexture(picture, filter), file.PixelsPerTile ?? 1));
    }

    /// <summary>Gives the part of the picture with a piece, for <see cref="Sprite.Region"/>.</summary>
    /// <param name="role">The role of the piece, such as <c>open</c>. A picture with a single piece needs none.</param>
    /// <param name="column">Which version to take when several stand side by side, from 0.</param>
    /// <param name="row">Which version to take when several stand above each other, from 0.</param>
    /// <exception cref="ShvlchckException">Thrown when the picture has no such piece. The message lists those it has.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the piece has no such version.</exception>
    public PixelRegion GetRegion(string? role = null, int column = 0, int row = 0)
    {
        PicturePiece piece = File.GetPiece(fileName, role);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, piece.Columns ?? 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, piece.Rows ?? 1);
        return new PixelRegion(piece.X + (column * (piece.Width + (piece.Gap ?? 0))), piece.Y + (row * piece.Height), piece.Width, piece.Height);
    }

    /// <summary>Frees the picture on the graphics card.</summary>
    public void Dispose()
    {
        Sheet.Texture.Dispose();
    }

    /// <summary>Reads the file and its picture, and checks that all pieces are inside.</summary>
    private static (PicturePiecesFile File, Image Picture) ReadPieces(GameData data, string fileName)
    {
        PicturePiecesFile file = data.Read(fileName, PicturePiecesFile.Format);
        Image picture = Image.Load(data, file.Picture);

        foreach ((string role, PicturePiece piece) in file.Pieces)
        {
            int gaps = (piece.Gap ?? 0) * ((piece.Columns ?? 1) - 1);
            PixelRegion all = new(piece.X, piece.Y, (piece.Width * (piece.Columns ?? 1)) + gaps, piece.Height * (piece.Rows ?? 1));

            if (!all.IsInside(picture.Width, picture.Height))
            {
                throw new ShvlchckException(
                    GraphicsErrorCodes.WrongPiece,
                    $"{fileName}: 'pieces.{role}' reaches outside of {file.Picture}, which is {picture.Width} x {picture.Height} pixels. Correct its numbers, "
                        + "or copy the picture from the library again.");
            }
        }

        return (file, picture);
    }
}
