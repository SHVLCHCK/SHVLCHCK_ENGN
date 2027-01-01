// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Music.Settings;

namespace Shvlchck.Composing;

/// <summary>A song to start from, for a kind of place or moment in a game.</summary>
/// <param name="Name">What it is for, such as "Boss fight".</param>
/// <param name="Genre">The name of the genre that it is composed for.</param>
/// <param name="Style">The name of the style that gives it its sound.</param>
/// <param name="Seed">The number that the song follows from.</param>
/// <param name="Mood">How it feels.</param>
/// <param name="Remix">Which variants of the song are used.</param>
internal sealed record SongTemplate(
    string Name, string Genre, string Style, ulong Seed, Mood Mood = default, Remix Remix = Remix.None)
{
    private static readonly Lazy<IReadOnlyList<SongTemplate>> Templates =
        new(() => EmbeddedJson.Read("Templates", ComposingJson.Default.IReadOnlyListSongTemplate));

    public static IReadOnlyList<SongTemplate> All => Templates.Value;

    /// <exception cref="ShvlchckException">Thrown when there is no such template. The message lists all of them.</exception>
    public static SongTemplate Find(string name)
    {
        return All.FirstOrDefault(template => template.Name == name)
            ?? throw UnknownName.CreateError("template", name, All.Select(template => template.Name));
    }
}
