// 261230_code
// 261230_documentation
using SHVLCHCK.Soundtrack.Core;

namespace Shvlchck.ComposingReferences;

/// <summary>Writes a checksum of the saved file for many songs of every genre, and for each template.</summary>
internal static class SongReferences
{
    private const ulong SeedCount = 40;

    /// <summary>The largest seeds have a digit more than some programs can keep.</summary>
    private static readonly ulong[] LargeSeeds = [int.MaxValue, 9007199254740993, ulong.MaxValue];

    public static void Write(string folder)
    {
        SavedText.WriteLines(Path.Combine(folder, "songs.txt"), DescribeSongs());
        SavedText.WriteLines(Path.Combine(folder, "templates.txt"), Catalog.Presets.Select(Describe));
    }

    /// <summary>The style decides nothing about the notes, so the styles take turns.</summary>
    private static IEnumerable<string> DescribeSongs()
    {
        int index = 0;

        foreach (string genre in Catalog.Genres.Select(genre => genre.Name))
        {
            for (ulong place = 0; place < SeedCount + (ulong)LargeSeeds.Length; place++)
            {
                ulong seed = place < SeedCount ? place : LargeSeeds[place - SeedCount];
                string style = Catalog.Styles[index++ % Catalog.Styles.Count].Name;
                yield return $"{seed}\t{genre}\t{style}\t{SavedText.GetChecksum(Project.FromSeed(seed, genre, style))}";
            }
        }
    }

    private static string Describe(Preset preset)
    {
        Project project = Project.FromSeed(preset.Seed, preset.Genre, preset.Style) with { Mood = preset.Mood, Remix = preset.Remix };
        return $"{preset.Name}\t{SavedText.GetChecksum(project)}";
    }
}
