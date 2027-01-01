// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>Draws a picture of the library again with other colors, without writing anything.</summary>
internal sealed class PictureRecolor
{
    private readonly LibraryPicture picture;

    /// <summary>The files of the recipe, by their names in its folder.</summary>
    private readonly Dictionary<string, byte[]> recipe;

    /// <summary>What the picture has beside what is drawn, such as the movements of a cartoon figure, by the names in its folder.</summary>
    private readonly Dictionary<string, byte[]> otherFiles;

    private PictureRecolor(LibraryPicture picture, Dictionary<string, byte[]> recipe, Dictionary<string, byte[]> otherFiles)
    {
        this.picture = picture;
        this.recipe = recipe;
        this.otherFiles = otherFiles;
    }

    /// <summary>Reads the recipe of a picture.</summary>
    /// <param name="library">The data with the library.</param>
    /// <param name="picture">A picture for which <see cref="RecipeColors.FindReasonAgainst"/> finds no reason.</param>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be read.</exception>
    public static PictureRecolor Read(GameData library, LibraryPicture picture)
    {
        string recipeStart = LibraryPictures.GetPath(picture.Name, LibraryPictures.RecipeFolder) + '/';
        string pictureStart = LibraryPictures.GetPath(picture.Name, string.Empty);
        return new PictureRecolor(
            picture,
            ReadFiles(library, library.FileNames.Where(name => name.StartsWith(recipeStart, StringComparison.Ordinal)), recipeStart),
            ReadFiles(library, picture.FileNames, pictureStart));
    }

    /// <summary>Finds the colors of the picture.</summary>
    /// <exception cref="ShvlchckException">Thrown when the recipe has none.</exception>
    public RecipeColors ReadColors()
    {
        return RecipeColors.Read(recipe, picture.Name);
    }

    /// <summary>Gives the files of the recipe with other colors, by their names in its folder.</summary>
    public IReadOnlyDictionary<string, byte[]> WriteRecipe(RecipeColors colors)
    {
        return new Dictionary<string, byte[]>(recipe) { [colors.FileName] = Encoding.UTF8.GetBytes(colors.WriteText()) };
    }

    /// <summary>Draws the picture with other colors.</summary>
    /// <param name="colors">The colors.</param>
    /// <param name="name">The name that its files get.</param>
    /// <returns>All its files without the card and the recipe, by their names in its folder.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file of the recipe has a mistake.</exception>
    public IReadOnlyDictionary<string, byte[]> Draw(RecipeColors colors, string name)
    {
        using GameData files = GameData.OpenFiles(WriteRecipe(colors), $"the recipe of {picture.Name} with new colors");
        Drawing.DrawnPicture drawn = RecipeDrawing.Draw(files, picture with { Name = name });
        Dictionary<string, byte[]> result = otherFiles.ToDictionary(file => Rename(file.Key, name), file => file.Value);

        foreach ((string ending, Image sheet) in drawn.Sheets)
        {
            result[$"{name}{ending}.png"] = sheet.ToPng();
        }

        foreach ((string ending, string text) in drawn.Texts)
        {
            result[$"{name}{ending}.json"] = Encoding.UTF8.GetBytes(text);
        }

        return result;
    }

    /// <summary>Draws the picture with other colors, as data that can be read like the library itself.</summary>
    /// <param name="colors">The colors.</param>
    /// <exception cref="ShvlchckException">Thrown when a file of the recipe has a mistake.</exception>
    public GameData DrawData(RecipeColors colors)
    {
        Dictionary<string, byte[]> files = Draw(colors, picture.Name).ToDictionary(file => LibraryPictures.GetPath(picture.Name, file.Key), file => file.Value);
        return GameData.OpenFiles(files, "the picture with new colors");
    }

    private static Dictionary<string, byte[]> ReadFiles(GameData library, IEnumerable<string> names, string start)
    {
        return names.ToDictionary(name => name[start.Length..], library.ReadBytes);
    }

    /// <summary>The files of a picture begin with its name.</summary>
    private string Rename(string fileName, string name)
    {
        return fileName.StartsWith(picture.Name, StringComparison.Ordinal) ? name + fileName[picture.Name.Length..] : fileName;
    }
}
