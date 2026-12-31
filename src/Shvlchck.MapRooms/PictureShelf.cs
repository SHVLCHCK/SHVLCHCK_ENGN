// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapRooms;

/// <summary>
/// Keeps the pictures that all rooms share, so that going into a room reads no file and makes only its shapes. Create one for the whole game.
/// </summary>
/// <param name="data">The game's data.</param>
/// <param name="graphics">The graphics card.</param>
public sealed class PictureShelf(GameData data, GraphicsDevice graphics)
{
    /// <summary>Everything in a room is seen at a slant and from far away, so its pictures need smaller copies to stay calm.</summary>
    private const int SmallerCopies = 6;

    private readonly Dictionary<string, Texture> pictures = [];

    /// <summary>Gives a picture. The first time, it is read from its file.</summary>
    /// <param name="fileName">The file.</param>
    /// <returns>The picture. It stays on the graphics card, so nobody else frees it.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or is not a picture.</exception>
    public Texture Get(string fileName)
    {
        if (!pictures.TryGetValue(fileName, out Texture? picture))
        {
            picture = graphics.CreateTexture(Image.Load(data, fileName), smallerCopies: SmallerCopies);
            pictures.Add(fileName, picture);
        }

        return picture;
    }

    /// <summary>Reads pictures before the first room is there, so that no room has to wait for one.</summary>
    /// <param name="fileNames">The files, such as from <see cref="RoomLook.ListPictures"/> and <see cref="ModelsFile.ListPictures"/>.</param>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or is not a picture.</exception>
    public void Prepare(IEnumerable<string> fileNames)
    {
        ArgumentNullException.ThrowIfNull(fileNames);

        foreach (string fileName in fileNames)
        {
            _ = Get(fileName);
        }
    }
}
