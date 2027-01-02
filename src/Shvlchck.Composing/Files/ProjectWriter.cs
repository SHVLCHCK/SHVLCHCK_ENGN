// 261230_code
// 261230_documentation
using System.Text.Json;
using Shvlchck.Music;
using Shvlchck.Music.Files;
using Shvlchck.Music.Notes;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing.Files;

/// <summary>Makes the contents of a project file, byte for byte as the Soundtrack Editor would on the same computer.</summary>
/// <remarks>Lines end as is usual on the computer, as in the editor. The engine's own files have the same line ends everywhere.</remarks>
internal static class ProjectWriter
{
    public static byte[] Write(SoundtrackProject project)
    {
        return JsonSerializer.SerializeToUtf8Bytes(
            new SavedFile(SongFile.Version, Convert(project)), SavedProjectJson.Default.SavedFile);
    }

    private static SavedProject Convert(SoundtrackProject project)
    {
        SongProject song = project.Song;
        ProjectDetails details = project.Details;
        return new SavedProject(
            Convert(song.Score),
            song.BeatsPerMinute,
            song.Octave,
            project.Style,
            song.Mixer,
            project.SoundFont,
            song.Mood,
            song.Remix,
            new SongFileLocks(project.Locks.Parts, project.Locks.Bars),
            details.Name,
            details.Description,
            details.Author,
            details.Version,
            details.Notes,
            details.Notices,
            details.Website,
            Convert(song.Instruments, project.Recorded),
            Convert(project.CreateSavedArrangement()),
            song.States,
            song.Layers,
            Enum.GetValues<SongStinger>().ToDictionary(stinger => stinger.ToString(), stinger => Convert(song.Stingers[stinger])));
    }

    private static SavedScore Convert(Score score)
    {
        return new SavedScore(
            score.Seed,
            score.GeneratorVersion,
            score.Tonic,
            score.Mode,
            score.BeatsPerMinute,
            score.Intro,
            score.A,
            score.B,
            score.C,
            score.Break,
            score.Outro,
            score.Genre);
    }

    private static SavedInstruments Convert(Instruments instruments, RecordedInstruments recorded)
    {
        return new SavedInstruments(
            instruments.DrumKit,
            instruments.Bass,
            instruments.Harmony,
            instruments.Melody,
            instruments.Pad,
            instruments.CounterMelody,
            recorded.IsSampled,
            recorded.Bass,
            recorded.Harmony,
            recorded.Melody,
            recorded.Pad,
            recorded.CounterMelody);
    }

    private static SavedSnapshot? Convert(SavedArrangement? arrangement)
    {
        return arrangement is null
            ? null
            : new SavedSnapshot(
                arrangement.ArrangerVersion,
                arrangement.Fingerprint,
                arrangement.TempoScale,
                arrangement.Cutoff,
                arrangement.Score is null ? null : Convert(arrangement.Score));
    }

    private static SongFileStinger Convert(IReadOnlyList<StingerVersion> versions)
    {
        StingerVersion main = versions[0];
        return new SongFileStinger(main.Bars, main.Notes, main.Drums, [.. versions.Skip(1)]);
    }
}
