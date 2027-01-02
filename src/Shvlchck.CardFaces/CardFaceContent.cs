// 270102_code
// 270102_documentation
namespace Shvlchck.CardFaces;

/// <summary>What is printed on a card. It knows nothing of the rules of a game.</summary>
/// <param name="Title">Its name.</param>
public sealed record CardFaceContent(string Title)
{
    /// <summary>Gets the group it belongs to, which decides its colors, such as a faction. The file needs a style with this name.</summary>
    public required string Group { get; init; }

    /// <summary>Gets its grade, such as how rare it is, or null for none.</summary>
    public string? Grade { get; init; }

    /// <summary>Gets what kind of card it is, such as creature. Parts can be only for some kinds.</summary>
    public string? Kind { get; init; }

    /// <summary>Gets the line that tells the player what kind of card it is.</summary>
    public string? KindLine { get; init; }

    /// <summary>Gets what it does.</summary>
    public string? Rules { get; init; }

    /// <summary>Gets a text that is only for the mood.</summary>
    public string? Flavor { get; init; }

    /// <summary>Gets what it costs, or null when it costs nothing and shows no number.</summary>
    public int? Cost { get; init; }

    /// <summary>Gets its attack, or null when it has none.</summary>
    public int? Attack { get; init; }

    /// <summary>Gets its health, or null when it has none.</summary>
    public int? Health { get; init; }

    /// <summary>Gets the names of its signs, such as those of its keywords.</summary>
    public IReadOnlyList<string> Signs { get; init; } = [];
}
