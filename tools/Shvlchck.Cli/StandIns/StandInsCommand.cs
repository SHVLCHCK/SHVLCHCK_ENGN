// 270101_code
// 270101_documentation
using Shvlchck.Cli.Places;
using Shvlchck.Cli.Setup;
using Shvlchck.Core;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Cli.StandIns;

/// <summary>Lists what in a game only stands in for something real, and puts real things in its place.</summary>
internal sealed class StandInsCommand(TextWriter output, TextWriter errors)
{
    /// <summary>The part of the guide that shows how a picture takes the place of a block.</summary>
    public const string GuideSection = StandInFinder.GuideSection;

    /// <summary>Lists every stand-in, with the lines that use it.</summary>
    /// <param name="gameFolder">The folder of the game.</param>
    public int List(string gameFolder)
    {
        return Run(gameFolder, project =>
        {
            Workplace workplace = project.Workplace;
            StandInFinder finder = new(workplace.EngineFolder, project.SourceFolder);
            IReadOnlyList<StandIn> files = finder.FindFiles();
            IReadOnlyList<GameLine> drawing = finder.FindDrawing();
            WriteFiles(files);
            WriteDrawing(drawing, workplace);
            WriteValues(finder.FindValues());

            output.WriteLine(files.Count + drawing.Count == 0
                ? $"{project.Game.Title} has no stand-ins."
                : $"{project.Game.Title} has {DescribeCount(files.Count, drawing.Count)}.");
        });
    }

    /// <summary>Puts a picture of the library, or a file of the game, where a stand-in was.</summary>
    /// <param name="oldName">The name of the stand-in, such as <c>placeholder_person</c>.</param>
    /// <param name="newName">The name of a picture in the library, or the path of a file in the data folder of the game.</param>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <param name="canReplace">Whether other files of the game with the names of the new picture may be replaced.</param>
    public int Swap(string oldName, string newName, string gameFolder, bool canReplace)
    {
        return Run(gameFolder, project =>
        {
            Workplace workplace = project.Workplace;
            StandIn old = FindStandIn(new StandInFinder(workplace.EngineFolder, project.SourceFolder), oldName, workplace);
            using GameData library = GameData.OpenFolder(Path.Combine(workplace.EngineFolder, LibraryPictures.DataFolder));
            SwapResult result = new StandInSwap(project.Sources, library).Swap(old, newName, canReplace);

            if (result.InTheWay.Count > 0)
            {
                throw new StandInException(
                    $"Nothing was swapped, because {project.Game.Title} has other files with these names: {string.Join(", ", result.InTheWay)}. "
                        + $"Add {AddCommand.ReplaceOption} at the end to replace them, which cannot be undone.");
            }

            output.WriteLine($"Swapped {old.Name} for {string.Join(" and ", result.NewFiles)}.");
            Write("These files name it now", result.Changed);
            Write("These are deleted", result.Deleted);

            if (result.MissingMovements.Count > 0)
            {
                output.WriteLine(
                    $"The new picture does not have these movements, which the old one had: {string.Join(", ", result.MissingMovements)}. "
                        + "Change the code that asks for them.");
            }

            output.WriteLine("Look at the game now. A new picture can have another size, and the numbers for that are in the files above.");
        });
    }

    /// <summary>Says in a few words how many stand-ins there are. The export command uses it too.</summary>
    public static string DescribeCount(int files, int lines)
    {
        string[] parts =
        [
            .. files == 0 ? Array.Empty<string>() : [files == 1 ? "1 file that stands in for a real one" : $"{files} files that stand in for real ones"],
            .. lines == 0 ? Array.Empty<string>() : [lines == 1 ? "1 line that draws blocks instead of pictures" : $"{lines} lines that draw blocks instead of pictures"],
        ];
        return string.Join(" and ", parts);
    }

    private static string DescribeGuide(Workplace workplace)
    {
        return $"\"{GuideSection}\" in {Path.Combine(workplace.EngineFolder, "docs", "man", "AI-Guide.md")} shows how a picture takes their place.";
    }

    private static StandIn FindStandIn(StandInFinder finder, string name, Workplace workplace)
    {
        string wanted = Path.GetFileNameWithoutExtension(name);
        wanted = wanted.StartsWith(StandInFinder.Prefix, StringComparison.OrdinalIgnoreCase) ? wanted : StandInFinder.Prefix + wanted;
        string folder = (Path.GetDirectoryName(name) ?? "").Replace('\\', '/');
        IReadOnlyList<StandIn> all = finder.FindFiles();
        StandIn[] found = [.. all.Where(standIn => string.Equals(standIn.Name, wanted, StringComparison.OrdinalIgnoreCase)
            && (folder.Length == 0 || standIn.Files[0].StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)))];

        return found switch
        {
            [StandIn only] => only,
            [] => throw new StandInException(DescribeUnknown(finder, name, wanted, all, workplace)),
            _ => throw new StandInException(
                $"There are several stand-ins with this name: {string.Join(", ", found.Select(standIn => standIn.Files[0]))}. Write the folder too."),
        };
    }

    /// <summary>Most blocks have no file at all, so the message says where the code draws them.</summary>
    private static string DescribeUnknown(StandInFinder finder, string name, string wanted, IReadOnlyList<StandIn> all, Workplace workplace)
    {
        string? values = finder.FindValues().FirstOrDefault(file => string.Equals(Path.GetFileNameWithoutExtension(file), wanted, StringComparison.OrdinalIgnoreCase));
        IReadOnlyList<GameLine> drawing = finder.FindDrawing();
        List<string> lines =
        [
            values is null
                ? $"The game has no file '{name}' that stands in for another."
                : $"{values} holds only numbers and texts. Change them in the file, and give it a name without {StandInFinder.Prefix} when you like.",
        ];

        if (all.Count > 0)
        {
            lines.Add($"These can be swapped: {string.Join(", ", all.Select(standIn => standIn.Name).Distinct())}.");
        }

        if (drawing.Count > 0)
        {
            lines.Add("Blocks are drawn by code and have no file. These lines draw them:");
            lines.AddRange(drawing.Select(line => $"  {line}  {line.Text}"));
            lines.Add(DescribeGuide(workplace));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private void WriteFiles(IReadOnlyList<StandIn> files)
    {
        foreach (StandIn standIn in files)
        {
            output.WriteLine(string.Join(", ", standIn.Files));
            output.WriteLine(standIn.Uses.Count == 0 ? "  Nothing uses it." : string.Join(Environment.NewLine, standIn.Uses.Select(use => $"  {use}")));
        }

        if (files.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Put a picture of the library or a file of your own in its place with: swap <placeholder> <picture or file>");
            output.WriteLine();
        }
    }

    private void WriteDrawing(IReadOnlyList<GameLine> drawing, Workplace workplace)
    {
        if (drawing.Count == 0)
        {
            return;
        }

        output.WriteLine("These lines draw blocks where a picture could be:");

        foreach (GameLine line in drawing)
        {
            output.WriteLine($"  {line}  {line.Text}");
        }

        output.WriteLine(DescribeGuide(workplace));
        output.WriteLine();
    }

    private void WriteValues(IReadOnlyList<string> values)
    {
        if (values.Count > 0)
        {
            output.WriteLine($"These hold only numbers and texts, which you can change as they are: {string.Join(", ", values)}");
            output.WriteLine();
        }
    }

    private void Write(string heading, IReadOnlyCollection<string> files)
    {
        if (files.Count > 0)
        {
            output.WriteLine($"{heading}: {string.Join(", ", files)}");
        }
    }

    private int Run(string gameFolder, Action<GameProject> use)
    {
        try
        {
            use(GameProject.Open(gameFolder));
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception is PlaceException or StandInException or SetupException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine(exception.Message);
            return ExitCode.Failed;
        }
    }
}
