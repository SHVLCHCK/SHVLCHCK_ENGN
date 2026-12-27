// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>What everybody of one kind can do.</summary>
/// <param name="Key">Its name in the data files, such as <c>smith</c>.</param>
/// <param name="Name">Its name for the player.</param>
/// <param name="Size">How many tiles it is wide and high.</param>
/// <param name="Hearts">How many hearts it begins with.</param>
/// <param name="Steps">How many steps it can go in a turn.</param>
/// <param name="Blow">How it strikes.</param>
internal sealed record PieceKind(string Key, string Name, int Size, int Hearts, int Steps, Blow Blow);

/// <summary>How somebody strikes.</summary>
/// <param name="Name">What the player reads, such as "hammer".</param>
/// <param name="Hearts">How many hearts it takes away.</param>
/// <param name="Pushes">True when it pushes whoever is struck one tile back.</param>
internal sealed record Blow(string Name, int Hearts, bool Pushes);
