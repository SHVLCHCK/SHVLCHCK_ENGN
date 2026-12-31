// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Cli.Setup;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.New;

/// <summary>Makes a new game in a folder of its own, which uses the engine without ever changing it.</summary>
/// <remarks>
/// The game's files come from a template such as games/prototypes/Starter, like those of a game in the repository. The files around them come from
/// New/OutsideGame. build/Shvlchck.OutsideGame.targets says how such a game is built.
/// </remarks>
internal static partial class OutsideGame
{
    private const string TemplatesFolder = "tools/Shvlchck.Cli/New/OutsideGame";

    /// <summary>
    /// Without this ending, the templates would count for the engine itself. An AI model would follow the AGENTS.md, for example.
    /// </summary>
    private const string TemplateExtension = ".template";

    /// <summary>Where the game keeps its copy of the engine's schemas. Each build brings the copy up to date.</summary>
    private const string SchemasFolder = "engine/schemas";

    /// <summary>In the templates, this stands for the file with the texts that name keys.</summary>
    private const string HelpFilePlace = "HELP-FILE";

    /// <summary>Files of the engine that every game needs just as they are.</summary>
    private static readonly string[] SharedFiles = [".editorconfig", "global.json"];

    /// <param name="engineFolder">The engine's repository.</param>
    /// <param name="template">The game from which this one is made.</param>
    /// <param name="gameFolder">The full path of the new folder.</param>
    /// <param name="name">The name of the game.</param>
    /// <exception cref="NewGameException">The folder cannot be used. The message says why, and nothing was made.</exception>
    public static void Create(string engineFolder, IGameTemplate template, string gameFolder, GameName name)
    {
        NewGameFolder.ThrowIfUnusable(engineFolder, gameFolder, name);

        string sourceFolder = Path.Combine(engineFolder, template.FolderBesideNewGames);
        template.CopyGame(gameFolder, name, Adapt);
        template.CopyTests(Path.Combine(gameFolder, "tests"), name, Adapt);

        CopyTemplates(Path.Combine(engineFolder, TemplatesFolder), gameFolder, name, template.HelpFile);
        CopyFiles(Directory.GetFiles(Path.Combine(engineFolder, "schemas"), "*.json"), Path.Combine(gameFolder, SchemasFolder));
        CopyFiles(SharedFiles.Select(file => Path.Combine(engineFolder, file)), gameFolder);
        File.WriteAllText(Path.Combine(gameFolder, Workplace.EngineFolderFileName), engineFolder + Environment.NewLine);
        EngineVersionFile.Write(gameFolder, SchemasFolder);

        string Adapt(string path, string text)
        {
            return ChangePaths(path, text, engineFolder, sourceFolder, template.FolderBesideNewGames);
        }
    }

    /// <summary>Changes the paths in a file of the template to those of a game in a folder of its own.</summary>
    private static string ChangePaths(string path, string text, string engineFolder, string sourceFolder, string templateFolder)
    {
        return Path.GetExtension(path) switch
        {
            ".csproj" => AdaptProject(text, templateFolder),
            ".json" => AdaptSchemaPath(path, text, engineFolder, sourceFolder),
            _ => AdaptDocumentLinks(text)
                .Replace("in the folder of the repository", "in the folder of the game")
                .Replace($"{templateFolder}/", ""),
        };
    }

    /// <summary>Links to the engine's documents lead to its pages on GitHub, however deep in the game the page is.</summary>
    private static string AdaptDocumentLinks(string text)
    {
        return EngineDocumentLinks().Replace(text, EnginePages.DocumentsAddress);
    }

    /// <summary>The engine's libraries come from build/Shvlchck.OutsideLibraries.targets instead.</summary>
    private static string AdaptProject(string text, string templateFolder)
    {
        string withoutLibraries = EngineReferences().Replace(text, "").Replace($"../../{templateFolder}/", "../");
        return EngineTestFiles().Replace(withoutLibraries, "$(RepositoryRoot)tests/");
    }

    /// <summary>A path to a schema of the engine becomes one to the copy in the game's folder. The game's own stay as they are.</summary>
    private static string AdaptSchemaPath(string path, string text, string engineFolder, string sourceFolder)
    {
        string engineSchemas = Path.Combine(engineFolder, "schemas");

        return SchemaPath().Replace(text, match =>
        {
            string fileFolder = Path.GetDirectoryName(path)!;
            string schemaPath = Path.GetFullPath(Path.Combine(fileFolder, match.Value));

            return Path.GetDirectoryName(schemaPath) == Path.GetFullPath(engineSchemas)
                ? Path.GetRelativePath(fileFolder, Path.Combine(sourceFolder, SchemasFolder, Path.GetFileName(schemaPath)))
                    .Replace('\\', '/')
                : match.Value;
        });
    }

    private static void CopyTemplates(string templatesFolder, string gameFolder, GameName name, string helpFile)
    {
        foreach (string templatePath in Directory.EnumerateFiles(templatesFolder, "*" + TemplateExtension, SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(templatesFolder, templatePath)[..^TemplateExtension.Length];
            string targetPath = Path.Combine(gameFolder, StarterCopy.ReplaceName(relativePath, name));
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            File.WriteAllText(targetPath, StarterCopy.ReplaceName(File.ReadAllText(templatePath).Replace(HelpFilePlace, helpFile), name));
        }
    }

    private static void CopyFiles(IEnumerable<string> sourcePaths, string targetFolder)
    {
        Directory.CreateDirectory(targetFolder);

        foreach (string sourcePath in sourcePaths)
        {
            File.Copy(sourcePath, Path.Combine(targetFolder, Path.GetFileName(sourcePath)));
        }
    }

    /// <summary>Whole lines, such as one that names Shvlchck.Engine.csproj in the engine's src folder.</summary>
    [GeneratedRegex(@"(?m)^[ \t]*<ProjectReference Include=""\.\./\.\./\.\./src/[^>]*/>\r?\n")]
    private static partial Regex EngineReferences();

    /// <summary>The way from the project of the tests to those of the engine, whose classes it can use too.</summary>
    [GeneratedRegex(@"(?<=<Compile Include="")\.\./(?=Shared/|Shvlchck\.)")]
    private static partial Regex EngineTestFiles();

    /// <summary>The way up from a file of a game to the engine's docs folder, in a link. It takes at least three folders.</summary>
    [GeneratedRegex(@"(?<=\]\()(\.\./){3,}docs/")]
    private static partial Regex EngineDocumentLinks();

    /// <summary>The path in the "$schema" line of a data file.</summary>
    [GeneratedRegex(@"(?<=""\$schema"": "")\.\.?/[^""]+")]
    private static partial Regex SchemaPath();
}
