// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Music.Following;

/// <summary>The contents of <c>music.json</c>: the songs of a game, and how they follow what happens.</summary>
internal sealed record GameMusicFile
{
    [DataValue(
        "The song of every place that has none of its own, a project file of the Soundtrack Editor. Leave it out when every place has one.",
        FileExtension = ".song")]
    public string? Song { get; init; }

    [DataValue(
        "How loud the music is while the game goes on, from 0 for silent to 1 for as loud as in the song. The player's setting comes on top.",
        Minimum = 0,
        Maximum = 1)]
    public required float Volume { get; init; }

    [DataValue("How loud the music is on the title and in menus. Leave it out for as loud as while playing.", Minimum = 0, Maximum = 1)]
    public float? MenuVolume { get; init; }

    [DataValue("How loud the music is while the game is paused. Leave it out for as loud as in menus.", Minimum = 0, Maximum = 1)]
    public float? PauseVolume { get; init; }

    [DataValue("How long the first song takes to get loud when the game starts, in seconds. Leave it out to begin at once.", Minimum = 0, Maximum = 60)]
    public float? FadeInSeconds { get; init; }

    [DataValue("How long one song fades into the song of another place, in seconds. Leave it out to change at once.", Minimum = 0, Maximum = 60)]
    public float? FadeSeconds { get; init; }

    [DataValue(
        "What the music can fit to, with the most important first. When several are true, the first of them is heard. The last one is heard "
            + "when no other is true, so it is the calm one.")]
    public required IReadOnlyList<MusicMoodEntry> Moods { get; init; }

    [DataValue(
        "The places of the game, by names of your own, such as 'forest'. A place can have a song of its own, or other states of the same "
            + "song. Begin with the place where the game starts. Leave it out when the music is the same everywhere.")]
    public IReadOnlyDictionary<string, MusicPlaceEntry>? Places { get; init; }

    [DataValue(
        "The short tunes that play over the song, with the most important first. When several belong to the same moment, only the first of "
            + "them is heard.")]
    public IReadOnlyList<MusicTuneEntry>? Tunes { get; init; }

    public static DataFormat<GameMusicFile> Format { get; } = new(
        "music", version: 1, "The music of the game, and how it follows what happens.", GameMusicJson.Default.GameMusicFile);

    /// <summary>Gives the state of the song for a mood in a place.</summary>
    /// <param name="place">The place, or null when the game names none.</param>
    /// <param name="mood">The number of the mood in the list.</param>
    public string GetState(MusicPlaceEntry? place, int mood)
    {
        MusicMoodEntry entry = Moods[mood];
        return place?.State ?? place?.States?.GetValueOrDefault(entry.Name) ?? entry.State;
    }
}

/// <summary>One thing that the music can fit to.</summary>
internal sealed record MusicMoodEntry
{
    [DataValue("A name of your own, such as 'fight'. The game says with it whether this is true now.")]
    public required string Name { get; init; }

    [DataValue("The state of the song, with its name in the Soundtrack Editor, such as 'combat'.")]
    public required string State { get; init; }

    [DataValue(
        "How long it is still heard after it is over, in seconds, unless another mood begins. This keeps the music from changing back and "
            + "forth when an enemy comes and goes. Leave it out to change at once.",
        Minimum = 0,
        Maximum = 600)]
    public float? LastsOnSeconds { get; init; }

    [DataValue(
        "How long it is heard at least, in seconds. Only a more important mood can end it sooner. Leave it out for no shortest time.",
        Minimum = 0,
        Maximum = 600)]
    public float? ShortestSeconds { get; init; }

    [DataValue(
        "How long it has to be true before it is heard, in seconds. What is over sooner is never heard. Leave it out to begin at once.",
        Minimum = 0,
        Maximum = 600)]
    public float? BeginsAfterSeconds { get; init; }
}

/// <summary>How the music of one place differs from that of the others.</summary>
internal sealed record MusicPlaceEntry
{
    [DataValue("The song of this place. Leave it out for the song of the game. Places with the same song play on without a break.", FileExtension = ".song")]
    public string? Song { get; init; }

    [DataValue("The one state that is heard here, whatever the mood is. Leave it out when the music follows the moods.")]
    public string? State { get; init; }

    [DataValue("Other states for some moods, by the names of the moods. Leave it out when each mood has its usual state.")]
    public IReadOnlyDictionary<string, string>? States { get; init; }
}

/// <summary>One short tune.</summary>
internal sealed record MusicTuneEntry
{
    [DataValue("A name of your own, such as 'questFinished'. The game asks for the tune with it.")]
    public required string Name { get; init; }

    [DataValue("The short tune of the song. Leave it out for no tune, for example when a sound says it better.")]
    public SongStinger? Tune { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GameMusicFile))]
internal sealed partial class GameMusicJson : JsonSerializerContext;
