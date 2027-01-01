// 270101_code
// 270101_documentation
using Shvlchck.Cli.Export;
using Shvlchck.Cli.New.Corners;
using Shvlchck.Cli.Setup;

namespace Shvlchck.Cli.New;

/// <summary>
/// Makes a new game from games/Blank, or from a corner of games/CommonGround. Both are real games with tests of their own, so a copy
/// always works.
/// </summary>
internal sealed class NewCommand(TextWriter output, TextWriter errors)
{
    private const string SolutionName = "Shvlchck.slnx";

    /// <summary>Where our own games are. A new game may not have the name of one, because their projects would clash.</summary>
    private const string PrototypesFolder = "games/prototypes";

    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    /// <param name="name">The name of the game, such as StarCatch.</param>
    /// <param name="gameFolder">
    /// An empty or new folder outside the repository for the game. Without it, the game is made in the repository.
    /// </param>
    /// <param name="cornerName">The corner of Common Ground from which the game starts, such as green. Without it, that is Blank.</param>
    /// <param name="extraNames">What the game begins with, such as <c>music,best-times</c>. A corner has everything already.</param>
    public int Run(string startingFolder, string name, string? gameFolder = null, string? cornerName = null, string? extraNames = null)
    {
        try
        {
            Workplace workplace = Workplace.FindFrom(startingFolder);
            GameName gameName = new(name);
            IReadOnlyList<GameExtra> extras = GameExtra.Find(extraNames);
            IGameTemplate template = cornerName is null
                ? new BlankTemplate(workplace.EngineFolder, extras)
                : new CornerTemplate(workplace.EngineFolder, cornerName);

            if (gameFolder is not null)
            {
                CreateOutside(workplace.EngineFolder, template, gameFolder, gameName);
            }
            else if (workplace.OutsideGameFolder is null)
            {
                CreateInRepository(workplace.EngineFolder, template, gameName);
            }
            else
            {
                throw new NewGameException(
                    "Say where the new game should be, with a folder after its name. Without one it would be made in the engine's "
                        + "folder, which a game must not change.");
            }

            if (cornerName is null)
            {
                WriteExtras(extras);
            }

            return ExitCode.Success;
        }
        catch (Exception exception) when (exception
            is NewGameException or SetupException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"New failed. {exception.Message}");
            return ExitCode.Failed;
        }
    }

    private void CreateInRepository(string repositoryFolder, IGameTemplate template, GameName name)
    {
        string gameFolder = $"games/{name.Code}";
        string sourceFolder = $"{gameFolder}/{ExportedProgram.SourceFolderName}";
        string testsFolder = $"tests/Shvlchck.{name.Code}.Tests";
        ThrowIfTaken(repositoryFolder, gameFolder);
        ThrowIfTaken(repositoryFolder, $"{PrototypesFolder}/{name.Code}");
        ThrowIfTaken(repositoryFolder, testsFolder);

        // The solution comes first, because it is the only file here that can have a problem of its own.
        string solutionPath = Path.Combine(repositoryFolder, SolutionName);
        string solution = File.ReadAllText(solutionPath);
        solution = SolutionFile.AddProject(solution, "games", $"{sourceFolder}/{name.Code}.csproj");
        solution = SolutionFile.AddProject(solution, "tests", $"{testsFolder}/Shvlchck.{name.Code}.Tests.csproj");

        template.CopyGame(Path.Combine(repositoryFolder, gameFolder), name);
        template.CopyTests(Path.Combine(repositoryFolder, testsFolder), name);
        EngineVersionFile.Write(Path.Combine(repositoryFolder, gameFolder), "../../schemas");
        File.WriteAllText(solutionPath, solution);

        WriteOrigin(template);
        output.WriteLine($"""
            Created the game in {gameFolder} and its test in {testsFolder}, and added both to {SolutionName}.
            The title and publisher that players see are in {sourceFolder}/data/game.json.
            The menus and their texts are in {sourceFolder}/data/menus.json.
            Players read {gameFolder}/docs/man/README.md, so change it along with the game.
            Visitors find the game through games/README.md, so add it there.

            Play it:           dotnet run --project {sourceFolder}
            Test it:           dotnet test --project {testsFolder}
            Check its data:    dotnet run --project tools/Shvlchck.Cli -- check {gameFolder}
            Look at it:        dotnet run --project tools/Shvlchck.Cli -- run {gameFolder} --steps 120 --screenshots end
            Take a place of Common Ground, such as a fight: dotnet run --project tools/Shvlchck.Cli -- add

            docs/man/AI-Guide.md explains how to go on.
            """);
    }

    private void CreateOutside(string engineFolder, IGameTemplate template, string gameFolder, GameName name)
    {
        string fullGameFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameFolder));
        OutsideGame.Create(engineFolder, template, fullGameFolder, name);

        WriteOrigin(template);
        output.WriteLine($"""
            Created the game in {fullGameFolder}. It uses the engine in {engineFolder}, and never changes it.
            If the engine moves, write its new path in {Workplace.EngineFolderFileName}. No other file has it.
            AGENTS.md says how to work on the game. An AI model should read it first.
            The title and publisher that players see are in src/data/game.json.
            The menus and their texts are in src/data/menus.json.
            Players read docs/man/README.md, so change it along with the game.

            Run everything in the game's folder: cd "{fullGameFolder}"

            Play it:           dotnet run --project src
            Test it:           dotnet test
            Check its data:    dotnet run --project engine -- check .
            Look at it:        dotnet run --project engine -- run . --steps 120 --screenshots end
            Give it to others: dotnet run --project engine -- export .
            Take a place of Common Ground, such as a fight: dotnet run --project engine -- add

            {Path.Combine(engineFolder, "docs", "man", "AI-Guide.md")} explains how to go on.
            """);
    }

    /// <summary>Nobody is asked anything, so this line says what else there is.</summary>
    private void WriteExtras(IReadOnlyList<GameExtra> extras)
    {
        GameExtra[] others = [.. GameExtra.All.Except(extras)];

        if (others.Length > 0)
        {
            output.WriteLine();
            output.WriteLine($"A new game can also begin with {string.Join(", or with ", others.Select(extra => $"{extra.Name} ({extra.About})"))}: "
                + $"--with {string.Join(',', others.Select(extra => extra.Name))} at the end of the command.");
        }
    }

    private void WriteOrigin(IGameTemplate template)
    {
        if (template.Origin is string origin)
        {
            output.WriteLine($"{origin} The README.md beside its code says what is where.");
        }
    }

    private static void ThrowIfTaken(string repositoryFolder, string folder)
    {
        if (Path.Exists(Path.Combine(repositoryFolder, folder)))
        {
            throw new NewGameException($"{folder} already exists. Choose another name.");
        }
    }
}
