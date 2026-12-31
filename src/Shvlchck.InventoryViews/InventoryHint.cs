// 261231_code
// 261231_documentation
namespace Shvlchck.InventoryViews;

/// <summary>One line about what a thing does.</summary>
/// <param name="Text">The line. Begin it with + or - when something gets better or worse, so that nobody needs the color.</param>
/// <param name="Sign">1 for better, -1 for worse, and 0 for neither.</param>
public readonly record struct InventoryHintLine(string Text, int Sign = 0);

/// <summary>Everything that the page says about one thing. The game makes it, because only it knows what its things do.</summary>
/// <param name="Name">Its name, such as with its number when there are more.</param>
/// <param name="About">The sentence about it, or null.</param>
/// <param name="Compared">With what the lines compare it, such as what somebody wears now, or null.</param>
/// <param name="Lines">What it does, or null for nothing.</param>
public sealed record InventoryHint(string Name, string? About = null, string? Compared = null, IReadOnlyList<InventoryHintLine>? Lines = null);
