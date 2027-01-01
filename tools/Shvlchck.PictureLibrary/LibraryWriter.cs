// 270101_code
// 270101_documentation
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using Shvlchck.Core;
using Shvlchck.PictureLibrary.Drawing;
using Shvlchck.PictureLibrary.Pages;

namespace Shvlchck.PictureLibrary;

/// <summary>Draws the pictures of the library again, and makes the page that shows them.</summary>
public static class LibraryWriter
{
    /// <summary>So many pictures are drawn at the same time. More would leave nothing of the computer for others.</summary>
    private static readonly int PicturesAtOnce = Math.Max(1, Environment.ProcessorCount / 2);

    /// <summary>Draws and saves pictures, their small images and the page.</summary>
    /// <param name="engineFolder">The folder of the engine.</param>
    /// <param name="names">The pictures to draw, or nothing for all of them.</param>
    /// <returns>How many were drawn.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no picture with such a name, when a file has a mistake, and after everything was drawn when a card says another size.
    /// </exception>
    public static int Save(string engineFolder, IReadOnlyList<string> names)
    {
        string libraryFolder = Path.Combine(engineFolder, LibraryPictures.DataFolder);
        using GameData data = GameData.OpenFolder(libraryFolder);
        LibraryPictures shelf = LibraryPictures.Load(data);
        LibraryPicture[] chosen = [.. shelf.Pictures.Where(picture => names.Count == 0 || names.Contains(picture.Name))];

        if (names.Except(chosen.Select(picture => picture.Name)).FirstOrDefault() is string unknown)
        {
            throw new ShvlchckException(LibraryPictures.ErrorCode, $"There is no picture '{unknown}'. The names are the folders in {libraryFolder}/{LibraryPictures.Folder}.");
        }

        Directory.CreateDirectory(Path.Combine(engineFolder, PicturePage.ImageFolder));
        ConcurrentBag<string> wrongSizes = [];

        try
        {
            Parallel.ForEach(chosen, new ParallelOptions { MaxDegreeOfParallelism = PicturesAtOnce }, picture =>
            {
                if (Save(engineFolder, libraryFolder, picture) is string wrongSize)
                {
                    wrongSizes.Add(wrongSize);
                }
            });
        }
        catch (AggregateException exception) when (exception.InnerExceptions.OfType<ShvlchckException>().FirstOrDefault() is ShvlchckException mistake)
        {
            ExceptionDispatchInfo.Throw(mistake);
        }

        File.WriteAllText(Path.Combine(engineFolder, PicturePage.Path), PicturePage.Write(shelf));

        if (!wrongSizes.IsEmpty)
        {
            throw new ShvlchckException(LibraryPictures.ErrorCode, string.Join(Environment.NewLine, wrongSizes.Order(StringComparer.Ordinal)));
        }

        return chosen.Length;
    }

    /// <summary>A finished picture stays as it is, and only its small image for the page is made.</summary>
    private static void SavePreview(string engineFolder, string libraryFolder, LibraryPicture picture)
    {
        string path = Path.Combine(libraryFolder, LibraryPictures.Folder, picture.Name, $"{picture.Name}.png");
        Graphics.Image image = Graphics.Image.FromPng(File.ReadAllBytes(path), path);
        PreviewImage.Create(image, picture.Card.Style).SavePng(Path.Combine(engineFolder, PicturePage.GetImagePath(picture.Name)));
    }

    /// <returns>What is wrong with the size on the card, or null.</returns>
    private static string? Save(string engineFolder, string libraryFolder, LibraryPicture picture)
    {
        if (RecipeDrawing.Draw(libraryFolder, picture) is not DrawnPicture drawn)
        {
            SavePreview(engineFolder, libraryFolder, picture);
            return null;
        }

        string start = Path.Combine(libraryFolder, LibraryPictures.Folder, picture.Name, picture.Name);

        foreach ((string ending, Graphics.Image sheet) in drawn.Sheets)
        {
            sheet.SavePng($"{start}{ending}.png");
        }

        foreach ((string ending, string text) in drawn.Texts)
        {
            File.WriteAllText($"{start}{ending}.json", text);
        }

        PreviewImage.Create(drawn.Shown, picture.Card.Style).SavePng(Path.Combine(engineFolder, PicturePage.GetImagePath(picture.Name)));

        return drawn.Size == picture.Card.Size
            ? null
            : $"{LibraryPictures.GetPath(picture.Name, PictureCard.FileName)}: 'size' has to be {{ \"width\": {drawn.Size.Width}, \"height\": {drawn.Size.Height} }}.";
    }
}
