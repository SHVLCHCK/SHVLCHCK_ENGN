// 261231_code
// 270101_documentation
namespace Shvlchck.Games.Spaces.Shared;

/// <summary>A place in the list of the game. It can have smaller places in it.</summary>
/// <param name="Name">Its folder, and the word that starts the game right there, such as <c>fights/from-above</c>.</param>
/// <param name="Title">What players read.</param>
/// <param name="Says">What it shows, in one short sentence.</param>
/// <param name="Create">Makes it as it is at the beginning, or null as long as nobody has built it. A place with smaller ones in it has none.</param>
internal sealed record SpaceEntry(string Name, string Title, string Says, Func<SpaceTools, ISpace>? Create = null)
{
    public IReadOnlyList<SpaceEntry> Subspaces { get; init; } = [];

    /// <summary>What opens when the player chooses it: itself or the first built place in it. It is null while nothing of it is built.</summary>
    public SpaceEntry? Entrance => Create is not null ? this : Subspaces.FirstOrDefault(subspace => subspace.Create is not null);
}
