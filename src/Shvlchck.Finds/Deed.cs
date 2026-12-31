// 261230_code
// 261230_documentation
namespace Shvlchck.Finds;

/// <summary>Something that a player can do in the eyes of the check: open a chest or a door, talk to somebody, or make something happen.</summary>
internal sealed record Deed
{
    public static readonly IReadOnlyDictionary<string, int> NoThings = new Dictionary<string, int>();

    /// <summary>The name of the chest or door, or null for another deed.</summary>
    public string? Name { get; init; }

    public bool IsDoor { get; init; }

    public IReadOnlyList<string> NeedsFacts { get; init; } = [];

    public string? NeedsThing { get; init; }

    public bool UsesItUp { get; init; }

    public IReadOnlyDictionary<string, int> Holds { get; init; } = NoThings;

    public IReadOnlyList<string> SetsFacts { get; init; } = [];

    /// <summary>The area where it happens. It counts only when <see cref="Tiles"/> is not null.</summary>
    public int Area { get; init; }

    /// <summary>The tiles at which it happens, one of which has to be reached, or null when it needs no place.</summary>
    public IReadOnlyList<(int Column, int Row)>? Tiles { get; init; }
}
