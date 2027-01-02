// 261230_code
// 261230_documentation
using Shvlchck.Music;
using Shvlchck.Music.Files;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing;

/// <summary>The stingers that every new song gets. A song keeps its own copy, so changing these changes no song that exists.</summary>
internal static class BuiltInStingers
{
    private static readonly Lazy<IReadOnlyDictionary<string, SongFileStinger>> Stingers = new(() =>
        Enum.GetNames<SongStinger>().ToDictionary(
            name => name, name => EmbeddedJson.Read($"Stingers.{name}", SongFileJson.Default.SongFileStinger)));

    /// <summary>The versions of each stinger, by its name. This is how project files have them.</summary>
    public static IReadOnlyDictionary<string, SongFileStinger> ByName => Stingers.Value;

    /// <summary>The versions of each stinger, with its main one first.</summary>
    public static IReadOnlyDictionary<SongStinger, IReadOnlyList<StingerVersion>> All { get; } =
        ByName.ToDictionary(pair => Enum.Parse<SongStinger>(pair.Key), pair => ListVersions(pair.Value));

    private static IReadOnlyList<StingerVersion> ListVersions(SongFileStinger stinger)
    {
        return [GetMainVersion(stinger), .. stinger.Alternates];
    }

    /// <summary>Whether a stinger from a file has the same tune as the built-in one with this name.</summary>
    public static bool IsBuiltIn(string name, StingerVersion version)
    {
        return ByName.TryGetValue(name, out SongFileStinger? stinger)
            && version.Bars == stinger.Bars
            && version.Notes.SequenceEqual(stinger.Notes)
            && version.Drums.SequenceEqual(stinger.Drums);
    }

    private static StingerVersion GetMainVersion(SongFileStinger stinger)
    {
        return new StingerVersion(stinger.Bars, stinger.Notes, stinger.Drums);
    }
}
