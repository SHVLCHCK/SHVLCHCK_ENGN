// 261226_code
// 261226_documentation
namespace Shvlchck.Games.DeepSett.Saving;

/// <summary>
/// What a game remembers while it is played, and keeps in a saved game: facts, numbers, and tiles where something changed. It does not
/// know what they mean.
/// </summary>
internal sealed class GameMemory
{
    private readonly SortedSet<string> facts = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, int> numbers = new(StringComparer.Ordinal);

    /// <summary>The tiles of each area and each kind of change, in the order in which they are written.</summary>
    private readonly SortedDictionary<(string AreaPath, string Change), SortedSet<(int Row, int Column)>> tiles = new(
        Comparer<(string AreaPath, string Change)>.Create(CompareNames));

    /// <summary>Remembers nothing yet.</summary>
    public GameMemory()
    {
    }

    /// <summary>Remembers what a saved game says.</summary>
    public GameMemory(SavedGame saved)
    {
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

    /// <summary>Gets the names of all facts.</summary>
    public IReadOnlyCollection<string> Facts => facts;

    public void AddFact(string name)
    {
        facts.Add(name);
    }

    public bool HasFact(string name)
    {
        return facts.Contains(name);
    }

    public void SetNumber(string name, int number)
    {
        numbers[name] = number;
    }

    /// <summary>Gives a number, or null when nobody has set it.</summary>
    public int? GetNumber(string name)
    {
        return numbers.TryGetValue(name, out int number) ? number : null;
    }

    /// <summary>Says where something changed in an area, in place of what was known before.</summary>
    /// <param name="area">The file of the area.</param>
    /// <param name="change">What happened there, such as <c>dug</c>.</param>
    /// <param name="changedTiles">The tiles.</param>
    public void SetTiles(string area, string change, IEnumerable<(int Column, int Row)> changedTiles)
    {
        tiles[(area, change)] = [.. changedTiles.Select(tile => (tile.Row, tile.Column))];
    }

    /// <summary>Gives the tiles where something changed in an area.</summary>
    public IReadOnlySet<(int Column, int Row)> GetTiles(string area, string change)
    {
        return tiles.TryGetValue((area, change), out SortedSet<(int Row, int Column)>? changedTiles)
            ? changedTiles.Select(tile => (tile.Column, tile.Row)).ToHashSet()
            : new HashSet<(int Column, int Row)>();
    }

    /// <summary>Makes a saved game with everything that is remembered now. The same memory always gives the same file.</summary>
    /// <param name="place">Where the hero is.</param>
    /// <param name="number">The number of the save.</param>
    public SavedGame Save(SavedPlace place, int number)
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

/// <summary>Where somebody continues a saved game.</summary>
/// <param name="Title">The name of the place, for the list of saved games.</param>
/// <param name="AreaPath">The file of the area.</param>
/// <param name="X">Where the hero stands, in tiles from the left edge.</param>
/// <param name="Y">The same from the lower edge.</param>
/// <param name="Direction">The side to which the hero looks.</param>
internal readonly record struct SavedPlace(string Title, string AreaPath, float X, float Y, string Direction);
