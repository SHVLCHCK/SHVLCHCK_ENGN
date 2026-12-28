// 261228_code
// 261228_documentation
using Shvlchck.Audio;
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The states of the song, by the moments of the game.</summary>
internal sealed record SongStates
{
    [DataValue("The title, the menus and the pause.")]
    public required string Menus { get; init; }

    [DataValue("The village and the room.")]
    public required string Village { get; init; }

    [DataValue("Inside the well.")]
    public required string Well { get; init; }

    [DataValue("While the badger is there.")]
    public required string Badger { get; init; }

    [DataValue("While a jar is open.")]
    public required string Jar { get; init; }
}

/// <summary>Sounds that the game plays by itself, without a direction in a scene.</summary>
internal sealed record SoundCues
{
    [DataValue("Somebody comes in who is a jar.")]
    public required string JarArrives { get; init; }

    [DataValue("The wax of a jar gets loose.")]
    public required string WaxLoose { get; init; }

    [DataValue("The wax comes off.")]
    public required string WaxOff { get; init; }

    [DataValue("A line of a menu is selected.")]
    public required string MenuMove { get; init; }

    [DataValue("A line of a menu is chosen.")]
    public required string MenuSelect { get; init; }

    [DataValue("The person who counts as the badger for the song, by the name in cast.json.")]
    public required string Badger { get; init; }
}

/// <summary>The contents of <c>sounds.json</c>: sounds, echoes and the song.</summary>
internal sealed record SoundsFile
{
    public const string FileName = "sounds.json";

    public static DataFormat<SoundsFile> Format { get; } = new(
        "sounds", version: 1, "The sounds, the echoes and the song.", WellSpokenJson.Default.SoundsFile);

    [DataValue("The sounds that a scene can play, by names of your own.")]
    public required IReadOnlyDictionary<string, SoundEntry> Sounds { get; init; }

    [DataValue("The echoes of places and jars, by names of your own.")]
    public required IReadOnlyDictionary<string, EchoSettings> Echoes { get; init; }

    [DataValue("The song that plays while the story is told.", FileExtension = ".song")]
    public required string Song { get; init; }

    [DataValue("How loud the song is, before the player's own volume.", Minimum = 0, Maximum = 1)]
    public required float MusicVolume { get; init; }

    [DataValue("Which state of the song belongs to which moment.")]
    public required SongStates States { get; init; }

    [DataValue("Which sounds and which tune play on their own.")]
    public required SoundCues Cues { get; init; }

    [DataValue("How long the music stays quiet after a jar is empty, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfSilenceAfterJar { get; init; }

    [DataValue("How long the song takes to begin, in seconds.", Minimum = 0, Maximum = 60)]
    public required float SecondsOfMusicFade { get; init; }

    [DataValue("How the music gets quieter while somebody says real words.")]
    public required MusicDip WordsDip { get; init; }

    [DataValue("How the music gets quieter while a jar speaks. It almost stops.")]
    public required MusicDip JarDip { get; init; }

    [DataValue("How the music gets quieter while somebody murmurs.")]
    public required MusicDip MurmurDip { get; init; }

    [DataValue("Which part of the volume of the sound that goes on is left while somebody speaks.", Minimum = 0, Maximum = 1)]
    public required float AmbientWhileSpeaking { get; init; }

    [DataValue("How long a voice takes to fade out when the player does not wait for its end, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsOfVoiceFade { get; init; }
}
