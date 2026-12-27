// 261226_code
// 261226_documentation
namespace Shvlchck.SavedGames;

/// <summary>
/// What a game remembers while it is played, and keeps in a saved game: facts, numbers, and tiles where something changed. It does not
/// know what they mean.
/// </summary>
/// <remarks>
/// A fact is a name that is either set or not, such as <c>met-the-baker</c>. Everything here goes into the file when
/// <see cref="SaveSlots.Save"/> is called, and nothing else does. Whatever a game must not forget has to be one of these three.
/// </remarks>
public sealed class GameMemory
{
    private readonly SortedSet<string> facts = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, int> numbers = new(StringComparer.Ordinal);

    /// <summary>The tiles of each area and each kind of change, in the order in which they are written.</summary>
    private readonly SortedDictionary<(string AreaPath, string Change), SortedSet<(int Row, int Column)>> tiles = new(
        Comparer<(string AreaPath, string Change)>.Create(CompareNames));

    /// <summary>Creates a memory for a new game, with nothing in it.</summary>
    public GameMemory()
    {
    }

    /// <summary>Creates a memory with everything that a saved game remembers.</summary>
    /// <param name="saved">The saved game.</param>
    public GameMemory(SavedGame saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        facts.UnionWith(saved.Facts);

        foreach ((string name, int number) in saved.Numbers)
        {
            numbers[name] = number;
        }

        foreach ((string area, IReadOnlyDictionary<string, IReadOnlyList<SavedTile>> changes) in saved.Tiles)
        {
            foreach ((string change, IReadOnlyList<SavedTile> changedTiles) in changes)
            {
                SetTiles(area, change, changedTiles.Select(tile => (tile.Column, tile.Row)));
            }
        }
    }

    /// <summary>Gets the names of all facts that are set, in alphabetical order.</summary>
    public IReadOnlyCollection<string> Facts => facts;

    /// <summary>Sets a fact. When it is set already, nothing changes.</summary>
    /// <param name="name">Its name, such as <c>met-the-baker</c>.</param>
    public void AddFact(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        facts.Add(name);
    }

    /// <summary>Says whether a fact is set.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>Whether it is.</returns>
    public bool HasFact(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return facts.Contains(name);
    }

    /// <summary>Remembers a whole number, in place of the one that had this name before.</summary>
    /// <param name="name">Its name, such as <c>hitsLeft</c>.</param>
    /// <param name="number">The number.</param>
    public void SetNumber(string name, int number)
    {
        ArgumentNullException.ThrowIfNull(name);
        numbers[name] = number;
    }

    /// <summary>Gives a number.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The number, or null when nothing has set it.</returns>
    public int? GetNumber(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return numbers.TryGetValue(name, out int number) ? number : null;
    }

    /// <summary>Remembers where something changed in an area, in place of all tiles that were known before for this change.</summary>
    /// <param name="area">The file of the area.</param>
    /// <param name="change">What happened there, such as <c>dug</c>.</param>
    /// <param name="changedTiles">The tiles. Columns and rows are counted from 0 at the lower left corner.</param>
    public void SetTiles(string area, string change, IEnumerable<(int Column, int Row)> changedTiles)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(changedTiles);
        tiles[(area, change)] = [.. changedTiles.Select(tile => (tile.Row, tile.Column))];
    }

    /// <summary>Gives the tiles where something changed in an area.</summary>
    /// <param name="area">The file of the area.</param>
    /// <param name="change">What happened there, such as <c>dug</c>.</param>
    /// <returns>The tiles. There are none when nothing was remembered.</returns>
    public IReadOnlySet<(int Column, int Row)> GetTiles(string area, string change)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(change);
        return tiles.TryGetValue((area, change), out SortedSet<(int Row, int Column)>? changedTiles)
            ? changedTiles.Select(tile => (tile.Column, tile.Row)).ToHashSet()
            : new HashSet<(int Column, int Row)>();
    }

    /// <summary>Makes a saved game with everything that is remembered now. The same memory always gives the same file.</summary>
    /// <param name="place">Where the hero is.</param>
    /// <param name="number">The number of the save.</param>
    internal SavedGame CreateSavedGame(SavedPlace place, int number)
    {
        return new SavedGame
        {
            Number = number,
            Title = place.Title,
            AreaPath = place.AreaPath,
            X = place.X,
            Y = place.Y,
            Direction = place.Direction,
            Numbers = new Dictionary<string, int>(numbers),
            Facts = [.. facts],
            Tiles = tiles
                .Where(changed => changed.Value.Count > 0)
                .GroupBy(changed => changed.Key.AreaPath)
                .ToDictionary(area => area.Key, ListChanges),
        };
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<SavedTile>> ListChanges(
        IEnumerable<KeyValuePair<(string AreaPath, string Change), SortedSet<(int Row, int Column)>>> changes)
    {
        return changes.ToDictionary(
            changed => changed.Key.Change,
            changed => (IReadOnlyList<SavedTile>)[.. changed.Value.Select(tile => new SavedTile { Column = tile.Column, Row = tile.Row })]);
    }

    private static int CompareNames((string AreaPath, string Change) one, (string AreaPath, string Change) other)
    {
        int areas = string.CompareOrdinal(one.AreaPath, other.AreaPath);
        return areas != 0 ? areas : string.CompareOrdinal(one.Change, other.Change);
    }
}
