// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.PictureLibrary;

/// <summary>Copies pictures of the library into a game. The pictures command uses it, and an editor can use it too.</summary>
/// <param name="library">The data folder with the library.</param>
/// <param name="game">The game.</param>
internal sealed class PictureCopies(GameData library, GameFolder game)
{
    /// <summary>Copies a picture with the files beside it, unless the copy would replace something else. Its card and its recipe stay in the library.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="canReplace">Whether somebody said that other files with the same names may be replaced.</param>
    /// <returns>The files that would be replaced and stop the copy, or none when everything was copied.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written, or when the engine of the game is too old.</exception>
    public IReadOnlyList<string> Copy(LibraryPicture picture, bool canReplace)
    {
        // The paths in the files begin at the data folder, and a game has the same folders there. So only the way to the schema changes.
        return game.Copy(
            [.. picture.FileNames.Select(name => new CopiedFile(name, library.ReadBytes(name)))], PictureFiles.PiecesSchema, canReplace);
    }

    /// <summary>Gives the whole path of the folder that the picture has in the game.</summary>
    public string GetFolder(LibraryPicture picture)
    {
        return game.GetPath($"{LibraryPictures.Folder}/{picture.Name}");
    }
}
