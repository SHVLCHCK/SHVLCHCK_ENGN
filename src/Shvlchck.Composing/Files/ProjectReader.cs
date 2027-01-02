// 261230_code
// 261230_documentation
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Music;
using Shvlchck.Music.Arranging;
using Shvlchck.Music.Files;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing.Files;

/// <summary>Reads a project of any version of the Soundtrack Editor, to change it. Games read only the current version.</summary>
internal static class ProjectReader
{
    private const int FirstVersion = 1;

    /// <summary>
    /// Older versions of the editor saved values that later ones do not have. They are left out, as the editor does. In a current file,
    /// such a value is a typing mistake.
    /// </summary>
    private static readonly DataFormat<SongFile> OlderFormat =
        new("song", SongFile.Version, "A project of the Soundtrack Editor.", SongFileJson.Default.SongFile)
        {
            Origin = SongFile.Format.Origin with { AllowsUnknownValues = true },
        };

    /// <param name="contents">The bytes of the file.</param>
    /// <param name="displayName">The name to use in error messages.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is not a project, is from a newer version, or has mistakes. The message lists all of them.
    /// </exception>
    public static SoundtrackProject Read(byte[] contents, string displayName)
    {
        byte[] json = OlderProject.IsZip(contents) ? OlderProject.Unzip(contents, displayName) : contents;

        if (ReadTree(json) is not JsonNode tree)
        {
            // Reading it as a current project explains what is wrong with the text, and in which line.
            return Read(json, displayName, SongFile.Format);
        }

        int version = FindVersion(tree);

        switch (version)
        {
            case < FirstVersion:
                throw new ShvlchckException(
                    MusicErrorCodes.NotASong, $"'{displayName}' is not a project of the Soundtrack Editor. Use a file that it saved.");

            case > SongFile.Version:
                throw new ShvlchckException(
                    MusicErrorCodes.NewerSong, $"'{displayName}' cannot be opened. {SongFile.Format.Origin.AdviceForNewer}");

            case SongFile.Version:
                return Read(json, displayName, SongFile.Format);

            default:
                return ReadOlder(OlderProject.Upgrade(tree.AsObject(), version), displayName);
        }
    }

    /// <summary>The lines of the upgraded text are not those of the file, so the errors do not name them.</summary>
    private static SoundtrackProject ReadOlder(byte[] upgradedJson, string displayName)
    {
        try
        {
            return Read(upgradedJson, displayName, OlderFormat);
        }
        catch (ShvlchckException exception)
        {
            throw new ShvlchckException(exception.Code, [.. exception.Problems.Select(problem => problem with { Line = null })]);
        }
    }

    private static SoundtrackProject Read(byte[] json, string displayName, DataFormat<SongFile> format)
    {
        SongFileProject file = format.Read(json, displayName, otherFiles: null, MusicErrorCodes.MistakeInSong).Project;
        file = file with { StingerDefinitions = AddMissingStingers(file.StingerDefinitions) };
        ThrowIfAny(SongFileChecker.Check(file, json, displayName));

        SongProject song = SongFileCompleter.Complete(file);
        return new SoundtrackProject(
            song,
            file.Style,
            ReadRecorded(file),
            file.SoundFont,
            new SongLocks(file.Locks?.Parts ?? 0, file.Locks?.Bars ?? 0),
            new ProjectDetails(
                file.Name ?? "",
                file.Description ?? "",
                file.Author ?? "",
                file.Version ?? "",
                file.Notes ?? "",
                file.Notices ?? "",
                file.Website ?? ""),
            ReadArrangement(file.Snapshot, song, json, displayName));
    }

    /// <summary>Returns null when the text is not JSON.</summary>
    private static JsonNode? ReadTree(byte[] json)
    {
        try
        {
            return JsonNode.Parse(
                DataFileChecker.SkipByteOrderMark(json), documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Gives 0 when the file does not say its version, so that it cannot be a project.</summary>
    private static int FindVersion(JsonNode tree)
    {
        return tree is JsonObject file
            && file[SongFile.Format.Origin.VersionProperty] is JsonValue value
            && value.TryGetValue(out int version)
                ? version
                : 0;
    }

    /// <summary>A file that was saved before the editor had one of its stingers gets it.</summary>
    private static IReadOnlyDictionary<string, SongFileStinger> AddMissingStingers(
        IReadOnlyDictionary<string, SongFileStinger>? stingers)
    {
        Dictionary<string, SongFileStinger> all = new(stingers ?? new Dictionary<string, SongFileStinger>());

        foreach ((string name, SongFileStinger stinger) in BuiltInStingers.ByName)
        {
            all.TryAdd(name, stinger);
        }

        return all;
    }

    /// <summary>What the file leaves out follows from its style and its genre.</summary>
    private static RecordedInstruments ReadRecorded(SongFileProject file)
    {
        if (file.Instruments is not SongFileInstruments instruments)
        {
            return RecordedInstruments.Create(StyleSettings.Find(file.Style).IsSampled, file.Song.Genre);
        }

        RecordedInstruments usual = RecordedInstruments.Create(instruments.Sampled, file.Song.Genre);
        return new RecordedInstruments(
            instruments.Sampled,
            instruments.BassProgram,
            instruments.HarmonyProgram,
            instruments.MelodyProgram,
            instruments.PadProgram ?? usual.Pad,
            instruments.CounterProgram ?? usual.CounterMelody);
    }

    /// <summary>A saved arrangement that does not fit to the rest of the file is never used, so it is left out.</summary>
    private static SavedArrangement? ReadArrangement(SongFileSnapshot? snapshot, SongProject song, byte[] json, string displayName)
    {
        if (snapshot is null || snapshot.Fingerprint != Fingerprint.Create(song.Score, song.Mood, song.Remix))
        {
            return null;
        }

        ThrowIfAny(SongFileChecker.CheckSnapshot(snapshot, json, displayName));
        return new SavedArrangement(
            snapshot.ArrangerVersion,
            snapshot.Fingerprint,
            snapshot.TempoScale,
            snapshot.Cutoff,
            snapshot.Song is null ? null : SongFileCompleter.Complete(snapshot.Song));
    }

    private static void ThrowIfAny(IReadOnlyList<DataProblem> problems)
    {
        if (problems.Count > 0)
        {
            throw new ShvlchckException(MusicErrorCodes.MistakeInSong, problems);
        }
    }
}
