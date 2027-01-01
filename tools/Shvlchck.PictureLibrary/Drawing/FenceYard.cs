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
    private const int TileSize = 32;

    /// <summary>The room around the yard, for what is higher or wider than a tile.</summary>
    private const int Margin = 40;

    private static readonly string[] Yard =
    [
        "#####",
        "#   #",
        "##G##",
        "#    ",
    ];

    private static readonly (string Name, int X, int Y)[] Ways = [("up", 0, -1), ("right", 1, 0), ("down", 0, 1), ("left", -1, 0)];

    /// <summary>Says whether a picture has the pieces of a fence with a gate.</summary>
    public static bool CanShow(IReadOnlyDictionary<string, PicturePiece> pieces)
    {
        return pieces.ContainsKey(AloneRole) && pieces.ContainsKey(GateRole);
    }

    /// <summary>Draws the yard, from the back to the front.</summary>
    public static Image Show(Image sheet, IReadOnlyDictionary<string, PicturePiece> pieces)
    {
        Image image = new((Yard[0].Length * TileSize) + (2 * Margin), (Yard.Length * TileSize) + (2 * Margin));

        for (int y = 0; y < Yard.Length; y++)
        {
            for (int x = 0; x < Yard[y].Length; x++)
            {
                if (!IsFence(x, y))
                {
                    continue;
                }

                PicturePiece piece = pieces[Yard[y][x] == Gate ? GateRole : FindRole(x, y)];
                int left = Margin + (x * TileSize) + ((TileSize - piece.Width) / 2);
                int top = Margin + ((y + 1) * TileSize) + (piece.Below ?? 0) - piece.Height;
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
