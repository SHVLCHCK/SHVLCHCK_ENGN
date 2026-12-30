// 261229_code
// 261230_documentation
using Shvlchck.Core.Data;
using Shvlchck.Core.Portable;

namespace Shvlchck.Core;

/// <summary>Keeps a player's settings, high scores and saves in the player's own folder.</summary>
/// <remarks>
/// The folder is in <c>%APPDATA%</c> on Windows and in <c>~/Library/Application Support</c> on macOS, in folders named after
/// the publisher and the game's id. It is made when the first file is written.<br/>
/// An exported game can also be portable, when its <c>game.json</c> allows that and a folder named <c>data</c> is beside it. The files
/// are then in that folder: settings in <c>config</c> and everything else in <c>save</c>. A game uses the same names in both cases.<br/>
/// The names follow the same rules as those of data files.
/// </remarks>
public sealed class PlayerFiles
{
    /// <summary>What comes after the name of a file that is kept because it could not be read.</summary>
    internal const string UnreadableExtension = ".unreadable";

    /// <summary>The files by name when they are only in memory, or null when they are on the disk.</summary>
    private readonly Dictionary<string, byte[]>? memory;

    private readonly string ownFolder;

    /// <summary>Where the exported game is, or null when this is none.</summary>
    private readonly ProgramPlace? place;

    /// <summary>The folder beside the exported game, whether it exists or not. It is null when the game cannot be portable at all.</summary>
    private readonly PortableFolder? data;

    private PlayerFiles(string folder, ProgramPlace? place = null, PortableFolder? data = null)
    {
        ownFolder = Path.GetFullPath(folder);
        this.place = place;
        this.data = data;
    }

    private PlayerFiles()
    {
        ownFolder = "";
        memory = new Dictionary<string, byte[]>(StringComparer.Ordinal);
    }

    /// <summary>Gets the whole path of the folder. It is empty when the files are only in memory, and then nothing outside may change.</summary>
    /// <remarks>
    /// An editor needs it to say where it saved something. The player's own folder may not exist before the first file is written. The
    /// folder beside a portable game is there from the moment it is portable.
    /// </remarks>
    public string Folder => IsPortable ? data!.FullPath : ownFolder;

    /// <summary>Gets whether the files are in a folder beside the game, so that they move along with it.</summary>
    public bool IsPortable { get; private set; }

    /// <summary>Finds the folder for a game. A game gets the result in its <c>GameStart</c>.</summary>
    /// <param name="game">The game, which <see cref="GameData.ReadGameFile"/> gives.</param>
    /// <returns>The player's files for that game.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the system does not say where the player's folder is.
    /// </exception>
    internal static PlayerFiles ForGame(GameFile game)
    {
        return InFolder(FindOwnFolder(game));
    }

    /// <summary>Finds the folders for an exported game. Call <see cref="LookBesideGame"/> next.</summary>
    /// <param name="game">The game, which <see cref="GameData.ReadGameFile"/> gives.</param>
    /// <param name="place">Where the program is.</param>
    /// <returns>The player's files for that game, which are in the player's own folder for now.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the system does not say where the player's folder is.
    /// </exception>
    internal static PlayerFiles ForExportedGame(GameFile game, ProgramPlace? place)
    {
        string folder = FindOwnFolder(game);
        PortableFolder? data = game.CanBePortable == true && place is not null
            ? PortableFolder.Beside(place.Folder, $"{game.Publisher}/{game.Id}")
            : null;
        return new PlayerFiles(folder, place, data);
    }

    private static string FindOwnFolder(GameFile game)
    {
        ArgumentNullException.ThrowIfNull(game);
        string systemFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        if (systemFolder.Length == 0)
        {
            throw new ShvlchckException(
                DataErrorCodes.PlayerFileFailed,
                "The system does not say where programs keep a player's files. Start the game from a normal user account.");
        }

        return Path.Combine(systemFolder, game.Publisher, game.Id);
    }

    /// <summary>Starts without files, and forgets new ones at the end. This is what most tests need.</summary>
    /// <remarks>
    /// Two games in the same test can share them, to find out whether the second one still knows what the first one kept.
    /// </remarks>
    /// <returns>Files that are only in memory.</returns>
    public static PlayerFiles InMemory()
    {
        return new PlayerFiles();
    }

    /// <summary>Uses a folder of your choice. This is for tests of damaged files. Others can use <see cref="InMemory"/>.</summary>
    /// <param name="folder">The path of the folder, which does not have to exist yet.</param>
    /// <returns>The files in that folder.</returns>
    public static PlayerFiles InFolder(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        return new PlayerFiles(folder);
    }

    /// <summary>
    /// Uses two folders of your choice, as an exported game does that can be portable. This is for tests. When the second folder has a
    /// folder named <c>data</c>, the files are in there.
    /// </summary>
    /// <param name="ownFolder">The path that stands for the player's own folder. It does not have to exist yet.</param>
    /// <param name="programFolder">The path of the folder that stands for the one with the game. It must exist.</param>
    /// <returns>The files.</returns>
    public static PlayerFiles InFolders(string ownFolder, string programFolder)
    {
        PlayerFiles files = InFoldersBeforeStart(ownFolder, programFolder);

        if (files.LookBesideGame() == PortableStart.CanCopy)
        {
            files.UseFolderBesideGame();
        }

        return files;
    }

    /// <summary>The same for tests of what happens before the game knows which folder it uses.</summary>
    internal static PlayerFiles InFoldersBeforeStart(string ownFolder, string programFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(programFolder);
        ProgramPlace place = new(Path.GetFullPath(programFolder), PortableObstacle.None);
        return new PlayerFiles(ownFolder, place, PortableFolder.Beside(place.Folder, "test"));
    }

    /// <summary>Looks for the folder beside an exported game, and uses it when it is ready. Call this once, before the game reads anything.</summary>
    internal PortableStart LookBesideGame()
    {
        if (data is null || place!.Obstacle != PortableObstacle.None || !data.Exists)
        {
            return PortableStart.NotPortable;
        }

        try
        {
            if (data.BelongsToOtherGame())
            {
                return PortableStart.NotPortable;
            }

            data.Prepare();

            if (data.FindNames().Count == 0 && PlayerFileTree.FindNames(ownFolder).Count > 0)
            {
                return PortableStart.CanCopy;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return PortableStart.CannotWrite;
        }

        IsPortable = true;
        return PortableStart.Portable;
    }

    /// <summary>Uses the folder beside the game without copying anything, because the player wants to start anew there.</summary>
    internal void UseFolderBesideGame()
    {
        IsPortable = data is not null;
    }

    /// <summary>Finds out why the game cannot become portable now. This looks at the disk, so do not call it in every step.</summary>
    /// <returns>What is in the way, or <see cref="PortableObstacle.None"/> when <see cref="MakePortable"/> can work or did.</returns>
    public PortableObstacle FindPortableObstacle()
    {
        if (IsPortable)
        {
            return PortableObstacle.None;
        }

        if (place is null)
        {
            return PortableObstacle.NotExported;
        }

        if (data is null)
        {
            return PortableObstacle.NotAllowed;
        }

        return place.Obstacle != PortableObstacle.None ? place.Obstacle : FindObstacleBeside(place.Folder, data);
    }

    private static PortableObstacle FindObstacleBeside(string programFolder, PortableFolder data)
    {
        try
        {
            if (data.Exists && data.BelongsToOtherGame())
            {
                return PortableObstacle.OtherGame;
            }

            if (data.FindNames().Count > 0)
            {
                return PortableObstacle.HasFilesAlready;
            }

            PlayerFileTree.ThrowIfNotWritable(programFolder);
            return PortableObstacle.None;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return PortableObstacle.CannotWrite;
        }
    }

    /// <summary>Copies all files into a folder named <c>data</c> beside the game, and uses that folder from now on.</summary>
    /// <remarks>
    /// The files in the player's own folder stay where they are. A copy that stops halfway counts for nothing, also when the computer is
    /// turned off.
    /// </remarks>
    /// <returns>
    /// <see cref="PortableChange.Done"/> or <see cref="PortableChange.Failed"/>. It fails when <see cref="FindPortableObstacle"/> finds
    /// something.
    /// </returns>
    public PortableChange MakePortable()
    {
        if (IsPortable)
        {
            return PortableChange.Done;
        }

        if (FindPortableObstacle() != PortableObstacle.None)
        {
            return PortableChange.Failed;
        }

        try
        {
            PortableCopy.CopyBesideGame(ownFolder, data!);
            IsPortable = true;
            return PortableChange.Done;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return PortableChange.Failed;
        }
    }

    /// <summary>
    /// Copies all files back into the player's own folder, and uses that folder from now on. The folder beside the game gets the name
    /// <c>data-unused</c>, and nothing in it is deleted.
    /// </summary>
    /// <param name="canReplaceFiles">
    /// Whether the player said that other files in their own folder may be replaced. Try without that first.
    /// </param>
    /// <returns>What came of it.</returns>
    public PortableChange StopBeingPortable(bool canReplaceFiles)
    {
        if (!IsPortable)
        {
            return PortableChange.Done;
        }

        try
        {
            if (!canReplaceFiles && PortableCopy.WouldReplaceOwnFiles(data!, ownFolder))
            {
                return PortableChange.NeedsAnswer;
            }

            PortableCopy.CopyBack(data!, ownFolder);
            IsPortable = false;
            return PortableChange.Done;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return PortableChange.Failed;
        }
    }

    /// <summary>Reads a file.</summary>
    /// <typeparam name="T">The type that holds the file's contents.</typeparam>
    /// <param name="name">The file's name, such as "settings.json" or "saves/first.json".</param>
    /// <param name="format">What the file must look like.</param>
    /// <returns>The contents, or null when the file does not exist yet.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is damaged, was made by another version of the game or cannot be opened.
    /// </exception>
    public T? Read<T>(string name, DataFormat<T> format)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(format);
        string path = GetPath(name);

        if (memory is not null)
        {
            return memory.TryGetValue(name, out byte[]? contents)
                ? format.Read(contents, name, otherFiles: null, DataErrorCodes.PlayerFileFailed)
                : null;
        }

        try
        {
            return File.Exists(path)
                ? format.Read(File.ReadAllBytes(path), path, otherFiles: null, DataErrorCodes.PlayerFileFailed)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(
                DataErrorCodes.PlayerFileFailed,
                $"Could not read '{path}'. {exception.Message} Close other programs that use it, then try again.",
                exception);
        }
    }

    /// <summary>Writes a file, and replaces the one that was there.</summary>
    /// <remarks>
    /// If the game or the computer stops in the middle, the old file is still there and complete.<br/>
    /// If the old file cannot be read, it is kept next to the new one, with ".unreadable" after its name.
    /// </remarks>
    /// <typeparam name="T">The type that holds the file's contents.</typeparam>
    /// <param name="name">The file's name, such as "settings.json" or "saves/first.json".</param>
    /// <param name="contents">What to write.</param>
    /// <param name="format">What the file must look like.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the contents break a rule of the format, or when the file cannot be written.
    /// </exception>
    public void Write<T>(string name, T contents, DataFormat<T> format)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(contents);
        ArgumentNullException.ThrowIfNull(format);
        string path = GetPath(name);
        byte[] bytes = format.Write(contents);

        // Refuses contents that could not be read back, before anything on the disk changes.
        format.Read(bytes, $"The new contents of {name}", otherFiles: null, DataErrorCodes.PlayerFileFailed);

        if (memory is not null)
        {
            memory[name] = bytes;
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            KeepUnreadableFile(path, format);
            FileReplacement.Write(path, bytes);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShvlchckException(
                DataErrorCodes.PlayerFileFailed,
                $"Could not write '{path}'. {exception.Message} Check that the disk is not full and that no other program uses the "
                    + "file, then try again.",
                exception);
        }
    }

    /// <summary>Moves a file aside when it is damaged or from another version, because it may be the player's only save.</summary>
    private static void KeepUnreadableFile<T>(string path, DataFormat<T> format)
        where T : class
    {
        if (!File.Exists(path)
            || DataFileChecker.Check(File.ReadAllBytes(path), path, format.Shape, otherFiles: null).Count == 0)
        {
            return;
        }

        string keptPath = path + UnreadableExtension;

        for (int number = 2; File.Exists(keptPath); number++)
        {
            keptPath = $"{path}{UnreadableExtension}-{number}";
        }

        File.Move(path, keptPath);
    }

    private string GetPath(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (DataNames.FindMistake(name) is string mistake)
        {
            throw new ShvlchckException(DataErrorCodes.NameNotAllowed, mistake);
        }

        return IsPortable ? data!.GetPath(name) : PlayerFileTree.GetPath(ownFolder, name);
    }
}
