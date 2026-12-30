// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>All effects that the editor knows, where they are kept, and the games that have copies of them.</summary>
/// <remarks>
/// Run from the repository, it changes the files in the data folder of the editor, which are the library of the engine. An exported editor
/// has its library inside the program, so it writes into the player's folder. A test or a recording changes nothing outside.
/// </remarks>
internal sealed class EffectLibrary
{
    /// <summary>The code for a mistake in a data file, which the troubleshooting page of the engine explains.</summary>
    private const string MistakeInFile = "SHV3001";

    /// <summary>The code for a file name that is not allowed.</summary>
    public const string NameNotAllowed = "SHV3003";

    private readonly GameStart start;

    /// <summary>Where saved effects go, or null when nothing outside may change.</summary>
    private readonly string? folder;

    /// <summary>What was saved while nothing outside may change.</summary>
    private readonly Dictionary<string, byte[]> unwritten = new(StringComparer.Ordinal);
    private Dictionary<string, Func<byte[]>> files = [];

    /// <summary>The library itself, as it was when the files were read last.</summary>
    private GameData data;

    public EffectLibrary(GameStart start)
    {
        this.start = start;
        data = start.Data;
        CanWrite = start.PlayerFiles.Folder.Length > 0;
        folder = CanWrite ? (start.IsExported ? null : start.Data.Folder) ?? start.PlayerFiles.Folder : null;
        Memory = ReadMemory();
        ReadyParts = SFXEDTR.ReadyParts.Read(data);
        Reload();
    }

    public IReadOnlyList<ShelfEffect> Effects { get; private set; } = [];

    /// <summary>What is wrong with files that cannot be shown.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    public IReadOnlyList<GameEffects> Games { get; private set; } = [];

    /// <summary>What a part can begin with.</summary>
    public IReadOnlyList<ReadyMadePart> ReadyParts { get; }

    /// <summary>The sounds that an effect can use.</summary>
    public IReadOnlyList<string> SoundNames { get; private set; } = [];

    public EditorMemory Memory { get; private set; }

    /// <summary>Whether files outside may change.</summary>
    public bool CanWrite { get; }

    /// <summary>Reads what the tour shows.</summary>
    public TourFile ReadTour()
    {
        return data.Read(TourFile.FileName, TourFile.Format);
    }

    /// <summary>Reads all files again, also those that somebody else changed or added.</summary>
    public void Reload()
    {
        files = FindFiles();
        EffectShelf shelf = EffectShelf.Read(files.Keys, Read);
        Effects = shelf.Effects;
        SoundNames = [.. FindSoundNames()];
        Problems = shelf.DescribeProblems();
        Games = FindGames();
    }

    /// <summary>Gives the name of a sound that people read.</summary>
    public string DescribeSound(string name)
    {
        return EffectShelf.IsMadeSound(name)
            ? Find(name)?.File.Name ?? name
            : ValueNames.MakeReadable(Path.GetFileNameWithoutExtension(name));
    }

    public byte[] Read(string name)
    {
        return files[name]();
    }

    /// <summary>Says whether there is such a file. A weather can name a sound of thunder that nobody made yet.</summary>
    public bool HasFile(string name)
    {
        return files.ContainsKey(name);
    }

    public Sound LoadSound(string name)
    {
        return Sound.Load(data, name);
    }

    public ShelfEffect? Find(string name)
    {
        return Effects.FirstOrDefault(effect => effect.Name == name);
    }

    /// <summary>Finds what is wrong with the text of an effect.</summary>
    /// <returns>The first mistake, or null when a game could use it.</returns>
    public string? FindMistake(string name, string text)
    {
        return EffectShelf.FindMistake(name, Encoding.UTF8.GetBytes(text), files.Keys);
    }

    /// <summary>Saves the text of an effect. A file with mistakes is never written.</summary>
    /// <param name="name">The name of the file from the data folder.</param>
    /// <param name="text">What it will hold.</param>
    /// <param name="isNew">Whether the effect has no file yet. Then it never takes the place of one that is there.</param>
    /// <returns>Where it is now.</returns>
    /// <exception cref="ShvlchckException">Thrown when it has mistakes or cannot be written. The old file is still as it was.</exception>
    public string Save(string name, string text, bool isNew = false)
    {
        if (FindMistake(name, text) is string mistake)
        {
            throw new ShvlchckException(MistakeInFile, mistake);
        }

        byte[] contents = Encoding.UTF8.GetBytes(text);
        string place = name;

        // Also one that cannot be read, which may be all that is left of somebody's work.
        if (isNew && (files.ContainsKey(name) || (folder is not null && File.Exists(GetPath(folder, name)))))
        {
            throw new ShvlchckException(NameNotAllowed, "There is a file with this name already. Choose another name.");
        }

        if (folder is null)
        {
            unwritten[name] = contents;
        }
        else
        {
            place = GetPath(folder, name);
            GameEffects.Write(place, contents, canReplace: !isNew);
        }

        Reload();
        return place;
    }

    /// <summary>Saves an effect as a new one beside the old one.</summary>
    /// <returns>The name of the new file.</returns>
    /// <exception cref="ShvlchckException">Thrown when the name cannot be used or the file cannot be written.</exception>
    public string SaveAsNew(ShelfEffect original, string text, string newName)
    {
        string name = CreateName(original.File.Theme, newName);
        Save(name, EffectEdits.SetName(text, newName.Trim()), isNew: true);
        RememberOwn(name);
        return name;
    }

    /// <summary>Remembers that this person made an effect.</summary>
    public void RememberOwn(string name)
    {
        Remember(Memory with { Own = [.. Memory.Own, name] });
    }

    /// <summary>Makes the name of the file for a new effect.</summary>
    /// <param name="theme">Its theme, which says in which folder it is.</param>
    /// <param name="newName">The name that people read.</param>
    /// <exception cref="ShvlchckException">Thrown when no file can have the name, or another effect has it.</exception>
    public string CreateName(EffectTheme theme, string newName)
    {
        string fileName = EffectEdits.CreateFileName(newName);

        if (fileName.Length == 0)
        {
            throw new ShvlchckException(NameNotAllowed, "The name needs at least one letter from a to z or a digit.");
        }

        // A game keeps all of its effects in one folder, so the name must be free in the whole library.
        if (Effects.FirstOrDefault(effect => effect.FileName == fileName) is ShelfEffect existing)
        {
            throw new ShvlchckException(
                NameNotAllowed, $"There is already an effect with this name, in \"{existing.File.Group}\". Choose another name.");
        }

        // A file that cannot be read is none of the effects, but its name is taken all the same.
        if (files.Keys.FirstOrDefault(known => EffectShelf.Holds(known) && known.EndsWith($"/{fileName}", StringComparison.Ordinal)) is string taken)
        {
            throw new ShvlchckException(
                NameNotAllowed, $"The file {taken} has this name already, and it has a mistake. Choose another name.");
        }

        return $"{EffectShelf.Folder}{EffectNames.GetFolder(theme)}/{fileName}";
    }

    /// <summary>Remembers a game outside the engine's folder.</summary>
    /// <exception cref="ShvlchckException">Thrown when there is no game that can use effects.</exception>
    public GameEffects AddGame(string gameFolder)
    {
        GameEffects game = GameEffects.Open(gameFolder);

        if (Games.FirstOrDefault(known => known.DataFolder == game.DataFolder) is GameEffects found)
        {
            return found;
        }

        Remember(Memory with { GameFolders = [.. Memory.GameFolders, game.DataFolder] });
        Games = FindGames();
        return Games.First(known => known.DataFolder == game.DataFolder);
    }

    public void ToggleFavorite(string name)
    {
        IReadOnlyList<string> favorites = Memory.Favorites;
        Remember(Memory with { Favorites = favorites.Contains(name) ? [.. favorites.Where(other => other != name)] : [.. favorites, name] });
    }

    public void Remember(EditorMemory memory)
    {
        Memory = memory;

        try
        {
            start.PlayerFiles.Write(EditorMemory.FileName, memory, EditorMemory.Format);
        }
        catch (ShvlchckException exception)
        {
            // Nobody loses work when a favorite is forgotten.
            Console.Error.WriteLine($"Warning: {exception.Message}");
        }
    }

    /// <summary>Finds the WAV files, and after them the effects that are only heard and play once.</summary>
    private IEnumerable<string> FindSoundNames()
    {
        return files.Keys.Where(name => name.EndsWith(".wav", StringComparison.Ordinal)).Order(StringComparer.Ordinal)
            .Concat(Effects.Where(effect => effect.File is { IsOnlyHeard: true, Sound: SoundValues sound } && !SoundRules.GoesOn(sound.Kind))
                .Select(effect => effect.Name).Order(StringComparer.Ordinal));
    }

    private EditorMemory ReadMemory()
    {
        try
        {
            return start.PlayerFiles.Read(EditorMemory.FileName, EditorMemory.Format) ?? new EditorMemory();
        }
        catch (ShvlchckException exception)
        {
            Console.Error.WriteLine($"Warning: {exception.Message}");
            return new EditorMemory();
        }
    }

    private Dictionary<string, Func<byte[]>> FindFiles()
    {
        // A data folder that is open does not notice new files, so it is opened again each time.
        data = start.Data.Folder is string dataFolder ? GameData.OpenFolder(dataFolder) : start.Data;
        GameData current = data;
        Dictionary<string, Func<byte[]>> found =
            current.FileNames.ToDictionary(name => name, name => (Func<byte[]>)(() => current.ReadBytes(name)));

        if (folder is not null && folder != start.Data.Folder && Directory.Exists(folder))
        {
            GameData own = GameData.OpenFolder(folder);

            foreach (string name in own.FileNames.Where(EffectShelf.Holds))
            {
                found[name] = () => own.ReadBytes(name);
            }
        }

        foreach ((string name, byte[] contents) in unwritten)
        {
            found[name] = () => contents;
        }

        return found;
    }

    private IReadOnlyList<GameEffects> FindGames()
    {
        IEnumerable<string> inRepository = start.Data.Folder is string dataFolder && FindGamesFolder(dataFolder) is string gamesFolder
            ? GameFolders(gamesFolder)
            : [];
        return
        [
            .. inRepository.Concat(Memory.GameFolders)
                .Select(GameEffects.TryOpen)
                .OfType<GameEffects>()
                .OrderBy(game => game.Title, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    /// <summary>Gets the folders that can be games: those in games, and those in games/prototypes, where our own are.</summary>
    private static IEnumerable<string> GameFolders(string gamesFolder)
    {
        string prototypes = Path.Combine(gamesFolder, "prototypes");
        IEnumerable<string> folders = Directory.EnumerateDirectories(gamesFolder);
        return Directory.Exists(prototypes) ? folders.Concat(Directory.EnumerateDirectories(prototypes)) : folders;
    }

    /// <summary>Finds the games next to the editors, when the editor runs from the repository.</summary>
    private static string? FindGamesFolder(string dataFolder)
    {
        for (DirectoryInfo? parent = Directory.GetParent(dataFolder); parent is not null; parent = parent.Parent)
        {
            string games = Path.Combine(parent.FullName, "games");

            if (Directory.Exists(games) && Directory.Exists(Path.Combine(parent.FullName, "editors")))
            {
                return games;
            }
        }

        return null;
    }

    private static string GetPath(string folder, string name)
    {
        return Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
    }
}
