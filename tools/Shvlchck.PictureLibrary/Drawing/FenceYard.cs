// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Shows a fence as a small yard, because single pieces do not say how they fit together.</summary>
internal static class FenceYard
{
    private const char Fence = '#';
    private const char Gate = 'G';
    private const string AloneRole = "alone";
    private const string GateRole = "gate-shut";
    /// <summary>The room around the yard, in tiles, for what is higher or wider than a tile.</summary>
    private const float Room = 1.25f;

    private static readonly string[] Yard =
    [
        "#####",
        "#   #",
        "##G##",
        "#    ",
    ];

    private static readonly (string Name, int X, int Y)[] Ways = [("up", 0, -1), ("right", 1, 0), ("down", 0, 1), ("left", -1, 0)];

    /// <summary>Says whether a picture has the pieces of a fence. One without a gate shows a fence in its place.</summary>
    public static bool CanShow(IReadOnlyDictionary<string, PicturePiece> pieces)
    {
        return pieces.ContainsKey(AloneRole);
    }

    /// <summary>Draws the yard, from the back to the front.</summary>
    /// <param name="sheet">The picture with all pieces.</param>
    /// <param name="pieces">Where they are in it.</param>
    /// <param name="pixelsPerTile">How large a tile is.</param>
    public static Image Show(Image sheet, IReadOnlyDictionary<string, PicturePiece> pieces, int pixelsPerTile)
    {
        int margin = (int)(pixelsPerTile * Room);
        int above = Math.Max(margin, pieces.Values.Max(piece => piece.Height) - pixelsPerTile);
        Image image = new((Yard[0].Length * pixelsPerTile) + (2 * margin), (Yard.Length * pixelsPerTile) + margin + above);

        for (int y = 0; y < Yard.Length; y++)
        {
            for (int x = 0; x < Yard[y].Length; x++)
            {
                if (!IsFence(x, y))
                {
                    continue;
                }

                PicturePiece piece = pieces[Yard[y][x] == Gate && pieces.ContainsKey(GateRole) ? GateRole : FindRole(x, y)];
                int left = margin + (x * pixelsPerTile) + ((pixelsPerTile - piece.Width) / 2);
                int top = above + ((y + 1) * pixelsPerTile) + (piece.Below ?? 0) - piece.Height;
                Images.Cover(image, Images.Cut(sheet, new ImageArea(piece.X, piece.Y, piece.Width, piece.Height)), left, top);
            }
        }

        return image;
    }

    private static string FindRole(int x, int y)
    {
        string role = string.Join('-', Ways.Where(way => IsFence(x + way.X, y + way.Y)).Select(way => way.Name));
        return role.Length > 0 ? role : AloneRole;
    }

    private static bool IsFence(int x, int y)
    {
        return y >= 0 && y < Yard.Length && x >= 0 && x < Yard[y].Length && Yard[y][x] is Fence or Gate;
    }
}
