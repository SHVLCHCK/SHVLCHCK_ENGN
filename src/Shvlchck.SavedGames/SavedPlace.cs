// 261226_code
// 261226_documentation
namespace Shvlchck.SavedGames;

/// <summary>Where a player goes on when a saved game is loaded.</summary>
/// <param name="Title">The name of the place as the player sees it, for the list of saved games.</param>
/// <param name="AreaPath">The file of the area, such as <c>areas/forest.json</c>.</param>
/// <param name="X">Where the hero stands, in tiles from the left edge.</param>
/// <param name="Y">Where the hero stands, in tiles from the lower edge.</param>
/// <param name="Direction">The side to which the hero looks. The game decides which names it uses.</param>
public readonly record struct SavedPlace(string Title, string AreaPath, float X, float Y, string Direction);
