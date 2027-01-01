// 261230_code
// 261230_documentation
using System.IO.Compression;
using System.Text.Json.Nodes;
using SHVLCHCK.Soundtrack.Core;

namespace Shvlchck.ComposingReferences;

/// <summary>
/// Writes a complete project, and projects as older versions of the editor saved them with the checksum of what the editor makes of
/// each when it opens and saves it.
/// </summary>
internal static class FileReferences
{
    private const string OlderFilesName = "older.txt";

    public static void Write(string folder)
    {
        Project project = CreateProjectWithEverything();
        File.WriteAllText(Path.Combine(folder, "everything.json"), SavedText.Create(project));

        List<string> lines = [];

        foreach ((string name, JsonObject file) in MakeOlderFiles(project))
        {
            string path = Path.Combine(folder, name);

            if (name.EndsWith(".zip", StringComparison.Ordinal))
            {
                WriteZip(path, file);
            }
            else
            {
                File.WriteAllText(path, file.ToJsonString() + "\n");
            }

            lines.Add($"{name}\t{SavedText.GetChecksum(ProjectFile.Load(path))}");
        }

        SavedText.WriteLines(Path.Combine(folder, OlderFilesName), lines);
    }

    /// <summary>The song is short, to keep the file small. Every other value differs from what a new song has.</summary>
    private static Project CreateProjectWithEverything()
    {
        Project project = Project.FromSeed(66, "Rock", "Electronic");
        StingerDefinition ownStinger = Stingers.Defaults[StingerKind.Danger] with { Bars = 2, Alternates = [] };
        return project with
        {
            Song = Shorten(project.Song),
            Tempo = 155,
            Octave = -1,
            Mix = project.Mix with
            {
                Bass = project.Mix.Bass with { Volume = 1.35f, Pan = -0.2f, Eq = new Tone(1, -2.5f, 3, -4, 5) },
                Pad = project.Mix.Pad with { Mute = true, Reverb = 0.123456789f },
                Melody = project.Mix.Melody with { Solo = true },
                RoomSize = 0.9f,
                EchoBeats = 0.3f,
                EchoFeedback = 0.6f,
                Master = new Tone(High: -9),
            },
            SoundFont = @"D:\Sounds\My band's ""best"".sf2",
            Mood = new Mood(Energy: 0.6f, Tension: 0.8f, Brightness: -0.1f),
            Remix = Remix.Swing | Remix.Slower,
            Locks = new Locks().Toggle(Role.Bass).Toggle(SectionKind.B, 3).Toggle(SectionKind.Break, 0),
            Name = "Burg & Höhle",
            Description = "<b>Loud</b>\nand fast + 音楽 🦡",
            Author = "Someone",
            Version = "1.2",
            Notes = "Tab\there",
            Notices = "None",
            Website = "https://example.com/?a=1&b=2",
            States = [.. StateSettings.Defaults, new StateSettings("shop", 0.45f, 5000, [Role.Drums])],
            Layers = new LayerThresholds(Drums: 0.6f, Hysteresis: 0.1f),
            StingerDefinitions = Stingers.Defaults.ToDictionary(
                pair => pair.Key, pair => pair.Key == StingerKind.Danger ? ownStinger : pair.Value),
        };
    }

    private static Song Shorten(Song song)
    {
        foreach (SectionKind kind in Enum.GetValues<SectionKind>())
        {
            Section section = song[kind];
            song = song.With(kind, section with
            {
                Bars = 1,
                Chords = [section.Chords[0]],
                Tracks = [.. section.Tracks.Select(track => track with { Notes = [.. track.Notes.Where(note => note.Start < Music.TicksPerBar)] })],
            });
        }

        return song;
    }

    /// <summary>Each version of the editor saved less than the one after it.</summary>
    private static IEnumerable<(string Name, JsonObject File)> MakeOlderFiles(Project project)
    {
        string[] detailNames = ["name", "description", "author", "version", "notes", "notices", "website"];

        // A current file can leave out what has a replacement, for example when a person wrote it.
        yield return ("version5-short.json", Make(project, version: 5, values => Remove(
            values, ["soundFont", "mood", "remix", "locks", .. detailNames, "instruments", "snapshot", "states", "layers", "stingerDefinitions"])));

        // The own stinger must get no other versions, and the others must get the built-in ones.
        yield return ("version4.json", Make(project, version: 4, values =>
        {
            foreach ((_, JsonNode? stinger) in values["stingerDefinitions"]!.AsObject())
            {
                stinger!.AsObject().Remove("alternates");
            }

            values["stingerDefinitions"]!.AsObject().Remove("Failure");
            values["states"]!.AsArray().RemoveAt(4);
            values["laterRemoved"] = true;
            Remove(values["instruments"]!.AsObject(), ["pad", "counterMelody", "padProgram", "counterProgram"]);
            RemoveParts(values);
        }));

        yield return ("version3.json", Make(project, version: 3, values =>
        {
            Remove(values, ["instruments", "snapshot", "states", "layers", "stingerDefinitions"]);
            RemoveParts(values);
        }));

        // The first version was a zip file with one style and no mixer.
        yield return ("version1.zip", Make(Project.FromSeed(4) with { Song = Shorten(Project.FromSeed(4).Song) }, version: 1, values =>
        {
            Remove(
                values,
                ["style", "mix", "soundFont", "mood", "remix", "locks", .. detailNames, "instruments", "states", "layers", "stingerDefinitions"]);
            values["song"]!.AsObject().Remove("genre");
            RemoveParts(values);
        }));
    }

    private static JsonObject Make(Project project, int version, Action<JsonObject> change)
    {
        JsonObject file = JsonNode.Parse(SavedText.Create(project))!.AsObject();
        file["schemaVersion"] = version;
        change(file["project"]!.AsObject());
        return file;
    }

    /// <summary>Takes out the sections and parts that songs did not always have.</summary>
    private static void RemoveParts(JsonObject project)
    {
        JsonObject?[] songs = [project["song"]!.AsObject(), project["snapshot"]?["song"]?.AsObject()];
        Remove(project["mix"]?.AsObject() ?? [], ["pad", "counterMelody"]);

        foreach (JsonObject song in songs.OfType<JsonObject>())
        {
            Remove(song, ["c", "break"]);

            foreach (JsonArray tracks in song.Select(pair => pair.Value).OfType<JsonObject>().Select(section => section["tracks"]!.AsArray()))
            {
                tracks.RemoveAll(track => (string)track!["role"]! is "Pad" or "CounterMelody");
            }
        }
    }

    private static void Remove(JsonObject group, IEnumerable<string> names)
    {
        foreach (string name in names)
        {
            group.Remove(name);
        }
    }

    private static void WriteZip(string path, JsonObject file)
    {
        // The date is fixed, so that running the tool again gives the same file.
        DateTimeOffset date = new(2026, 12, 30, 0, 0, 0, TimeSpan.Zero);
        using ZipArchive zip = new(File.Create(path), ZipArchiveMode.Create);
        ZipArchiveEntry entry = zip.CreateEntry("project.json");
        entry.LastWriteTime = date;
        using StreamWriter writer = new(entry.Open());
        writer.Write(file.ToJsonString());
    }
}
