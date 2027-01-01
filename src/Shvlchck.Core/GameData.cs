// 270101_code
// 270101_documentation
using System.Reflection;
using Shvlchck.Core.Changes;
using Shvlchck.Core.Data;

namespace Shvlchck.Core;

/// <summary>Reads a game's data files. It works the same for a folder and for a pack.</summary>
/// <remarks>
/// A file's name is its path from the data folder, such as "art/ball.png". Names are lowercase, and must match exactly on
/// every system.<br/>
/// It can be used from several threads at once.<br/>
/// In an exported game, files that a player changed can count instead of the game's own. A game reads them in the same way and never has
/// to ask.
/// </remarks>
public sealed class GameData : IDisposable
{
    /// <summary>The build gives the pack this name. See build/Shvlchck.Game.targets.</summary>
    private const string PackResourceName = "game.pack";

    /// <summary>The build puts the path of the data folder in the program under this name.</summary>
    private const string FolderMetadataName = "DataFolder";

    /// <summary>The game's own files.</summary>
    private readonly IDataSource original;
    private readonly DataFileIndex originalIndex;

    /// <summary>The same with the files that a player changed, or null when there are none.</summary>
    private ChangedFiles? changes;

    private GameData(IDataSource source)
    {
        original = source;
        originalIndex = new DataFileIndex(source.FileNames);
    }

    /// <summary>Gets the names of all data files, in alphabetical order.</summary>
    public IReadOnlyList<string> FileNames => [.. Index.Names.Order(StringComparer.Ordinal)];

    /// <summary>Gets the whole path of the data folder, or null when the data is in a pack, as in an exported game.</summary>
    /// <remarks>An editor writes there what it makes. A game never does, because the player has no such folder.</remarks>
    public string? Folder => (original as FolderSource)?.Folder;

    /// <summary>Gets what is wrong with the files that a player changed, one text for each problem. The game uses its own files instead.</summary>
    /// <remarks>The engine shows these texts to the player, so a game does not have to. They are for tests.</remarks>
    public IReadOnlyList<string> ChangeProblems => [.. changes?.Problems.Select(problem => problem.ToString()) ?? []];

    /// <summary>The game's own files, whatever a player changed.</summary>
    internal IDataSource Original => original;

    /// <summary>How many problems there are, without making a list in every step.</summary>
    internal int ChangeProblemCount => changes?.ProblemCount ?? 0;

    private IDataSource Source => changes ?? original;

    private DataFileIndex Index => changes?.Index ?? originalIndex;

    /// <summary>Opens the data of a game: the pack inside an exported game, or the data folder next to its project.</summary>
    /// <param name="program">The game's program, such as <c>typeof(MyGame).Assembly</c>.</param>
    /// <returns>The data. Dispose it when the game ends.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the program has no data, the data folder is gone or the pack is damaged.
    /// </exception>
    public static GameData Open(Assembly program)
    {
        ArgumentNullException.ThrowIfNull(program);

        if (program.GetManifestResourceStream(PackResourceName) is Stream pack)
        {
            return new GameData(new PackSource(pack, "the pack inside the program"));
        }

        string? folder = program.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(metadata => metadata.Key == FolderMetadataName)?.Value;
        return folder is null
            ? throw new ShvlchckException(
                DataErrorCodes.DataNotFound,
                $"The program '{program.GetName().Name}' does not say where its data is. Put its project in the games "
                    + "folder, or import build/Shvlchck.Game.props and build/Shvlchck.Game.targets the way the games folder does.")
            : OpenFolder(folder);
    }

    /// <summary>Opens a data folder.</summary>
    /// <param name="folder">The path of the folder. Files that are added to it later are not noticed.</param>
    /// <returns>The data.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the folder does not exist.
    /// </exception>
    public static GameData OpenFolder(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        return new GameData(new FolderSource(folder));
    }

    /// <summary>Opens files that are only in memory.</summary>
    /// <param name="files">The contents of each file, by its name with / between folders.</param>
    /// <param name="description">Where they come from, for error messages.</param>
    internal static GameData OpenFiles(IReadOnlyDictionary<string, byte[]> files, string description)
    {
        return new GameData(new MemorySource(files, description));
    }

    /// <summary>Opens a pack file, which the pack command makes.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The data. The file stays open until you dispose it.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file does not exist, is damaged or is not a pack.
    /// </exception>
    public static GameData OpenPack(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string fullPath = Path.GetFullPath(path);

        if (!File.Exists(fullPath))
        {
            throw new ShvlchckException(
                DataErrorCodes.DataNotFound, $"There is no pack file '{fullPath}'. Make it with the pack command, or correct the path.");
        }

        return new GameData(new PackSource(File.OpenRead(fullPath), $"'{fullPath}'"));
    }

    /// <summary>Reads <c>game.json</c>.</summary>
    /// <returns>The main facts about the game.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has mistakes. The message lists all of them.
    /// </exception>
    public GameFile ReadGameFile()
    {
        return Read(GameFile.FileName, GameFile.Format);
    }

    /// <summary>Reads <c>input.json</c>.</summary>
    /// <returns>The game's actions with their keys and buttons, or null when the game has no such file.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file has mistakes. The message lists all of them.
    /// </exception>
    public InputFile? ReadInputFile()
    {
        return Index.Names.Contains(InputFile.FileName) ? Read(InputFile.FileName, InputFile.Format) : null;
    }

    /// <summary>Reads and checks a JSON file.</summary>
    /// <typeparam name="T">The type that holds the file's contents.</typeparam>
    /// <param name="fileName">The file's path from the data folder, such as "levels/first.json".</param>
    /// <param name="format">What the file must look like.</param>
    /// <returns>The contents.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has mistakes. The message lists all of them.
    /// </exception>
    public T Read<T>(string fileName, DataFormat<T> format)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(format);
        return ReadChecked(() => format.Read(ReadBytes(fileName), Source.Describe(fileName), Index, DataErrorCodes.MistakeInFile));
    }

    /// <summary>Reads any file, such as a picture.</summary>
    /// <param name="fileName">The file's path from the data folder, such as "art/ball.png".</param>
    /// <returns>The whole contents of the file.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no file with exactly this name, or when the pack is damaged.
    /// </exception>
    public byte[] ReadBytes(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        Index.ThrowIfMissing(fileName);
        return Source.Read(fileName);
    }

    /// <summary>
    /// Runs code that reads files and then finds mistakes in them, such as a level with a map. When a file that a player changed has a
    /// mistake, the game's own file is used instead, and the code runs again.
    /// </summary>
    /// <remarks>
    /// <see cref="Read"/> and what the engine loads from a single file do this already. Use it around checks of your own, and around
    /// files that are read while somebody plays. Without it, the engine begins the whole game again without the changed file.<br/>
    /// The code must only read, because it can run several times. A mistake in the game's own files is thrown as always.
    /// </remarks>
    /// <typeparam name="T">What the code makes of the files.</typeparam>
    /// <param name="read">Reads and checks. It throws an error when something is wrong.</param>
    /// <returns>What <paramref name="read"/> returned.</returns>
    public T ReadChecked<T>(Func<T> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return changes is null ? read() : changes.ReadChecked(read);
    }

    /// <summary>
    /// Lets the files in a folder count instead of the game's own, as the folder <c>mods</c> beside an exported game does. This is for
    /// tests. The engine does it by itself for players.
    /// </summary>
    /// <remarks>
    /// The files have the same names as in the data folder, also with their folders. Call it before the game starts. The folder of a later
    /// call counts before that of an earlier one.
    /// </remarks>
    /// <param name="folder">The path of the folder. Files that are added to it later are not noticed.</param>
    /// <exception cref="ShvlchckException">Thrown when the folder does not exist.</exception>
    public void UseChangedFiles(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));

        if (!Directory.Exists(fullPath))
        {
            throw new ShvlchckException(DataErrorCodes.DataNotFound, $"There is no folder '{fullPath}' with changed files. Correct the path.");
        }

        AddChanges(fullPath, Path.GetFileName(fullPath));
    }

    /// <summary>Lets the files in a folder count before all others.</summary>
    /// <param name="path">The path of the folder. Nothing happens when it does not exist.</param>
    /// <param name="displayName">What players call it.</param>
    /// <param name="leftOut">Files in it that do not count, or null when all do.</param>
    internal void AddChanges(string path, string displayName, IEnumerable<string>? leftOut = null)
    {
        if (Directory.Exists(path))
        {
            changes ??= new ChangedFiles(original);
            changes.Add(path, displayName, leftOut);
            CheckChangedGameFile();
        }
    }

    /// <summary>Lets the files in a folder count no more.</summary>
    internal void RemoveChanges(string displayName)
    {
        changes?.Remove(displayName);
    }

    /// <summary>Adds something that the player should know about the changed files.</summary>
    internal void AddChangeProblem(ChangeProblem problem)
    {
        changes ??= new ChangedFiles(original);
        changes.AddProblem(problem);
    }

    /// <summary>Puts aside the changed files that may have ended the game, so that it can begin again without them.</summary>
    /// <returns>False when no changed file can be the cause.</returns>
    internal bool TryPutAsideChanges(Exception exception)
    {
        return changes?.TryPutAside(exception) == true;
    }

    /// <summary>Says where a file is, for error messages.</summary>
    internal string Describe(string fileName)
    {
        return Source.Describe(fileName);
    }

    /// <summary>Closes the pack file, if there is one.</summary>
    public void Dispose()
    {
        changes?.Dispose();
        original.Dispose();
    }

    /// <summary>A player's files are kept under the publisher and the id, so with other ones the game would not find them any more.</summary>
    private void CheckChangedGameFile()
    {
        if (!originalIndex.Names.Contains(GameFile.FileName))
        {
            return;
        }

        GameFile own = GameFile.Format.Read(
            original.Read(GameFile.FileName), original.Describe(GameFile.FileName), originalIndex, DataErrorCodes.MistakeInFile);

        ReadChecked(() =>
        {
            GameFile changed = ReadGameFile();
            ThrowIfOther("id", changed.Id, own.Id);
            ThrowIfOther("publisher", changed.Publisher, own.Publisher);
            return changed;
        });
    }

    private void ThrowIfOther(string property, string changed, string own)
    {
        if (changed != own)
        {
            int line = JsonPlaceFinder.FindValue(ReadBytes(GameFile.FileName), property).Line;
            throw new ShvlchckException(
                DataErrorCodes.MistakeInFile,
                [new DataProblem(Describe(GameFile.FileName), line, $"'{property}' must stay \"{own}\", because the saved games are kept under it.")]);
        }
    }
}
