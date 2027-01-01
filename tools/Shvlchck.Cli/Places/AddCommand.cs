// 270101_code
// 270101_documentation
using Shvlchck.Cli.Setup;
using Shvlchck.Core;

namespace Shvlchck.Cli.Places;

/// <summary>Lists the places of Common Ground, and copies one into a game so that it can be played at once.</summary>
internal sealed class AddCommand(TextWriter output, TextWriter errors)
{
    /// <summary>Comes at the end when the files of a place may be replaced.</summary>
    public const string ReplaceOption = "--replace";

    /// <summary>Comes at the end to see what a place needs without copying it.</summary>
    public const string NeedsOption = "--needs";

    /// <summary>Lists all places, each with a sentence that says what is in it.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    public int List(string startingFolder)
    {
        return Run(() =>
        {
            CommonGround commonGround = FindCommonGround(startingFolder);
            int width = commonGround.Places.Max(place => place.Name.Length);

            foreach (Place place in commonGround.Places)
            {
                output.WriteLine($"  {place.Name.PadRight(width)}  {place.About}");
            }

            output.WriteLine();
            output.WriteLine($"{commonGround.Places.Count} places of Common Ground. In the folder of a game, copy one into it with: add <place>");
        });
    }

    /// <summary>Lists what a place needs, and copies nothing.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    /// <param name="name">The name from the list.</param>
    public int ShowNeeds(string startingFolder, string name)
    {
        return Run(() =>
        {
            CommonGround commonGround = FindCommonGround(startingFolder);
            WriteNeeds(commonGround.FindNeeds(commonGround.Find(name)));
        });
    }

    /// <summary>Copies a place with everything that it needs, or nothing.</summary>
    /// <param name="name">The name from the list.</param>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <param name="canReplace">Whether files of the same place may be replaced.</param>
    public int Add(string name, string gameFolder, bool canReplace)
    {
        return Run(() =>
        {
            GameProject project = GameProject.Open(gameFolder);
            CommonGround commonGround = new(project.Workplace.EngineFolder);
            PlaceNeeds needs = commonGround.FindNeeds(commonGround.Find(name));
            int count = new PlaceCopy(commonGround, needs, project).Copy(canReplace);
            WriteAdvice(needs, project, count);
        });
    }

    private void WriteNeeds(PlaceNeeds needs)
    {
        output.WriteLine($"{needs.Place.Name}: {needs.Place.About}");
        Write("code", needs.Code);
        Write("tests", needs.Tests);
        Write("data", needs.Data);
        Write("shared data", needs.SharedData);
        Write("schemas", needs.Schemas);
        Write("sounds", needs.Sounds);
        Write("actions", needs.Actions);
        Write("settings", needs.Settings);
        Write("libraries", needs.Libraries);

        void Write(string kind, IReadOnlyCollection<string> names)
        {
            if (names.Count > 0)
            {
                output.WriteLine($"  {kind}: {string.Join(", ", names)}");
            }
        }
    }

    private void WriteAdvice(PlaceNeeds needs, GameProject project, int count)
    {
        Workplace workplace = project.Workplace;
        bool isOutside = workplace.OutsideGameFolder is not null;
        string program = isOutside ? "src" : Path.GetRelativePath(workplace.EngineFolder, project.SourceFolder).Replace('\\', '/');
        string tests = isOutside ? "dotnet test" : $"dotnet test --project tests/Shvlchck.{project.Code}.Tests";
        string command = isOutside ? "dotnet run --project engine -- placeholders" : "dotnet run --project tools/Shvlchck.Cli -- placeholders " + program[..^"/src".Length];
        string page = Path.Combine(workplace.EngineFolder, "games", "Spaces", "src", needs.Place.TopFolder, "README.md");

        output.WriteLine($"""
            Added {needs.Place.Name} to {project.Game.Title}. {count} files are new or changed, and the title screen has a line "{needs.Place.Title}".
            Its code is in src/{needs.Place.CodeFolder}, and its data in src/data/{needs.Place.Name}. Both belong to the game now, so change them as you like.
            {page} explains it.

            Play it:           dotnet run --project {program} -- {needs.Place.Name}
            Test it:           {tests}
            See the stand-ins: {command}

            Say in docs/man/README.md what the player does there.
            """);
    }

    private static CommonGround FindCommonGround(string startingFolder)
    {
        return new CommonGround(Workplace.FindFrom(startingFolder).EngineFolder);
    }

    private int Run(Action work)
    {
        try
        {
            work();
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception is PlaceException or SetupException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine(exception.Message);
            return ExitCode.Failed;
        }
    }
}
