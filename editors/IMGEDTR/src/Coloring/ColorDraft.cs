// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The new colors of one picture, as long as they are not saved. It stays until the program is closed.</summary>
internal sealed class ColorDraft
{
    private ColorDraft(LibraryPicture picture, PictureRecolor recolor, RecipeColors first)
    {
        Picture = picture;
        Recolor = recolor;
        First = first;
        History = new ChangeHistory<RecipeColors>(first);
        About = picture.Card.About;
    }

    public LibraryPicture Picture { get; }

    /// <summary>Draws the picture with the new colors.</summary>
    public PictureRecolor Recolor { get; }

    /// <summary>The colors of the library.</summary>
    public RecipeColors First { get; }

    public ChangeHistory<RecipeColors> History { get; }

    public RecipeColors Colors => History.Current;

    /// <summary>The colors whose tones are shown one by one, by their paths.</summary>
    public HashSet<string> OpenGroups { get; } = [];

    /// <summary>The name for the new picture, as somebody wrote it.</summary>
    public string Title { get; set; } = "";

    /// <summary>What can be seen in the new picture. It begins with the sentence of the first one.</summary>
    public string About { get; set; }

    /// <summary>Reads the colors of a picture. It takes a moment, so it happens beside the program.</summary>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static ColorDraft Read(GameData data, LibraryPicture picture)
    {
        PictureRecolor recolor = PictureRecolor.Read(data, picture);
        IEnumerable<Image> sheets = picture.FileNames
            .Where(name => name.EndsWith(".png", StringComparison.Ordinal))
            .Select(name => Image.Load(data, name));
        return new ColorDraft(picture, recolor, recolor.ReadColors().SortBy(sheets));
    }
}
