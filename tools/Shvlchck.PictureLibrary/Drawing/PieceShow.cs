// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Shows all pieces of a picture at once, where there is room for only one image.</summary>
internal static class PieceShow
{
    /// <summary>So much of each ground is shown, in tiles.</summary>
    private const int ShownTiles = 2;

    private const int GroundsBesideEachOther = 3;
    private const int GapBetweenGrounds = 4;
    private const string UpperEdge = "-top";

    /// <summary>A fence is a small yard, a ground seen from above a part of each of its pieces, and a ground seen from the side a block. Anything else is its sheet.</summary>
    /// <param name="sheet">The picture with all pieces.</param>
    /// <param name="pieces">Where they are in it.</param>
    /// <param name="kind">What it is.</param>
    /// <param name="view">From where it is seen.</param>
    /// <param name="pixelsPerTile">How large a tile is.</param>
    public static Image Show(Image sheet, IReadOnlyDictionary<string, PicturePiece> pieces, PictureKind kind, PictureView view, int pixelsPerTile)
    {
        return (kind, view) switch
        {
            (PictureKind.Ground, PictureView.FromAbove) => ShowGrounds(sheet, pieces.Values, ShownTiles * pixelsPerTile),
            (PictureKind.Ground, PictureView.FromTheSide) => ShowBlocks(sheet, pieces),
            _ => FenceYard.CanShow(pieces) ? FenceYard.Show(sheet, pieces, pixelsPerTile) : sheet,
        };
    }

    private static Image ShowGrounds(Image sheet, IEnumerable<PicturePiece> pieces, int size)
    {
        Image[] shown =
        [
            .. pieces.Select(piece => Images.Cut(
                sheet, new ImageArea(piece.X, piece.Y, Math.Min(size, piece.Width), Math.Min(size, piece.Height)))),
        ];
        return Images.Lay(shown, width: GroundsBesideEachOther * (size + GapBetweenGrounds)).Sheet;
    }

    /// <summary>A role begins with the material, so a ground of several materials gets a block of each.</summary>
    private static Image ShowBlocks(Image sheet, IReadOnlyDictionary<string, PicturePiece> pieces)
    {
        return Images.Lay([.. pieces.GroupBy(piece => piece.Key.Split('-')[0]).Select(material => ShowBlock(sheet, material))]).Sheet;
    }

    /// <summary>Shows a wide block of one material with its upper edge.</summary>
    private static Image ShowBlock(Image sheet, IEnumerable<KeyValuePair<string, PicturePiece>> material)
    {
        PicturePiece body = material.First().Value;
        PicturePiece? top = material.FirstOrDefault(piece => piece.Key.EndsWith(UpperEdge, StringComparison.Ordinal)).Value;

        // The upper edge begins above the tile that it belongs to.
        int roomAbove = top?.Top is int height ? height - body.Height : 0;
        Image block = new(body.Width * (body.Columns ?? 1), roomAbove + (2 * body.Height));
        Images.Cover(block, Images.Cut(sheet, new ImageArea(body.X, body.Y, block.Width, 2 * body.Height)), 0, roomAbove);

        if (top is not null)
        {
            Images.Cover(block, Images.Cut(sheet, new ImageArea(top.X, top.Y, top.Width * (top.Columns ?? 1), top.Height)), 0, 0);
        }

        return block;
    }
}
