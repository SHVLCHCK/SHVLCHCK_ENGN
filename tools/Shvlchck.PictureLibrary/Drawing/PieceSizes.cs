// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Finds how large a picture with pieces is.</summary>
internal static class PieceSizes
{
    /// <summary>Gives the size in which every piece fits.</summary>
    public static PictureSize FindLargest(IEnumerable<PicturePiece> pieces)
    {
        PicturePiece[] all = [.. pieces];
        return new PictureSize { Width = all.Max(piece => piece.Width), Height = all.Max(piece => piece.Height) };
    }
}
