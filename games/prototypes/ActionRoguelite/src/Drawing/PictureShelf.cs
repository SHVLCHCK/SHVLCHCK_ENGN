// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Keeps the pictures that all rooms share, so that going into a room reads no file and makes only its shapes.</summary>
/// <param name="data">The game's data.</param>
/// <param name="graphics">The graphics card.</param>
internal sealed class PictureShelf(GameData data, GraphicsDevice graphics)
{
    /// <summary>Everything in a room is seen at a slant and from far away, so its pictures need smaller copies to stay calm.</summary>
    private const int SmallerCopies = 6;

    private readonly Dictionary<string, Texture> pictures = [];

    /// <summary>Gives a picture. The first time, it is read from its file.</summary>
    public Texture Get(string fileName)
    {
        if (!pictures.TryGetValue(fileName, out Texture? picture))
        {
            picture = graphics.CreateTexture(Image.Load(data, fileName), smallerCopies: SmallerCopies);
            pictures.Add(fileName, picture);
        }

        return picture;
    }

    /// <summary>Reads all pictures that the shapes of rooms can have, before the first room is there.</summary>
    public void Prepare(IEnumerable<string> fileNames)
    {
        foreach (string fileName in fileNames)
        {
            _ = Get(fileName);
        }
    }
}
