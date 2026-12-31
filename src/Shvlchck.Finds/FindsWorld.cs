// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.Finds;

/// <summary>A tile with a name on one of the maps of a game.</summary>
/// <param name="Area">The file of the area, as in <see cref="WalkArea.FileName"/>.</param>
/// <param name="Mark">The mark of the tile.</param>
public sealed record MarkInArea(string Area, string Mark);

/// <summary>One map that a player walks on, for <see cref="FindsCheck"/>.</summary>
/// <param name="FileName">The file with the map, for messages, and to name it in <see cref="MarkInArea"/>.</param>
/// <param name="Map">The map. The check does not change it.</param>
public sealed record WalkArea(string FileName, TileMap Map)
{
    /// <summary>Gets where the ways out lead: by the mark of a tile of this map, the tile where one arrives.</summary>
    public IReadOnlyDictionary<string, MarkInArea> Exits { get; init; } = new Dictionary<string, MarkInArea>();
}

/// <summary>
/// One way in which facts come to be set, for <see cref="FindsCheck"/>: a talk with somebody, something that happens in the game, or the
/// steps of a quest.
/// </summary>
/// <param name="Rule">What has to be set before, and what is set then.</param>
public sealed record FactSource(FactRule Rule)
{
    /// <summary>Gets where somebody has to be for it, such as at the person who is talked to, or null when it needs no place.</summary>
    public MarkInArea? At { get; init; }
}

/// <summary>Everything that <see cref="FindsCheck"/> needs to know about a game beside its chests and doors.</summary>
/// <param name="Areas">The maps.</param>
/// <param name="Start">Where a new game begins.</param>
public sealed record FindsWorld(IReadOnlyList<WalkArea> Areas, MarkInArea Start)
{
    /// <summary>Gets the ways in which facts are set, such as the conversations and what only the code of the game does.</summary>
    public IReadOnlyList<FactSource> Sources { get; init; } = [];

    /// <summary>Gets the facts that a player has to be able to reach, such as the ones that quests set when they are done.</summary>
    public IReadOnlyList<string> Goals { get; init; } = [];

    /// <summary>Gets the facts that a new game begins with.</summary>
    public IReadOnlyList<string> StartFacts { get; init; } = [];
}
