// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Music;

namespace Shvlchck.Games.CallASpade.Files;

/// <summary>The contents of <c>music.json</c>: the song, and how it follows the game. It never changes the game.</summary>
internal sealed record MusicFile
{
    public const string FileName = "music.json";

    public static DataFormat<MusicFile> Format { get; } = new(
        "music", version: 1, "The music of the game, and how it follows it.", CallASpadeJson.Default.MusicFile);

    [DataValue("The song, which is a project file of the Soundtrack Editor.", FileExtension = ".song")]
    public required string Song { get; init; }

    [DataValue(
        "How loud the music is in the game, from 0 for silent to 1 for as loud as in the song. The player's setting comes on top.",
        Minimum = 0,
        Maximum = 1)]
    public required float Volume { get; init; }

    [DataValue("How long the song takes to fade in when the game starts, in seconds.", Minimum = 0, Maximum = 60)]
    public required float FadeSeconds { get; init; }

    [DataValue("The guest who gets the sly music, by their name in guests.json.")]
    public required string SlyGuest { get; init; }

    [DataValue("Which state of the song belongs to what. The names are those in the Soundtrack Editor.")]
    public required MusicStates States { get; init; }

    [DataValue("The short tunes that play over the song.")]
    public required MusicStingers Stingers { get; init; }

    /// <summary>Lists the states, with the name of each in this file.</summary>
    public IEnumerable<(string Name, string State)> ListStates()
    {
        return
        [
            ("menus", States.Menus), ("villagers", States.Villagers), ("lastCards", States.LastCards), ("badger", States.Badger),
            ("badgerLastCards", States.BadgerLastCards),
        ];
    }

    /// <summary>Finds states that the song does not have.</summary>
    /// <param name="stateNames">The states of the song.</param>
    public IEnumerable<string> FindMistakes(IReadOnlyList<string> stateNames)
    {
        return ListStates()
            .Where(entry => !stateNames.Contains(entry.State))
            .Select(entry => $"'states' has '{entry.State}' for '{entry.Name}', but {Song} has no such state. It has {string.Join(", ", stateNames)}.");
    }
}

/// <summary>Which state of the song belongs to what.</summary>
internal sealed record MusicStates
{
    [DataValue("The menus, the story and the pages.")]
    public required string Menus { get; init; }

    [DataValue("A game against a neighbor.")]
    public required string Villagers { get; init; }

    [DataValue("The last cards of such a game, when nobody draws any more.")]
    public required string LastCards { get; init; }

    [DataValue("A game against the sly guest.")]
    public required string Badger { get; init; }

    [DataValue("Its last cards.")]
    public required string BadgerLastCards { get; init; }
}

/// <summary>Which short tune plays for what. Each one can be left out.</summary>
internal sealed record MusicStingers
{
    [DataValue("The player gets a treasure. Leave it out for no tune.")]
    public SongStinger? Treasure { get; init; }

    [DataValue("The player dug too deep. Leave it out for no tune.")]
    public SongStinger? CaveIn { get; init; }

    [DataValue("The other one digs a treasure up. Leave it out for no tune.")]
    public SongStinger? OtherTreasure { get; init; }

    [DataValue("A game is won. Leave it out for no tune.")]
    public SongStinger? Won { get; init; }

    [DataValue("A game is lost. Leave it out for no tune.")]
    public SongStinger? Lost { get; init; }

    [DataValue("The badger knocks at the door. Leave it out for no tune.")]
    public SongStinger? Knock { get; init; }

    [DataValue("The last card was drawn. Leave it out for no tune.")]
    public SongStinger? LastCard { get; init; }
}
