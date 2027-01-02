// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>The files with pieces that a <c>ground.json</c> names. Each is read once, because a fence and its gate are in the same one.</summary>
/// <param name="data">The game's data.</param>
/// <param name="groundFile">The <c>ground.json</c>, for messages.</param>
/// <param name="pixelsPerTile">How many pixels a tile of the map has.</param>
internal sealed class PieceFiles(GameData data, string groundFile, int pixelsPerTile)
{
    private readonly Dictionary<string, PicturePiecesFile> files = [];

    /// <summary>Reads a file with pieces.</summary>
    /// <exception cref="ShvlchckException">Thrown when its pictures do not fit the tiles of the map.</exception>
    public PicturePiecesFile Read(string fileName)
    {
        if (files.TryGetValue(fileName, out PicturePiecesFile? known))
        {
            return known;
        }

        PicturePiecesFile file = data.Read(fileName, PicturePiecesFile.Format);

        if (file.PixelsPerTile != pixelsPerTile)
        {
            string size = file.PixelsPerTile is int pixels ? $"is for tiles of {pixels} pixels" : "does not belong on a map, because it has no 'pixelsPerTile'";
            throw MapViewErrorCodes.CreateError(
                groundFile, $"{fileName} {size}, and 'pixelsPerTile' is {pixelsPerTile} here. Use pictures of one size on a map.");
        }

        files.Add(fileName, file);
        return file;
    }

    /// <summary>Throws when a picture is not a fence, whose pieces have names such as <c>alone</c> and <c>up-right</c>.</summary>
    public void CheckFence(string mark, string fileName)
    {
        string usual = MapFences.GetName(FenceSides.None);

        if (!Read(fileName).Pieces.ContainsKey(usual))
        {
            throw MapViewErrorCodes.CreateError(
                groundFile, $"'pieces.{mark}' has 'joins', but {fileName} is no fence, because it has no piece '{usual}'. Remove 'joins', or name a fence.");
        }
    }

    /// <summary>Throws when a file that replaces other values of the <c>ground.json</c> is there beside them, or when neither is.</summary>
    /// <param name="groundFile">The <c>ground.json</c>, for the message.</param>
    /// <param name="hasGroundPieces">Whether the file with the pieces of the ground is named.</param>
    /// <param name="values">The other values that say where the ground is, each with its name.</param>
    public static void CheckGround(string groundFile, bool hasGroundPieces, params ReadOnlySpan<(string Name, object? Value)> values)
    {
        List<string> wrong = [];

        foreach ((string name, object? value) in values)
        {
            if (value is not null == hasGroundPieces)
            {
                wrong.Add($"'{name}'");
            }
        }

        if (wrong.Count == 0)
        {
            return;
        }

        string names = string.Join(", ", wrong);
        throw MapViewErrorCodes.CreateError(
            groundFile,
            hasGroundPieces
                ? $"'groundPieces' already says where the ground is. Remove {names}, or remove 'groundPieces'."
                : $"{names} is missing. Add it, or name a ground from the library with 'groundPieces'.");
    }

    /// <summary>Puts the things with a file of their own beside the other things.</summary>
    /// <exception cref="ShvlchckException">Thrown when both have the same mark.</exception>
    public void Add<TThing>(Dictionary<string, TThing> things, string mark, TThing thing)
    {
        if (!things.TryAdd(mark, thing))
        {
            throw MapViewErrorCodes.CreateError(groundFile, $"'things' and 'pieces' both have '{mark}'. Keep one of them.");
        }
    }
}
