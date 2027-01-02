// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary;

/// <summary>What is beside a picture, which decides how a game shows it.</summary>
public enum PictureParts
{
    /// <summary>Nothing. It is one whole picture.</summary>
    None,

    /// <summary>The file that says where its pieces are.</summary>
    Pieces,

    /// <summary>The file with its movements.</summary>
    Movements,

    /// <summary>The files with its joints and how they move.</summary>
    Joints,
}

/// <summary>Reads what is beside the pictures of the library.</summary>
/// <param name="library">The data folder with the library.</param>
public sealed class PictureFiles(GameData library)
{
    /// <summary>The schema of the file with pieces.</summary>
    internal const string PiecesSchema = "picture-pieces.schema.json";

    /// <summary>Finds out what is beside a picture.</summary>
    /// <param name="picture">The picture.</param>
    public PictureParts FindParts(LibraryPicture picture)
    {
        return picture.FileNames.Where(name => name.EndsWith(".json", StringComparison.Ordinal)).Select(FindSchemaName).ToHashSet() switch
        {
            { Count: 0 } => PictureParts.None,
            HashSet<string> schemas when schemas.Contains(PiecesSchema) => PictureParts.Pieces,
            HashSet<string> schemas when schemas.Contains("jointed-figure.schema.json") => PictureParts.Joints,
            _ => PictureParts.Movements,
        };
    }

    /// <summary>Reads the file with the pieces of a picture that has one.</summary>
    /// <param name="picture">The picture.</param>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public PicturePiecesFile ReadPieces(LibraryPicture picture)
    {
        return library.Read(LibraryPictures.GetPath(picture.Name, $"{picture.Name}.json"), PicturePiecesFile.Format);
    }

    private string FindSchemaName(string fileName)
    {
        string? way = JsonTextPatch.Find(Encoding.UTF8.GetString(library.ReadBytes(fileName)), DataFileShape.SchemaProperty);
        return way?.Trim('"').Split('/')[^1] ?? string.Empty;
    }
}
