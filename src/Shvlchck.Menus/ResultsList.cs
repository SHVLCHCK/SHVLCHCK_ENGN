// 261230_code
// 261230_documentation
namespace Shvlchck.Menus;

/// <summary>One line of a list of results, ready to show.</summary>
/// <param name="Value">The result, such as "1250" or "1:05.23". It stands at the right.</param>
/// <param name="Text">What belongs to it, such as "Level 3", or null. It stands beside the place.</param>
public readonly record struct ResultLine(string Value, string? Text = null);

/// <summary>A list of results, ready to show on a <see cref="ResultsMenu"/>.</summary>
/// <param name="Name">What the list is about, such as "The meadow, 3 laps".</param>
/// <param name="Lines">The results, with the best one first.</param>
public sealed record ResultsList(string Name, IReadOnlyList<ResultLine> Lines);
