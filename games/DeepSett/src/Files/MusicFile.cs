// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Music;

namespace Shvlchck.Games.DeepSett.Files;

/// <summary>The contents of <c>music.json</c>: which song plays where, and how it follows what happens. It never changes the game.</summary>
internal sealed record MusicFile
{
    public const string FileName = "music.json";

    public static DataFormat<MusicFile> Format { get; } = new(
        "music", version: 1, "The music of the game, and how it follows what happens.", DeepSettJson.Default.MusicFile);

    [DataValue(
        "The song of each place, which is a project file of the Soundtrack Editor. The names of the places are those in world/grounds.json, "
            + "and an area says in 'place' which one it is. Areas with the same song play on without a break.",
        FileExtension = ".song")]
    public required IReadOnlyDictionary<string, string> Songs { get; init; }

    [DataValue("How long one song fades into the next, in seconds. 0 changes at once.", Minimum = 0, Maximum = 60)]
    public required float FadeSeconds { get; init; }

    [DataValue(
        "How loud the music is in the game, from 0 for silent to 1 for as loud as in the song. The player's setting comes on top.",
        Minimum = 0,
        Maximum = 1)]
    public required float Volume { get; init; }

    [DataValue("How loud the music is behind the title, the pause, the inventory and the other menus.", Minimum = 0, Maximum = 1)]
    public required float MenuVolume { get; init; }

    [DataValue("Which state of the songs belongs to what. The names are those in the Soundtrack Editor, and every song needs all of them.")]
    public required MusicStates States { get; init; }

    [DataValue("How long a fight must be over before the music gets calm again, in seconds.", Minimum = 0, Maximum = 60)]
    public required float SecondsBeforeCalm { get; init; }

    [DataValue("The short tunes that play over the song.")]
    public required MusicStingers Stingers { get; init; }

    /// <summary>Reads the file and checks it.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="places">The names of all places.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static MusicFile Read(GameData data, IEnumerable<string> places)
    {
        MusicFile file = data.Read(FileName, Format);
        string[] known = [.. places.Order(StringComparer.Ordinal)];
        string[] mistakes =
        [
            .. known.Where(place => !file.Songs.ContainsKey(place)).Select(place =>
                $"The place '{place}' has no song. Add \"{place}\" to 'songs', with the name of a file such as songs/forest.song."),
            .. file.Songs.Keys.Where(place => !known.Contains(place)).Select(place =>
                $"There is no place '{place}' in {GroundsFile.FileName}. The places are {string.Join(", ", known)}."),
        ];
        return mistakes.Length == 0 ? file : throw DataMistake.In(FileName, mistakes);
    }
}

/// <summary>Which state of the songs belongs to what.</summary>
internal sealed record MusicStates
{
    [DataValue("Nobody is after her. Also for the title.")]
    public required string Calm { get; init; }

    [DataValue("An enemy is after her.")]
    public required string Fight { get; init; }

    [DataValue("She fights the giant honey badger.")]
    public required string Badger { get; init; }
}

/// <summary>Which short tune plays for what. Each one can be left out. When several belong to the same moment, the last one of these plays.</summary>
internal sealed record MusicStingers
{
    [DataValue("Something hurts her. Leave it out for no tune.")]
    public SongStinger? Hit { get; init; }

    [DataValue("She gets an item. Leave it out for no tune.")]
    public SongStinger? Item { get; init; }

    [DataValue("She rests at a campfire. Leave it out for no tune.")]
    public SongStinger? Rest { get; init; }

    [DataValue("The giant honey badger notices her. Leave it out for no tune.")]
    public SongStinger? BadgerAppears { get; init; }

    [DataValue("The giant honey badger gives up. Leave it out for no tune.")]
    public SongStinger? BadgerBeaten { get; init; }

    [DataValue("That was her last hit, and she is beaten. Leave it out for no tune.")]
    public SongStinger? Beaten { get; init; }

    [DataValue("She has finished the main or the side quest. Leave it out for no tune.")]
    public SongStinger? QuestFinished { get; init; }
}
