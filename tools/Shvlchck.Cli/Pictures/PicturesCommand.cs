// 270101_code
// 270101_documentation
using Shvlchck.Cli.Setup;
using Shvlchck.Core;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Cli.Pictures;

/// <summary>Lists the pictures that a new game can use.</summary>
internal sealed class PicturesCommand(TextWriter output, TextWriter errors)
{
    /// <summary>Lists the pictures that fit, each with the sentence that says what can be seen.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    /// <param name="options">What to look for. Without any, all pictures but the reserved ones are listed.</param>
    public int List(string startingFolder, IReadOnlyList<string> options)
    {
        try
        {
            PictureFilter filter = PictureOptions.Read(options);
            using GameData library = GameData.OpenFolder(Path.Combine(Workplace.FindFrom(startingFolder).EngineFolder, PictureShelf.DataFolder));
            PictureShelf shelf = PictureShelf.Read(library);

            foreach (string problem in shelf.DescribeProblems())
            {
                errors.WriteLine(problem);
            }

            Write(shelf.Find(filter), filter);
            return ExitCode.Success;
        }
        catch (PictureOptionException exception)
        {
            errors.WriteLine(exception.Message);
            return ExitCode.WrongUsage;
        }
        catch (Exception exception) when (exception is SetupException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine(exception.Message);
            return ExitCode.Failed;
        }
    }

    private void Write(IReadOnlyList<LibraryPicture> pictures, PictureFilter filter)
    {
        if (pictures.Count == 0)
        {
            output.WriteLine("The library has no picture like that. Leave out an option to see more.");
            return;
        }

        foreach (IGrouping<PictureKind, LibraryPicture> kind in pictures.GroupBy(picture => picture.Card.Kind).OrderBy(kind => kind.Key))
        {
            output.WriteLine(PictureWords.DescribeAll(kind.Key));
            int width = kind.Max(picture => picture.Name.Length);

            foreach (LibraryPicture picture in kind)
            {
                output.WriteLine($"  {picture.Name.PadRight(width)}  {picture.Card.About} ({Describe(picture.Card)})");
            }

            output.WriteLine();
        }

        output.WriteLine(pictures.Count == 1 ? "1 picture." : $"{pictures.Count} pictures.");
        output.WriteLine("docs/man/Pictures.md shows them all, and docs/html/Pictures.html does in a browser.");

        if (!filter.IsForReserved)
        {
            output.WriteLine($"Our main characters are left out. {PictureOptions.Reserved} lists only those.");
        }
    }

    private static string Describe(PictureCard card)
    {
        return $"{PictureWords.Describe(card.Style)}, {PictureWords.Describe(card.View)}, {PictureWords.Describe(card.Size)}";
    }
}
