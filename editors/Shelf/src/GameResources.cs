// 270101_code
// 261228_documentation
namespace Shvlchck.Editors.Shelf;

/// <summary>What a file that the player adds to a new game is for. The order is that of the list on the page.</summary>
internal enum ResourcePurpose
{
    ArtStyle,
    UseInGame,
    MusicOrSound,
    DesignDocument,
    Other,
}

/// <summary>A file that the player adds to a new game.</summary>
internal sealed class GameResource
{
    /// <summary>The kinds of files that a game of the engine can read.</summary>
    private static readonly string[] GameEndings = [".png", ".jpg", ".wav", ".song"];

    private static readonly string[] MusicOrSoundEndings = [".wav", ".song", ".mp3", ".ogg", ".flac", ".m4a", ".mid"];

    /// <summary>Kinds of sound that players often have, and that no game of the engine can play.</summary>
    private static readonly string[] SilentEndings = [".mp3", ".ogg", ".flac", ".m4a", ".mid"];

    private static readonly string[] DocumentEndings = [".txt", ".pdf"];

    private static readonly string[] PictureEndings = [".jpg", ".jpeg", ".gif", ".bmp", ".webp"];

    public GameResource(string path)
    {
        Path = path;
        Name = System.IO.Path.GetFileName(path);
        Purpose = (int)FindUsualPurpose(Ending);

        // Made once, because the page needs them in every step.
        PurposeControl = $"{Name}##purpose";
        NoteControl = $"Note##{Name}";
        RemoveControl = $"Remove##{Name}";
    }

    /// <summary>Gets the whole path of the file that the player chose.</summary>
    public string Path { get; }

    /// <summary>Gets the name of the file with its ending.</summary>
    public string Name { get; }

    /// <summary>Gets or sets what it is for, as the number of a <see cref="ResourcePurpose"/>, which the list on the page changes.</summary>
    public int Purpose;

    /// <summary>Gets or sets what the AI agent should know about it, or an empty text.</summary>
    public string Note = "";

    public string PurposeControl { get; }

    public string NoteControl { get; }

    public string RemoveControl { get; }

    private string Ending => System.IO.Path.GetExtension(Name).ToLowerInvariant();

    /// <returns>A sentence about why the game cannot use the file as it is marked, or an empty text.</returns>
    public string FindWarning()
    {
        var purpose = (ResourcePurpose)Purpose;

        if (purpose is ResourcePurpose.UseInGame or ResourcePurpose.MusicOrSound && SilentEndings.Contains(Ending))
        {
            return "A game cannot play this file, so the AI agent can only go by your note.";
        }

        return purpose == ResourcePurpose.UseInGame && !GameEndings.Contains(Ending)
            ? "A game cannot use this file. It takes PNG and JPG pictures, WAV sounds and .song files."
            : "";
    }

    private static ResourcePurpose FindUsualPurpose(string ending)
    {
        if (ending == ".png")
        {
            return ResourcePurpose.UseInGame;
        }

        if (MusicOrSoundEndings.Contains(ending))
        {
            return ResourcePurpose.MusicOrSound;
        }

        if (DocumentEndings.Contains(ending))
        {
            return ResourcePurpose.DesignDocument;
        }

        return PictureEndings.Contains(ending) ? ResourcePurpose.ArtStyle : ResourcePurpose.Other;
    }
}

/// <summary>The files that the player adds to a new game, which go into its folder "resources".</summary>
internal sealed class GameResources
{
    public const string FolderName = "resources";

    /// <summary>More would make the page and the prompt too long to read.</summary>
    public const int MostFiles = 30;

    private const int ComparedBytes = 64 * 1024;

    /// <summary>The names of the purposes on the page, in the order of <see cref="ResourcePurpose"/>.</summary>
    public static readonly IReadOnlyList<string> PurposeNames =
        ["An example of the art style", "Use it in the game", "Music or sound", "A design document", "Something else"];

    private readonly List<GameResource> files = [];

    public IReadOnlyList<GameResource> Files => files;

    /// <summary>Adds a file, unless it is there already.</summary>
    /// <param name="path">The whole path of the file.</param>
    /// <returns>A sentence about why it was not added, or an empty text.</returns>
    public string Add(string path)
    {
        if (Directory.Exists(path))
        {
            return "Add single files and not folders.";
        }

        if (!File.Exists(path))
        {
            return $"There is no file '{path}'.";
        }

        if (files.Any(file => file.Path == path))
        {
            return "";
        }

        if (files.Count >= MostFiles)
        {
            return $"A game can start with {MostFiles} files. Tell the AI agent about the others later.";
        }

        files.Add(new GameResource(path));
        return "";
    }

    public void Remove(GameResource file)
    {
        files.Remove(file);
    }

    /// <summary>
    /// Copies the files into the game's folder "resources". Nothing there is written over: a file with a name that another one has gets
    /// a number, and one that is there already stays as it is.
    /// </summary>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <returns>A line for the prompt about each file, with the name that it has in the folder.</returns>
    /// <exception cref="IOException">A file is gone or cannot be copied.</exception>
    /// <exception cref="UnauthorizedAccessException">The system does not allow it.</exception>
    public IReadOnlyList<string> CopyInto(string gameFolder)
    {
        List<string> lines = [];

        if (files.Count == 0)
        {
            return lines;
        }

        string folder = Path.Combine(gameFolder, FolderName);
        Directory.CreateDirectory(folder);
        HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase);

        foreach (GameResource file in files)
        {
            string name = CopyOne(file, folder, taken);
            lines.Add(Describe(name, file));
        }

        return lines;
    }

    private static string CopyOne(GameResource file, string folder, HashSet<string> taken)
    {
        string name = file.Name;

        for (int number = 2; ; number++)
        {
            string target = Path.Combine(folder, name);

            if (!taken.Contains(name))
            {
                if (!File.Exists(target) && !Directory.Exists(target))
                {
                    File.Copy(file.Path, target);
                    break;
                }

                if (File.Exists(target) && HaveSameContents(file.Path, target))
                {
                    break;
                }
            }

            name = $"{Path.GetFileNameWithoutExtension(file.Name)} {number}{Path.GetExtension(file.Name)}";
        }

        taken.Add(name);
        return name;
    }

    private static string Describe(string name, GameResource file)
    {
        string purpose = PurposeNames[file.Purpose];
        string line = $"- {name}: {char.ToLowerInvariant(purpose[0])}{purpose[1..]}.";
        string note = file.Note.Trim();
        return note.Length == 0 ? line : $"{line} Note: {note}";
    }

    private static bool HaveSameContents(string first, string second)
    {
        using FileStream one = File.OpenRead(first);
        using FileStream other = File.OpenRead(second);

        if (one.Length != other.Length)
        {
            return false;
        }

        byte[] oneBytes = new byte[ComparedBytes];
        byte[] otherBytes = new byte[ComparedBytes];
        int count;

        while ((count = one.ReadAtLeast(oneBytes, oneBytes.Length, throwOnEndOfStream: false)) > 0)
        {
            other.ReadExactly(otherBytes, 0, count);

            if (!oneBytes.AsSpan(0, count).SequenceEqual(otherBytes.AsSpan(0, count)))
            {
                return false;
            }
        }

        return true;
    }
}
