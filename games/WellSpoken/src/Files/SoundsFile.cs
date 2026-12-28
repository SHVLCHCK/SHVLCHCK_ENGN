// 261227_code
// 261227_documentation
using Shvlchck.Audio;
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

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

    [DataValue("The state of the song.")]
    public required string SongState { get; init; }

    [DataValue("How long the song takes to begin, in seconds.", Minimum = 0, Maximum = 60)]
    public required float SecondsOfMusicFade { get; init; }

    [DataValue("How the music gets quieter while somebody says real words. Murmuring leaves it alone.")]
    public required MusicDip MusicDip { get; init; }

    [DataValue("How long a voice takes to fade out when the player does not wait for its end, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsOfVoiceFade { get; init; }
}
