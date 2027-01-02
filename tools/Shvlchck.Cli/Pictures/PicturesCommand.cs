// 270101_code
// 270101_documentation
using Shvlchck.Cli.Setup;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Cli.Pictures;

/// <summary>Lists the pictures that a new game can use, and copies one into a game.</summary>
internal sealed class PicturesCommand(TextWriter output, TextWriter errors)
{
    /// <summary>Lists the pictures that fit, each with the sentence that says what can be seen.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    /// <param name="options">What to look for. Without any, all pictures but the reserved ones are listed.</param>
    public int List(string startingFolder, IReadOnlyList<string> options)
    {
        return Run(startingFolder, () => PictureOptions.Read(options), (_, shelf, filter) =>
        {
            Write(shelf.Find(filter), filter);
            return ExitCode.Success;
        });
    }

    /// <summary>Copies a picture into the data folder of a game, and says how the game shows it. Nothing is replaced unless that was asked for.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    /// <param name="pictureName">The name from the list, or the name that people read.</param>
    /// <param name="programPath">The folder of the game.</param>
    /// <param name="options">Whether it may be one of our main characters, and whether other files may be replaced.</param>
    public int Copy(string startingFolder, string pictureName, string programPath, IReadOnlyList<string> options)
    {
        return Run(startingFolder, () => PictureOptions.ReadForCopy(options), (library, shelf, chosen) =>
        {
            if (shelf.FindByName(pictureName) is not LibraryPicture picture)
            {
                errors.WriteLine(DescribeUnknown(pictureName, shelf));
                return ExitCode.Failed;
            }

            if (picture.IsReserved && !chosen.IsForReserved)
            {
                errors.WriteLine(
                    $"Nothing was copied. '{picture.Name}' is one of our main characters, and those belong to our own stories. Choose another picture, or draw "
                        + $"somebody new. If this game is one of our stories, add {PictureOptions.Reserved} at the end.");
                return ExitCode.Failed;
            }

            GameFolder game = GameFolder.Open(programPath);
            PictureCopies copies = new(library, game);
            IReadOnlyList<string> inTheWay = copies.Copy(picture, chosen.CanReplace);

            if (inTheWay.Count > 0)
            {
                errors.WriteLine(
                    $"Nothing was copied, because {game.Title} has other files with these names: {string.Join(", ", inTheWay)}. "
                        + $"Add {PictureOptions.Replace} at the end to replace them, which cannot be undone.");
                return ExitCode.Failed;
            }

            output.WriteLine($"Copied {picture.Name} to {copies.GetFolder(picture)}");
            WriteAdvice(PictureAdvice.Create(picture, new PictureFiles(library)), game);
            return ExitCode.Success;
        });
    }

    private static string DescribeUnknown(string pictureName, LibraryPictures shelf)
    {
        IReadOnlyList<string> similar = shelf.FindSimilarNames(pictureName);
        string nearest = similar.Count == 0 ? string.Empty : $" Did you mean {string.Join(", ", similar)}?";
        return $"There is no picture '{pictureName}'.{nearest} The pictures command without anything after it lists them all.";
    }

    private void WriteAdvice(PictureAdvice advice, GameFolder game)
    {
        foreach (string line in advice.Lines)
        {
            output.WriteLine(line);
        }

        output.WriteLine($"\"{advice.Section}\" in docs/man/AI-Guide.md has an example.");

        if (advice.Library is string needed && !game.Uses(needed))
        {
            output.WriteLine($"The game does not use {needed} yet. Add it to its project file, as the example shows.");
        }
    }

    /// <summary>Opens the library, and turns everything that can go wrong into a message.</summary>
    private int Run<TOptions>(string startingFolder, Func<TOptions> readOptions, Func<GameData, LibraryPictures, TOptions, int> use)
    {
        try
        {
            TOptions options = readOptions();
            using GameData library = GameData.OpenFolder(Path.Combine(Workplace.FindFrom(startingFolder).EngineFolder, LibraryPictures.DataFolder));
            LibraryPictures shelf = LibraryPictures.Load(library);

            foreach (string problem in shelf.DescribeProblems())
            {
                errors.WriteLine(problem);
            }

            return use(library, shelf, options);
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
        output.WriteLine("Copy one into a game with: pictures <picture> <program>");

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
