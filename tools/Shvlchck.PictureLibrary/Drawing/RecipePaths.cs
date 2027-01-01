// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>The paths that the drawn files of a picture name.</summary>
/// <param name="name">The name of the picture.</param>
internal sealed class RecipePaths(string name)
{
    /// <summary>The schemas of the engine, seen from the folder of a picture.</summary>
    private const string EngineSchemas = "../../../../../../schemas/";

    /// <summary>The path to the schema for animations.</summary>
    public const string AnimationsSchema = EngineSchemas + "animations.schema.json";

    /// <summary>The path to the schema for figures with joints.</summary>
    public const string JointedFigureSchema = EngineSchemas + "jointed-figure.schema.json";

    /// <summary>The path to the schema for pieces.</summary>
    public const string PiecesSchema = EngineSchemas + "picture-pieces.schema.json";

    /// <summary>Gives the path of a sheet, from the data folder.</summary>
    /// <param name="ending">What its file name has after the name of the picture.</param>
    public string GetSheet(string ending = DrawnPicture.First)
    {
        return LibraryPictures.GetPath(name, $"{name}{ending}.png");
    }

    /// <summary>Writes the file that belongs to a sheet with pieces.</summary>
    public string WritePieces(IReadOnlyDictionary<string, PicturePiece> pieces, int? pixelsPerTile)
    {
        return new PicturePiecesFile { Picture = GetSheet(), PixelsPerTile = pixelsPerTile, Pieces = pieces }.Write(PiecesSchema);
    }
}
