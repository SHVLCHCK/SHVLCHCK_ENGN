// 261230_code
// 261230_documentation
namespace Shvlchck.Music;

/// <summary>
/// The names that a game uses in its code for its music. With them, <see cref="GameMusic.Load"/> finds a name that is missing in
/// <c>music.json</c> at the start, and not only when the first enemy comes.
/// It also finds names in the file that the game never uses. A list without names is not checked.
/// </summary>
public sealed record GameMusicNames
{
    /// <summary>Gets the moods that the game sets. The last mood of the file is heard by itself and need not be here.</summary>
    public IReadOnlyCollection<string> Moods { get; init; } = [];

    /// <summary>Gets the places that the game names.</summary>
    public IReadOnlyCollection<string> Places { get; init; } = [];

    /// <summary>Gets the short tunes that the game asks for.</summary>
    public IReadOnlyCollection<string> Tunes { get; init; } = [];
}
