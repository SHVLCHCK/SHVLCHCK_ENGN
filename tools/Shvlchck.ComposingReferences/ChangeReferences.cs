// 261230_code
// 261230_documentation
using System.Globalization;
using SHVLCHCK.Soundtrack.Core;

namespace Shvlchck.ComposingReferences;

/// <summary>Changes songs with the editor's own actions, one after the other, and writes a checksum of the file after each.</summary>
/// <remarks>
/// The tests read the changes from the file and make the same ones. A line has the name of the change, what it is made with, and the
/// checksum. "Start" begins again with the song that the editor opens with.
/// </remarks>
internal static class ChangeReferences
{
    private const int RowCount = 12;
    private const int ChangesPerRow = 24;

    private static readonly string[] Kinds =
        ["Compose", "Genre", "Style", "Template", "Mood", "Remix", "LockPart", "LockBar", "LockBar", "Vary", "Vary", "Keep", "Note", "Note", "Note"];

    public static void Write(string folder)
    {
        SavedText.WriteLines(Path.Combine(folder, "changes.txt"), Enumerable.Range(0, RowCount).SelectMany(MakeRow));
    }

    private static IEnumerable<string> MakeRow(int row)
    {
        Random random = new(row);
        EditorActions editor = new();
        yield return $"Start\t\t{SavedText.GetChecksum(editor.Project)}";

        for (int index = 0; index < ChangesPerRow; index++)
        {
            string kind = Pick(random, Kinds);
            string values = Change(editor, kind, random);
            yield return $"{kind}\t{values}\t{SavedText.GetChecksum(editor.Project)}";
        }
    }

    /// <returns>What the change was made with, with commas between the values.</returns>
    private static string Change(EditorActions editor, string kind, Random random)
    {
        switch (kind)
        {
            case "Compose":
                return DoWith(editor, "Generate", (ulong)random.NextInt64());

            case "Genre":
                return DoWith(editor, "SetGenre", Pick(random, Catalog.Genres).Name);

            case "Style":
                return DoWith(editor, "SetStyle", Pick(random, Catalog.Styles).Name);

            case "Template":
                Preset preset = Pick(random, Catalog.Presets);
                editor.Do("UsePreset", preset);
                return preset.Name;

            case "Mood":
                Mood mood = new(PickMood(random), PickMood(random), PickMood(random));
                editor.Do("SetMood", mood);
                return Join(mood.Energy, mood.Tension, mood.Brightness);

            case "Remix":
                return DoWith(editor, "ToggleRemix", Pick(random, Enum.GetValues<Remix>()[1..]));

            case "LockPart":
                return DoWith(editor, "ToggleLock", Pick(random, Enum.GetValues<Role>()));

            case "LockBar":
                return DoWith(editor, "ToggleLock", Pick(random, Enum.GetValues<SectionKind>()), random.Next(12));

            case "Vary":
                return DoWith(editor, "Vary", (ulong)random.NextInt64());

            case "Keep":
                return DoWith(editor, "KeepArrangement");

            default:
                return ToggleNote(editor, random);
        }
    }

    /// <summary>Half of the time, a note that is there is removed.</summary>
    private static string ToggleNote(EditorActions editor, Random random)
    {
        SectionKind section = Pick(random, Enum.GetValues<SectionKind>());
        Role part = Pick(random, Enum.GetValues<Role>());
        IReadOnlyList<Note> notes = editor.Project.Song[section][part].Notes;
        int tick = random.Next(Music.TicksPerBar * 9);
        int pitch = random.Next(30, 100);

        if (notes.Count > 0 && random.Next(2) == 0)
        {
            Note note = Pick(random, notes);
            (tick, pitch) = (note.Start + random.Next(Music.TicksPerStep), note.Pitch);
        }

        return DoWith(editor, "ToggleNote", section, part, tick, pitch);
    }

    private static string DoWith(EditorActions editor, string action, params object[] values)
    {
        editor.Do(action, values);
        return Join(values);
    }

    private static string Join(params object[] values)
    {
        return string.Join(',', values.Select(value => Convert.ToString(value, CultureInfo.InvariantCulture)));
    }

    /// <summary>A third of the values is exactly 0, because that changes nothing at all.</summary>
    private static float PickMood(Random random)
    {
        return random.Next(3) == 0 ? 0 : (random.Next(201) - 100) / 100f;
    }

    private static T Pick<T>(Random random, IReadOnlyList<T> items)
    {
        return items[random.Next(items.Count)];
    }
}
