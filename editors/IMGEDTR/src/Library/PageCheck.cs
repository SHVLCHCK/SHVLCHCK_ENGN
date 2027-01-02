// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Pages;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Finds out whether the page that shows all pictures is as old as before the last new one, and says how to make it again.</summary>
/// <param name="engineFolder">The engine's repository, or an empty text when the editor does not run from it.</param>
internal sealed class PageCheck(string engineFolder)
{
    private const string Program = "dotnet run -c Release --project editors/IMGEDTR/art -- .";

    private BackgroundWork<string>? checking;

    /// <summary>The command that makes the page again, or an empty text when the page is right.</summary>
    public string Command { get; private set; } = "";

    /// <summary>The command, in the step in which somebody wants to copy it, and otherwise null.</summary>
    public string? CopiedText { get; private set; }

    public bool IsChecking => checking is not null;

    /// <summary>Compares the page with the library. It happens beside the program.</summary>
    public void Start(LibraryPictures pictures)
    {
        if (engineFolder.Length > 0)
        {
            checking = new BackgroundWork<string>(() => FindCommand(pictures));
        }
    }

    public void Step()
    {
        if (checking is { IsFinished: true })
        {
            Command = checking.Take(out _) ?? "";
            checking = null;
        }
    }

    public void Wait()
    {
        checking?.Wait();
    }

    /// <summary>Shows a few lines when the page is old, and otherwise nothing.</summary>
    public void Show(ToolScreen screen)
    {
        CopiedText = null;

        if (Command.Length == 0)
        {
            return;
        }

        screen.Separator();
        screen.Heading("The page is old");
        screen.Note($"{PicturePage.Path} and its web page do not show the library as it is now. Run this in the folder of the engine:");
        screen.Text(Command);

        if (screen.Button("Copy the command##page"))
        {
            CopiedText = Command;
        }

        screen.Hint("It makes both pages again, with a small image of each new picture.");
    }

    private string FindCommand(LibraryPictures pictures)
    {
        string path = Path.Combine(engineFolder, PicturePage.Path);

        // Git may have given the page other ends of lines.
        if (File.Exists(path) && ReadText(path).ReplaceLineEndings("\n") == PicturePage.Write(pictures))
        {
            return "";
        }

        string[] withoutImage =
        [
            .. pictures.Pictures
                .Select(picture => picture.Name)
                .Where(name => !File.Exists(Path.Combine(engineFolder, PicturePage.GetImagePath(name)))),
        ];
        return string.Join(' ', [Program, .. withoutImage]);
    }

    private static string ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(LibraryPictures.ErrorCode, $"Could not read '{path}'. {exception.Message}", exception);
        }
    }
}
