// 261230_code
// 261230_documentation
using Shvlchck.Composing.Writing;
using Shvlchck.Core;
using Shvlchck.Music.Files;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing;

/// <summary>What a song gets from its style: the sounds of its parts, and the mixer to begin with.</summary>
internal sealed record StyleSettings(Instruments Instruments, bool IsSampled, Mixer Mixer)
{
    /// <exception cref="ShvlchckException">Thrown when there is no such style. The message lists all of them.</exception>
    public static StyleSettings Find(string name)
    {
        BuiltInStyle style = BuiltInStyle.Find(name)
            ?? throw UnknownName.CreateError("style", name, BuiltInStyle.All.Select(known => known.Name));
        SongFileMixer mixer = style.Mix;
        return new StyleSettings(
            new Instruments(style.DrumKit, style.Bass, style.Harmony, style.Melody, style.Pad, style.CounterMelody),
            style.Sampled,
            new Mixer(
                mixer.Drums,
                mixer.Bass,
                mixer.Harmony,
                mixer.Melody,
                mixer.Percussion,
                mixer.Pad!,
                mixer.CounterMelody!,
                mixer.RoomSize,
                mixer.EchoBeats,
                mixer.EchoFeedback,
                mixer.Master));
    }
}

/// <summary>Which recorded instruments of a SoundFont play the song, as the numbers of MIDI programs.</summary>
/// <param name="IsSampled">Whether the style uses recorded instruments when there is a SoundFont.</param>
/// <param name="Bass">The bass.</param>
/// <param name="Harmony">The harmony.</param>
/// <param name="Melody">The melody.</param>
/// <param name="Pad">The pad.</param>
/// <param name="CounterMelody">The counter-melody.</param>
internal sealed record RecordedInstruments(bool IsSampled, int Bass, int Harmony, int Melody, int Pad, int CounterMelody)
{
    /// <summary>The instruments follow the genre. One that does not exist, as a file can name it, gets those of the first genre.</summary>
    public static RecordedInstruments Create(bool isSampled, string genreName)
    {
        Genre genre = Genre.FindOrFirst(genreName);
        return new RecordedInstruments(
            isSampled, genre.BassProgram, genre.HarmonyProgram, genre.MelodyProgram, genre.PadProgram, genre.CounterProgram);
    }
}
