// 270101_code
// 270101_documentation
namespace Shvlchck.Cards;

/// <summary>What is printed on a card. What it does or how much it counts is a matter of the game.</summary>
/// <param name="Name">Its name, such as <c>red-7</c> or <c>joker</c>.</param>
/// <param name="Group">The color, the suit or the family that it belongs to, or null when it has none.</param>
/// <param name="Number">Its number, or null when it has none.</param>
public sealed record CardKind(string Name, string? Group = null, int? Number = null);
