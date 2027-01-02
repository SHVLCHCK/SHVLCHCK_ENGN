// 270102_code
// 270102_documentation
namespace Shvlchck.CardTables;

/// <summary>A button as it is now.</summary>
/// <param name="Spot">Which button it is.</param>
/// <param name="Text">What it says.</param>
/// <param name="Place">Where it is and how large.</param>
/// <param name="IsMain">Whether it is what most players want to press next.</param>
/// <param name="IsChosen">Whether it shows something that is chosen already, such as a deck.</param>
public sealed record TableButton(TableSpot Spot, string Text, TableArea Place, bool IsMain = false, bool IsChosen = false)
{
    /// <summary>Gets the sign on it, or null. With a text, it is at the left.</summary>
    public string? Sign { get; init; }

    /// <summary>Gets the name of the color of its sign or its gem.</summary>
    public string SignColor { get; init; } = "sign";

    /// <summary>Gets whether it is dark, because pressing it would do nothing now but say why.</summary>
    public bool IsDark { get; init; }

    /// <summary>Gets a number on a small gem at the left, such as what a card costs, or null.</summary>
    public string? Badge { get; init; }

    /// <summary>Gets a short text at the right, such as a number, or null.</summary>
    public string? Note { get; init; }

    /// <summary>Gets whether it is a line in a list. Its text begins at the left, and it has no rim.</summary>
    public bool IsLine { get; init; }
}
