// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardCollections;

/// <summary>Which decks the player chose last. <see cref="DeckShelf"/> reads and writes it.</summary>
internal sealed record DeckChoicesFile
{
    [DataValue("The names of the decks that the player chose last, by what they chose them for.")]
    public required IReadOnlyDictionary<string, string> Choices { get; init; }

    public static DataFormat<DeckChoicesFile> Format { get; } = new(
        "deck-choices", version: 1, "The decks that a player chose last.", CardCollectionsJson.Default.DeckChoicesFile);
}
