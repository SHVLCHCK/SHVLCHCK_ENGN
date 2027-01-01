// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The library as it is now. Everything asks here, so that a new picture is there without a restart.</summary>
/// <param name="data">The data with the library.</param>
internal sealed class PictureShelf(GameData data)
{
    /// <summary>The data with the library. It knows only the files that were there when it was opened.</summary>
    public GameData Data { get; private set; } = data;

    public LibraryPictures Pictures { get; private set; } = LibraryPictures.Load(data);

    /// <summary>Goes on with the library as it was read again.</summary>
    public void Use(ReadLibrary library)
    {
        Data = library.Data;
        Pictures = library.Pictures;
    }
}

/// <summary>The library with everything that is in its folder by now.</summary>
/// <param name="Data">The data.</param>
/// <param name="Pictures">All pictures in it.</param>
internal sealed record ReadLibrary(GameData Data, LibraryPictures Pictures)
{
    /// <exception cref="ShvlchckException">Thrown when a card has a mistake.</exception>
    public static ReadLibrary Open(string dataFolder)
    {
        GameData data = GameData.OpenFolder(dataFolder);
        return new ReadLibrary(data, LibraryPictures.Load(data));
    }
}
