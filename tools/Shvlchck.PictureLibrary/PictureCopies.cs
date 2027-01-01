// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary;

/// <summary>What is beside a picture, which decides how a game shows it.</summary>
internal enum PictureParts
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

/// <summary>Copies pictures of the library into a game. The pictures command uses it, and an editor can use it too.</summary>
/// <param name="library">The data folder with the library.</param>
/// <param name="game">The game.</param>
internal sealed class PictureCopies(GameData library, GameFolder game)
{
    private const string PiecesSchema = "picture-pieces.schema.json";

    /// <summary>Copies a picture with the files beside it, unless the copy would replace something else. Its card and its recipe stay in the library.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="canReplace">Whether somebody said that other files with the same names may be replaced.</param>
    /// <returns>The files that would be replaced and stop the copy, or none when everything was copied.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written, or when the engine of the game is too old.</exception>
    public IReadOnlyList<string> Copy(LibraryPicture picture, bool canReplace)
    {
        // The paths in the files begin at the data folder, and a game has the same folders there. So only the way to the schema changes.
        return game.Copy([.. picture.FileNames.Select(name => new CopiedFile(name, library.ReadBytes(name)))], PiecesSchema, canReplace);
    }

    /// <summary>Gives the whole path of the folder that the picture has in the game.</summary>
    public string GetFolder(LibraryPicture picture)
    {
        return game.GetPath($"{LibraryPictures.Folder}/{picture.Name}");
    }

    /// <summary>Finds out what is beside a picture.</summary>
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
