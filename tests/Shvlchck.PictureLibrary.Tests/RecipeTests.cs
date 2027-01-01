// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;
using Shvlchck.PictureLibrary.Pages;

namespace Shvlchck.PictureLibrary.Tests;

/// <summary>Draws the whole library again. It is in two classes, so that the cartoon figures, which take longest, do not wait for the others.</summary>
public sealed class RecipeTests
{
    public static TheoryData<PictureRecipe> Recipes { get; } = [.. Enum.GetValues<PictureRecipe>().Except([PictureRecipe.CartoonFigure])];

    [Theory]
    [MemberData(nameof(Recipes))]
    public void EachRecipeDrawsExactlyItsPicture(PictureRecipe recipe)
    {
        RecipeComparison.AssertAllAreTheSame(recipe);
    }
}

/// <summary>Draws the cartoon figures of the library again.</summary>
public sealed class CartoonFigureRecipeTests
{
    [Fact]
    public void EachRecipeDrawsExactlyItsPicture()
    {
        RecipeComparison.AssertAllAreTheSame(PictureRecipe.CartoonFigure);
    }
}

/// <summary>Compares what the recipes draw with what is saved.</summary>
internal static class RecipeComparison
{
    /// <summary>The other class draws at the same time, and a person may use the computer.</summary>
    private static readonly ParallelOptions Some = new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 4) };

    public static void AssertAllAreTheSame(PictureRecipe recipe)
    {
        LibraryPicture[] pictures = [.. RealLibrary.Shelf.Pictures.Where(picture => picture.Card.Recipe == recipe)];
        string?[] mistakes = new string?[pictures.Length];

        Parallel.For(0, pictures.Length, Some, index => mistakes[index] = FindMistake(pictures[index]));

        Assert.NotEmpty(pictures);
        Assert.Empty(mistakes.OfType<string>());
    }

    private static string? FindMistake(LibraryPicture picture)
    {
        Drawing.DrawnPicture drawn = RecipeDrawing.Draw(RealLibrary.Folder, picture)!;
        string start = Path.Combine(RealLibrary.Folder, LibraryPictures.Folder, picture.Name, picture.Name);
        string[] ownFiles =
        [
            .. drawn.Sheets.Keys.Select(ending => LibraryPictures.GetPath(picture.Name, $"{picture.Name}{ending}.png")),
            .. drawn.Texts.Keys.Select(ending => LibraryPictures.GetPath(picture.Name, $"{picture.Name}{ending}.json")),
            .. picture.Card.Recipe == PictureRecipe.CartoonFigure ? [LibraryPictures.GetPath(picture.Name, "movements.json")] : Array.Empty<string>(),
        ];

        if (!ownFiles.Order(StringComparer.Ordinal).SequenceEqual(picture.FileNames.Order(StringComparer.Ordinal)))
        {
            return $"{picture.Name} has the files {string.Join(", ", picture.FileNames)}, but its recipe makes {string.Join(", ", ownFiles)}.";
        }

        if (drawn.Size != picture.Card.Size)
        {
            return $"{picture.Name} is {PictureWords.Describe(drawn.Size)}, but its card says {PictureWords.Describe(picture.Card.Size)}.";
        }

        if (drawn.Texts.Any(text => text.Value != RealLibrary.ReadText($"{start}{text.Key}.json")))
        {
            return $"The .json file of {picture.Name} is not what its recipe makes.";
        }

        Image preview = PreviewImage.Create(drawn.Shown, picture.Card.Style);
        return drawn.Sheets.All(sheet => AreTheSame(sheet.Value, $"{start}{sheet.Key}.png"))
            && AreTheSame(preview, Path.Combine(RealLibrary.Engine, PicturePage.GetImagePath(picture.Name)))
                ? null
                : $"{picture.Name} or its small image looks different from what its recipe draws.";
    }

    private static bool AreTheSame(Image drawn, string path)
    {
        Image saved = RealLibrary.LoadImage(path);

        // What is drawn can have finer colors than a file, so it goes through the same file first.
        using TemporaryFolder folder = new();
        string copy = Path.Combine(folder.FullPath, "copy.png");
        drawn.SavePng(copy);
        Image again = RealLibrary.LoadImage(copy);
        return again.Width == saved.Width && again.Height == saved.Height && Enumerable.Range(0, saved.Height).All(y => IsRowTheSame(again, saved, y));
    }

    private static bool IsRowTheSame(Image first, Image second, int y)
    {
        for (int x = 0; x < first.Width; x++)
        {
            if (first.GetPixel(x, y) != second.GetPixel(x, y))
            {
                return false;
            }
        }

        return true;
    }
}
