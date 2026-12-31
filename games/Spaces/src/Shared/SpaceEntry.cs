// 261231_code
// 261231_documentation
namespace Shvlchck.Games.Spaces.Shared;

/// <summary>A space or a subspace in the list of the game.</summary>
/// <param name="Name">Its folder, and the word that starts the game right there, such as <c>fights/from-above</c>.</param>
/// <param name="Title">What the map writes on it.</param>
/// <param name="Says">What it shows, in one short sentence.</param>
/// <param name="Create">Makes it as it is at the beginning, or null as long as nobody has built it. A space with subspaces has none.</param>
internal sealed record SpaceEntry(string Name, string Title, string Says, Func<SpaceTools, ISpace>? Create = null)
{
    public IReadOnlyList<SpaceEntry> Subspaces { get; init; } = [];

    /// <summary>What opens when the player chooses it: itself or its first built subspace. It is null while nothing of it is built.</summary>
    public SpaceEntry? Entrance => Create is not null ? this : Subspaces.FirstOrDefault(subspace => subspace.Create is not null);
}
