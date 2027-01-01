// 270101_code
// 270101_documentation
using Shvlchck.Games.Blank.Shared;

namespace Shvlchck.Games.Blank;

/// <summary>All places of the game. The title screen has a line for each of them, so a new place needs only its line here.</summary>
/// <remarks>
/// The command <c>add</c> writes the line of a place that it copies from Common Ground at the end. To remove a place from the game, delete
/// its line, its folder and its tests.
/// </remarks>
internal static class SpaceList
{
    public static IReadOnlyList<SpaceEntry> All { get; } =
    [
        new("play", "Play", "The game itself.", tools => new Play.PlaySpace(tools)),

        // Only with the times.
        new("best-times", "Best times", "The best times of the player.", tools => new BestTimes.BestTimesSpace(tools)),
    ];

    /// <summary>Every place, also those in other places.</summary>
    public static IEnumerable<SpaceEntry> Everything => All.SelectMany(space => space.Subspaces.Prepend(space));

    /// <summary>Finds the place with a name, or gives null.</summary>
    public static SpaceEntry? Find(string name)
    {
        return Everything.FirstOrDefault(space => space.Name == name);
    }
}
