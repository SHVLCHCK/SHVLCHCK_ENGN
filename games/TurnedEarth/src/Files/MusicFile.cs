// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Music;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>music.json</c>: the song, and how it follows the battle. It never changes the game.</summary>
internal sealed record MusicFile
{
    public const string FileName = "music.json";

    public static DataFormat<MusicFile> Format { get; } = new(
        "music", version: 1, "The music of the game, and how it follows the battle.", TurnedEarthJson.Default.MusicFile);

    [DataValue("The song, which is a project file of the Soundtrack Editor.", FileExtension = ".song")]
    public required string Song { get; init; }

    [DataValue(
        "How loud the music is in the game, from 0 for silent to 1 for as loud as in the song. The player's setting comes on top.",
        Minimum = 0,
        Maximum = 1)]
    public required float Volume { get; init; }

    [DataValue("How long the song takes to fade in when the game starts, in seconds.", Minimum = 0, Maximum = 60)]
    public required float FadeSeconds { get; init; }

    [DataValue("Which state of the song belongs to what. The names are those in the Soundtrack Editor.")]
    public required MusicStates States { get; init; }

    [DataValue("How long the raiders must have had their turn before the music changes, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsBeforeRaiders { get; init; }

    [DataValue("For how long the music of the raiders' turn stays at least, in seconds.", Minimum = 0, Maximum = 60)]
    public required float LeastSecondsOfRaiders { get; init; }

    [DataValue("The short tunes that play over the song.")]
    public required MusicStingers Stingers { get; init; }

    /// <summary>Lists the states, with the name of each in this file.</summary>
    public IEnumerable<(string Name, string State)> ListStates()
    {
        return
        [
            ("menus", States.Menus), ("planning", States.Planning), ("raiders", States.Raiders),
            ("badgerPlanning", States.BadgerPlanning), ("badger", States.Badger),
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
    [DataValue("The title, the menus and what is said before a battle.")]
    public required string Menus { get; init; }

    [DataValue("The player plans. Also after a battle.")]
    public required string Planning { get; init; }

    [DataValue("The raiders have their turn.")]
    public required string Raiders { get; init; }

    [DataValue("The player plans, with the badger in the battle.")]
    public required string BadgerPlanning { get; init; }

    [DataValue("The raiders have their turn, with the badger in the battle.")]
    public required string Badger { get; init; }
}

/// <summary>Which short tune plays for what. Each one can be left out.</summary>
internal sealed record MusicStingers
{
    [DataValue("A battle is won. Leave it out for no tune.")]
    public SongStinger? Won { get; init; }

    [DataValue("A battle is lost. Leave it out for no tune.")]
    public SongStinger? Lost { get; init; }

    [DataValue("A battle with the badger begins. Leave it out for no tune.")]
    public SongStinger? BadgerAppears { get; init; }

    [DataValue("The badger is stuck in a ditch. Leave it out for no tune.")]
    public SongStinger? BadgerStuck { get; init; }

    [DataValue("Earth closes a hole. Leave it out for no tune.")]
    public SongStinger? HoleClosed { get; init; }
}
