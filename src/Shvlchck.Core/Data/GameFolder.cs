// 270101_code
// 270101_documentation
using System.Text;
using System.Text.Json;

namespace Shvlchck.Core.Data;

/// <summary>A file that a game gets a copy of.</summary>
/// <param name="Name">Its path from the data folder, which is the same in the library and in the game.</param>
/// <param name="Contents">What it holds in the library.</param>
internal readonly record struct CopiedFile(string Name, byte[] Contents);

/// <summary>A game on the disk that somebody works on, which gets copies of effects and pictures from the engine's libraries.</summary>
internal sealed class GameFolder
{
    /// <summary>The engine of a game outside the engine's repository, seen from the folder of the game.</summary>
    private const string OutsideEngine = "engine";

    private const string Schemas = "schemas";

    private readonly string folder;

    private GameFolder(string folder, string dataFolder, string title)
    {
        this.folder = folder;
        DataFolder = dataFolder;
        Title = title;
    }

    /// <summary>Gets the name of the game that players read.</summary>
    public string Title { get; }

    /// <summary>Gets the whole path of the data folder.</summary>
    public string DataFolder { get; }

    /// <summary>Opens a game.</summary>
    /// <param name="folder">The folder of the game, or its src or data folder.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no game.</exception>
    public static GameFolder Open(string folder)
    {
        string fullFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        string dataFolder = new[] { "src/data", "data", "." }
            .Select(way => Path.GetFullPath(Path.Combine(fullFolder, way)))
            .FirstOrDefault(way => File.Exists(Path.Combine(way, GameFile.FileName)))
            ?? throw new ShvlchckException(
                DataErrorCodes.DataNotFound,
                $"There is no game in '{fullFolder}'. Choose the folder of a game, which has {GameFile.FileName} in its src/data folder.");
        string gameFile = Path.Combine(dataFolder, GameFile.FileName);
        GameFile game = GameFile.Format.Read(File.ReadAllBytes(gameFile), gameFile, otherFiles: null, DataErrorCodes.MistakeInFile);
        return new GameFolder(fullFolder, dataFolder, game.Title);
    }

    /// <summary>Says whether the project of the game uses a library of the engine. A game outside the engine's folder has all of them.</summary>
    /// <param name="library">The name of the library, such as <c>Shvlchck.Effects</c>.</param>
    public bool Uses(string library)
    {
        return FoldersAbove().Any(above => Directory.Exists(Path.Combine(above, OutsideEngine, Schemas)))
            || Directory.EnumerateFiles(Path.GetDirectoryName(DataFolder)!, "*.csproj")
                .Any(project => File.ReadAllText(project).Contains($"{library}.csproj", StringComparison.Ordinal));
    }

    /// <summary>Gives the whole path of a file in the data folder.</summary>
    public string GetPath(string name)
    {
        return Path.Combine(DataFolder, name.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>Finds a schema of the engine that the game uses.</summary>
    /// <param name="schemaName">The name of its file, such as <c>effect.schema.json</c>.</param>
    /// <exception cref="ShvlchckException">Thrown when the engine of the game is too old to have it.</exception>
    public string FindSchema(string schemaName)
    {
        return FoldersAbove()
            .SelectMany(above => new[] { Path.Combine(above, OutsideEngine, Schemas, schemaName), Path.Combine(above, Schemas, schemaName) })
            .FirstOrDefault(File.Exists)
            ?? throw new ShvlchckException(
                DataErrorCodes.DataNotFound,
                $"The game in '{folder}' has no {schemaName}, so its engine is too old for this copy. Bring the engine up to date and "
                    + "build the game once. That also brings the game's schemas up to date.");
    }

    /// <summary>Says whether the game has a file with the same contents. The way to the schema and the ends of lines do not count.</summary>
    public bool Has(CopiedFile file)
    {
        string path = GetPath(file.Name);
        return File.Exists(path) && IsSame(path, File.ReadAllBytes(path), file.Contents);
    }

    /// <summary>Copies all files, or none of them.</summary>
    /// <param name="files">The files. In each that is JSON, the first line leads to the schema from where the copy is.</param>
    /// <param name="usualSchema">The schema of a JSON file that does not name one.</param>
    /// <param name="canReplace">Whether somebody said that other files with the same names may be replaced.</param>
    /// <returns>The paths of the files that would be replaced and stop the copy, or none when everything was copied.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written. The game is as it was then, unless the message names files that could not be brought back.</exception>
    public IReadOnlyList<string> Copy(IReadOnlyList<CopiedFile> files, string usualSchema, bool canReplace)
    {
        string[] inTheWay = [.. files.Where(file => File.Exists(GetPath(file.Name)) && !Has(file)).Select(file => GetPath(file.Name))];

        if (inTheWay.Length > 0 && !canReplace)
        {
            return inTheWay;
        }

        CopiedFile[] adapted = [.. files.Select(file => file with { Contents = Adapt(file, usualSchema) })];
        FileChanges.Make(changes =>
        {
            foreach (CopiedFile file in adapted)
            {
                changes.Write(GetPath(file.Name), file.Contents);
            }
        });
        return [];
    }

    /// <summary>Changes a file so that it fits into the game. Only the way to the schema in a JSON file is different.</summary>
    /// <param name="file">The file.</param>
    /// <param name="usualSchema">The schema of a JSON file that does not name one.</param>
    /// <exception cref="ShvlchckException">Thrown when the engine of the game is too old to have the schema.</exception>
    public byte[] Adapt(CopiedFile file, string usualSchema)
    {
        if (!IsJson(file.Name))
        {
            return file.Contents;
        }

        string text = ToText(file.Contents);
        string? named = JsonTextPatch.Find(text, DataFileShape.SchemaProperty)?.Trim('"').Split('/')[^1];
        string schema = FindSchema(named ?? usualSchema);
        string way = Path.GetRelativePath(Path.GetDirectoryName(GetPath(file.Name))!, schema).Replace('\\', '/');
        return Encoding.UTF8.GetBytes(SetSchema(text, way));
    }

    private static bool IsJson(string path)
    {
        return path.EndsWith(".json", StringComparison.Ordinal);
    }

    private static bool IsSame(string path, byte[] first, byte[] second)
    {
        return IsJson(path) ? Simplify(first) == Simplify(second) : first.AsSpan().SequenceEqual(second);
    }

    /// <summary>Leaves out what differs between two copies without a difference: the way to the schema, and the ends of lines.</summary>
    private static string Simplify(byte[] contents)
    {
        string text = ToText(contents).ReplaceLineEndings("\n");

        try
        {
            return SetSchema(text, string.Empty);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // Somebody broke the copy. It is different then.
            return text;
        }
    }

    private static string ToText(byte[] contents)
    {
        return Encoding.UTF8.GetString(DataFileChecker.SkipByteOrderMark(contents));
    }

    private static string SetSchema(string text, string way)
    {
        return JsonTextPatch.Set(text, [DataFileShape.SchemaProperty], JsonTextPatch.Quote(way), before: DataFileShape.VersionProperty);
    }

    /// <summary>Goes up from the data folder to the root of the disk.</summary>
    private IEnumerable<string> FoldersAbove()
    {
        for (DirectoryInfo? above = new(DataFolder); above is not null; above = above.Parent)
        {
            yield return above.FullName;
        }
    }
}
