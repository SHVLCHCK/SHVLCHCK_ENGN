// 270102_code
// 270102_documentation
using System.Globalization;
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardCollections;

/// <summary>All decks from which a player can choose: their own, which it saves, and the ready-made ones of the game, which never change.</summary>
/// <remarks>
/// Each own deck has a file of its own in the folder <c>decks</c> of the player's files, such as <c>decks/deck-3.json</c>, in the format of
/// <see cref="CardDecksFile"/>. So a damaged file costs one deck at most, and the title of a deck can have any signs. Nothing that is wrong with a
/// file ever stops the game. A file that cannot be read stays as it is, and no other deck takes its place. An unfinished deck, or one with a card
/// that the game no longer has, is kept whole, and <see cref="ShelfDeck.Mistakes"/> says why nobody can play with it.
/// </remarks>
public sealed class DeckShelf
{
    private const string Folder = "decks";
    private const string ChoicesFileName = $"{Folder}/choices.json";

    /// <summary>The name of a deck in its own file. A file that somebody wrote by hand can have other names and more decks.</summary>
    private const string NameInFile = "deck";

    private const int UsualMost = 200;

    private readonly CardCatalog catalog;
    private readonly PlayerFiles files;
    private readonly TextWriter? warnings;
    private readonly int most;
    private readonly ShelfDeck[] readyMade;
    private readonly SortedDictionary<int, Dictionary<string, DeckEntry>> own = [];
    private readonly SortedDictionary<int, string> unreadable = [];
    private readonly HashSet<string> notSaved = [];
    private readonly Dictionary<string, string> choices = [];

    /// <summary>Reads all decks of the player.</summary>
    /// <param name="catalog">All cards of the game.</param>
    /// <param name="readyMade">The decks of the game by their names, from <see cref="CardDecksFile.Load"/>.</param>
    /// <param name="files">The player's files, which are <c>start.PlayerFiles</c> in the constructor of a game.</param>
    /// <param name="most">How many own decks there can be.</param>
    /// <param name="warnings">Gets the details when something goes wrong. Without it, the console does.</param>
    public DeckShelf(
        CardCatalog catalog, IReadOnlyDictionary<string, DeckEntry> readyMade, PlayerFiles files, int most = UsualMost, TextWriter? warnings = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(readyMade);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        this.catalog = catalog;
        this.files = files;
        this.most = most;
        this.warnings = warnings;
        this.readyMade = [.. readyMade.Select(deck => CreateDeck(deck.Key, deck.Value, isOwn: false))];

        for (int number = 1; number <= most; number++)
        {
            Read(number);
        }

        // Without the last choice, the game only begins with another deck, so a damaged file needs no word to the player.
        foreach ((string purpose, string deck) in new SafePlayerFiles(files, warnings).Read(ChoicesFileName, DeckChoicesFile.Format)?.Choices
            ?? new Dictionary<string, string>())
        {
            choices[purpose] = deck;
        }

        Refresh();
    }

    /// <summary>Gets all decks: first the own ones by their titles, and then the ready-made ones in the order of their file.</summary>
    public IReadOnlyList<ShelfDeck> Decks { get; private set; } = [];

    /// <summary>Gets the names of the files that could not be read, from the folder of the player's files. They are still there, and nothing writes over them.</summary>
    public IReadOnlyCollection<string> UnreadableFiles => unreadable.Values;

    /// <summary>Gets what is wrong now. A deck that could not be saved matters more than one that could not be read.</summary>
    public PlayerFileProblem Problem => notSaved.Count > 0 ? PlayerFileProblem.NotSaved
        : unreadable.Count > 0 ? PlayerFileProblem.Unreadable
        : PlayerFileProblem.None;

    /// <summary>Gets whether there is room for one more own deck.</summary>
    public bool HasRoom => own.Count + unreadable.Count < most;

    /// <summary>Finds a deck.</summary>
    /// <param name="name">Its name, from <see cref="ShelfDeck.Name"/>.</param>
    /// <returns>The deck, or null when there is none, such as no longer.</returns>
    public ShelfDeck? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Decks.FirstOrDefault(deck => deck.Name == name);
    }

    /// <summary>Adds an own deck and saves it, also an empty one or a copy.</summary>
    /// <param name="deck">The deck.</param>
    /// <returns>The new one, or null when <see cref="HasRoom"/> is false. When it could not be saved, it is there until the game ends.</returns>
    public ShelfDeck? Add(DeckEntry deck)
    {
        ArgumentNullException.ThrowIfNull(deck);

        if (!HasRoom)
        {
            return null;
        }

        int number = Enumerable.Range(1, most).First(free => !own.ContainsKey(free) && !unreadable.ContainsKey(free));
        ForgetChoicesOf(WriteName(number, NameInFile));
        own.Add(number, new Dictionary<string, DeckEntry> { [NameInFile] = deck });
        Write(number);
        Refresh();
        return Find(WriteName(number, NameInFile));
    }

    /// <summary>Saves an own deck in place of what it was.</summary>
    /// <param name="name">Its name, from <see cref="ShelfDeck.Name"/>.</param>
    /// <param name="deck">The deck as it is now, such as <see cref="DeckDraft.Deck"/>.</param>
    /// <returns>Whether it was written. Otherwise it is there until the game ends, and <see cref="Problem"/> says so.</returns>
    public bool Save(string name, DeckEntry deck)
    {
        ArgumentNullException.ThrowIfNull(deck);
        (int number, string nameInFile) = FindOwn(name);
        own[number][nameInFile] = deck;
        bool wasSaved = Write(number);
        Refresh();
        return wasSaved;
    }

    /// <summary>Deletes an own deck for good. Ask the player before.</summary>
    /// <param name="name">Its name, from <see cref="ShelfDeck.Name"/>.</param>
    /// <returns>Whether it is gone. Otherwise its file could not be deleted, and the deck is still there.</returns>
    public bool Delete(string name)
    {
        (int number, string nameInFile) = FindOwn(name);
        Dictionary<string, DeckEntry> decks = own[number];
        DeckEntry deck = decks[nameInFile];
        decks.Remove(nameInFile);
        bool isGone = decks.Count > 0 ? Write(number) : Tell(WriteFileName(number), safeFiles => safeFiles.Delete(WriteFileName(number)));

        if (!isGone)
        {
            decks.Add(nameInFile, deck);
        }
        else if (decks.Count == 0)
        {
            own.Remove(number);
        }

        Refresh();
        return isGone;
    }

    /// <summary>Finds a title that no deck has yet, such as for a copy. Two decks may still have the same title when the player wants it.</summary>
    /// <param name="title">The wanted title.</param>
    /// <returns>The title, or the same with a number after it.</returns>
    public string FindFreeTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        string free = title;

        for (int number = 2; Decks.Any(deck => string.Equals(deck.Deck.Title, free, StringComparison.OrdinalIgnoreCase)); number++)
        {
            free = string.Create(CultureInfo.InvariantCulture, $"{title} {number}");
        }

        return free;
    }

    /// <summary>Gives the deck that the player chose last, also in an earlier game.</summary>
    /// <param name="purpose">For what it was chosen, such as <c>own</c> or <c>enemy</c>.</param>
    /// <returns>The deck, or null when none was chosen or when it is gone.</returns>
    public ShelfDeck? GetChoice(string purpose)
    {
        ArgumentNullException.ThrowIfNull(purpose);
        return choices.TryGetValue(purpose, out string? name) ? Find(name) : null;
    }

    /// <summary>Remembers which deck the player chose.</summary>
    /// <param name="purpose">For what it was chosen, such as <c>own</c> or <c>enemy</c>.</param>
    /// <param name="name">The name of the deck, from <see cref="ShelfDeck.Name"/>.</param>
    public void Choose(string purpose, string name)
    {
        ArgumentNullException.ThrowIfNull(purpose);
        ArgumentNullException.ThrowIfNull(name);

        if (choices.GetValueOrDefault(purpose) != name)
        {
            choices[purpose] = name;
            WriteChoices();
        }
    }

    private static string WriteFileName(int number)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Folder}/deck-{number}.json");
    }

    /// <summary>The names of ready-made decks have no dots, so an own deck never has the name of one of them.</summary>
    private static string WriteName(int number, string nameInFile)
    {
        return string.Create(CultureInfo.InvariantCulture, $"own.{number}.{nameInFile}");
    }

    /// <summary>A new deck can get the number of one that is gone. The player chose that one, and not the new one.</summary>
    private void ForgetChoicesOf(string name)
    {
        string[] purposes = [.. choices.Where(choice => choice.Value == name).Select(choice => choice.Key)];

        foreach (string purpose in purposes)
        {
            choices.Remove(purpose);
        }

        if (purposes.Length > 0)
        {
            WriteChoices();
        }
    }

    private void WriteChoices()
    {
        new SafePlayerFiles(files, warnings).Write(ChoicesFileName, new DeckChoicesFile { Choices = choices }, DeckChoicesFile.Format);
    }

    private ShelfDeck CreateDeck(string name, DeckEntry deck, bool isOwn)
    {
        return new ShelfDeck(name, deck, isOwn, catalog.CheckDeck(deck.ListCards()));
    }

    private void Read(int number)
    {
        string fileName = WriteFileName(number);

        // Each file gets its own, so that it is known which one is damaged.
        SafePlayerFiles safeFiles = new(files, warnings);

        if (safeFiles.Read(fileName, CardDecksFile.Format) is CardDecksFile file)
        {
            own.Add(number, new Dictionary<string, DeckEntry>(file.Decks));
        }
        else if (safeFiles.Problem != PlayerFileProblem.None)
        {
            unreadable.Add(number, fileName);
        }
    }

    private bool Write(int number)
    {
        string fileName = WriteFileName(number);
        return Tell(fileName, safeFiles => safeFiles.Write(fileName, new CardDecksFile { Decks = own[number] }, CardDecksFile.Format));
    }

    /// <summary>Does something with a file, and remembers whether it worked.</summary>
    private bool Tell(string fileName, Func<SafePlayerFiles, bool> change)
    {
        bool hasWorked = change(new SafePlayerFiles(files, warnings));

        if (hasWorked)
        {
            notSaved.Remove(fileName);
        }
        else
        {
            notSaved.Add(fileName);
        }

        return hasWorked;
    }

    private (int Number, string NameInFile) FindOwn(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        foreach ((int number, Dictionary<string, DeckEntry> decks) in own)
        {
            foreach (string nameInFile in decks.Keys)
            {
                if (WriteName(number, nameInFile) == name)
                {
                    return (number, nameInFile);
                }
            }
        }

        throw new ArgumentException($"There is no own deck '{name}'. Ready-made decks never change: add a copy, and change that.", nameof(name));
    }

    private void Refresh()
    {
        IEnumerable<ShelfDeck> ownDecks = own.SelectMany(file => file.Value.Select(deck => CreateDeck(WriteName(file.Key, deck.Key), deck.Value, isOwn: true)));
        Decks = [.. ownDecks.OrderBy(deck => deck.Deck.Title, StringComparer.OrdinalIgnoreCase), .. readyMade];
    }
}

/// <summary>A deck from which a player can choose.</summary>
/// <param name="Name">Its name for the game, which stays the same when the deck gets another title. Players never see it.</param>
/// <param name="Deck">The deck with its title.</param>
/// <param name="IsOwn">Whether the player made it. Ready-made decks never change.</param>
/// <param name="Mistakes">Why nobody can play with it, from <see cref="CardCatalog.CheckDeck"/>.</param>
public sealed record ShelfDeck(string Name, DeckEntry Deck, bool IsOwn, IReadOnlyList<DeckMistake> Mistakes)
{
    /// <summary>Gets whether a match can begin with it.</summary>
    public bool IsReady => Mistakes.Count == 0;
}
