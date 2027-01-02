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

    /// <summary>Whether the library is packed into the program, as in the download. Nothing can change it then. <see cref="SourceNeeded"/> says so.</summary>
    public bool IsPacked => Data.Folder is null;

    /// <summary>What a packed library cannot do, when the screen says so in this step, and otherwise null.</summary>
    public string? Refusal { get; private set; }

    /// <summary>Gives the sentence for what a packed library cannot do. It is shown in the place of a button.</summary>
    /// <param name="wish">What the person wants, such as "add a picture".</param>
    public string Refuse(string wish)
    {
        Refusal = SourceNeeded.To(wish);
        return Refusal;
    }

    /// <summary>Call it at the beginning of a step.</summary>
    public void ForgetRefusal()
    {
        Refusal = null;
    }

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
