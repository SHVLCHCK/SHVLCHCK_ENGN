// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>What a game has of an effect.</summary>
internal enum EffectCopy
{
    /// <summary>It does not have the effect.</summary>
    None,

    /// <summary>Its copy is like the one of the library.</summary>
    Same,

    /// <summary>One of them was changed since the game got its copy, or another effect has the same file name.</summary>
    Different,
}

/// <summary>The effects in the data folder of a game, which are copies. The library and the effects command both use it.</summary>
internal sealed class GameEffects
{
    private const string SchemaName = "effect.schema.json";
    private const string LibraryName = "Shvlchck.Effects";

    /// <summary>Where the schemas are in the folder of a game outside the engine, and in the engine's own folder.</summary>
    private static readonly string[] SchemaFolders = ["engine/schemas", "schemas"];

    private readonly string schemaPath;
    private readonly string sourceFolder;
    private readonly bool isOutside;

    private GameEffects(string dataFolder, string schemaPath, string title)
    {
        DataFolder = dataFolder;
        sourceFolder = Path.GetDirectoryName(dataFolder)!;
        Title = title;
        this.schemaPath = schemaPath;
        isOutside = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(schemaPath))) == "engine";
    }

    /// <summary>Gets the name of the game that players read.</summary>
    public string Title { get; }

    /// <summary>Gets the whole path of the data folder.</summary>
    public string DataFolder { get; }

    /// <summary>Gets whether the project of the game uses the library that plays effects. A game outside the engine's folder has all libraries.</summary>
    public bool HasLibrary => isOutside || Directory.EnumerateFiles(sourceFolder, "*.csproj")
        .Any(project => File.ReadAllText(project).Contains(LibraryName, StringComparison.Ordinal));

    /// <summary>Opens a game.</summary>
    /// <param name="folder">The folder of the game, or its src or data folder.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no game, or when its engine is too old.</exception>
    public static GameEffects Open(string folder)
    {
        string fullFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        string dataFolder = new[] { "src/data", "data", "." }
            .Select(way => Path.GetFullPath(Path.Combine(fullFolder, way)))
            .FirstOrDefault(way => File.Exists(Path.Combine(way, GameFile.FileName)))
            ?? throw new ShvlchckException(
                DataErrorCodes.DataNotFound,
                $"There is no game in '{fullFolder}'. Choose the folder of a game, which has {GameFile.FileName} in its src/data folder.");
        string schemaPath = FindSchema(dataFolder)
            ?? throw new ShvlchckException(
                DataErrorCodes.DataNotFound,
                $"The game in '{fullFolder}' has no {SchemaName}, so its engine is older than effects. Bring the engine up to date and "
                    + "build the game once. That also brings the game's schemas up to date.");
        string gameFile = Path.Combine(dataFolder, GameFile.FileName);
        GameFile game = GameFile.Format.Read(File.ReadAllBytes(gameFile), gameFile, otherFiles: null, DataErrorCodes.MistakeInFile);
        return new GameEffects(dataFolder, schemaPath, game.Title);
    }

    /// <summary>Opens a game, or gives null when the folder has none that can use effects.</summary>
    public static GameEffects? TryOpen(string folder)
    {
        try
        {
            return Open(folder);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Compares the effect and its sounds with what the game has.</summary>
    /// <param name="effect">The effect of the library.</param>
    /// <param name="read">Reads a file of the library, such as a sound.</param>
    public EffectCopy Compare(ShelfEffect effect, Func<string, byte[]> read)
    {
        string path = GetPath(effect);

        if (!File.Exists(path))
        {
            return EffectCopy.None;
        }

        bool isSame = Simplify(File.ReadAllBytes(path)) == Simplify(effect.Contents)
            && effect.SoundNames.All(name => IsSameFile(name, read));
        return isSame ? EffectCopy.Same : EffectCopy.Different;
    }

    /// <summary>Copies the effect with its sounds, unless the copy would replace something else.</summary>
    /// <param name="effect">The effect of the library.</param>
    /// <param name="read">Reads a file of the library, such as a sound.</param>
    /// <param name="canReplace">Whether somebody said that other files with the same names may be replaced.</param>
    /// <returns>The files that would be replaced and stop the copy, or none when everything was copied.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written.</exception>
    public IReadOnlyList<string> Copy(ShelfEffect effect, Func<string, byte[]> read, bool canReplace)
    {
        string effectPath = GetPath(effect);
        List<(string Path, byte[] Contents)> files = [(effectPath, Adapt(effect.Contents, effectPath))];
        files.AddRange(effect.SoundNames.Select(name => (GetPath(name), AdaptSound(read(name), GetPath(name)))));
        string[] inTheWay = [.. files.Where(file => IsInTheWay(file.Path, file.Contents)).Select(file => file.Path)];

        if (inTheWay.Length > 0 && !canReplace)
        {
            return inTheWay;
        }

        foreach ((string path, byte[] contents) in files)
        {
            Write(path, contents);
        }

        return [];
    }

    public string GetPath(ShelfEffect effect)
    {
        return GetPath(EffectShelf.Folder + effect.FileName);
    }

    /// <summary>Writes a file of an effect whole or not at all.</summary>
    /// <exception cref="ShvlchckException">Thrown when it cannot be written. An old one is still as it was.</exception>
    public static void Write(string path, byte[] contents, bool canReplace = true)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            FileReplacement.Write(path, contents, canReplace);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(
                DataErrorCodes.FileNotWritten,
                $"Could not write '{path}'. {exception.Message} Close other programs that use it, then try again.",
                exception);
        }
    }

    private static string? FindSchema(string dataFolder)
    {
        for (DirectoryInfo? folder = new(dataFolder); folder is not null; folder = folder.Parent)
        {
            string? found = SchemaFolders
                .Select(schemas => Path.GetFullPath(Path.Combine(folder.FullName, schemas, SchemaName)))
                .FirstOrDefault(File.Exists);

            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Lets the first line of a copy lead to the schemas from where the copy is.</summary>
    private byte[] Adapt(byte[] contents, string path)
    {
        string way = Path.GetRelativePath(Path.GetDirectoryName(path)!, schemaPath).Replace('\\', '/');
        return Encoding.UTF8.GetBytes(EffectEdits.SetSchema(EffectEdits.ToText(contents), way));
    }

    /// <summary>A sound can be the file of an effect too, which names its schema.</summary>
    private byte[] AdaptSound(byte[] contents, string path)
    {
        return path.EndsWith(".json", StringComparison.Ordinal) ? Adapt(contents, path) : contents;
    }

    private bool IsInTheWay(string path, byte[] contents)
    {
        return File.Exists(path) && !IsSame(path, contents);
    }

    private bool IsSameFile(string name, Func<string, byte[]> read)
    {
        string path = GetPath(name);
        return File.Exists(path) && IsSame(path, read(name));
    }

    private static bool IsSame(string path, byte[] contents)
    {
        byte[] existing = File.ReadAllBytes(path);
        return path.EndsWith(".json", StringComparison.Ordinal)
            ? Simplify(existing) == Simplify(contents)
            : existing.AsSpan().SequenceEqual(contents);
    }

    /// <summary>Leaves out what differs between two copies without a difference: the way to the schema, and the ends of lines.</summary>
    private static string Simplify(byte[] contents)
    {
        string text = EffectEdits.ToText(contents).ReplaceLineEndings("\n");

        try
        {
            return EffectEdits.SetSchema(text, "");
        }
        catch (Exception exception) when (exception is System.Text.Json.JsonException or ArgumentException)
        {
            // Somebody broke the copy. It is different then.
            return text;
        }
    }

    private string GetPath(string name)
    {
        return Path.Combine(DataFolder, name.Replace('/', Path.DirectorySeparatorChar));
    }
}
