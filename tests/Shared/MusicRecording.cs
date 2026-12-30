// 261230_code
// 261230_documentation
using System.Globalization;
using Shvlchck.Music;
using Xunit;

namespace Shvlchck.Tests.Shared;

/// <summary>Writes down in which step a game changes its music, and compares that with a list in the repository.</summary>
/// <remarks>
/// The lists were made before the games got their music from the engine. They show that nobody hears a difference. Each line has the step,
/// the song, its state, its short tune, its section and its volume. What waits for the next beat or bar comes after an arrow.
/// </remarks>
/// <param name="look">Gives the song that plays now, and how loud the game wants it.</param>
internal sealed class MusicRecording(Func<(SongPlayer? Player, float Volume)> look)
{
    private readonly List<string> lines = [];
    private string last = "";

    /// <summary>Looks at the music. Call it after every step of the game.</summary>
    /// <param name="step">The number of the step.</param>
    public void Listen(long step)
    {
        (SongPlayer? player, float volume) = look();
        string now = player is null ? "nothing" : Describe(player, volume);

        if (now != last)
        {
            last = now;
            lines.Add($"{step}: {now}");
        }
    }

    /// <summary>Fails when the list is another one than in the repository, and saves the new one in <c>artifacts/music-lists</c>.</summary>
    /// <param name="project">The folder of the tests, such as <c>Shvlchck.DeepSett.Tests</c>.</param>
    /// <param name="name">The name of the list, without an ending.</param>
    public void AssertIsAsSaved(string project, string name)
    {
        string repository = SavedSchema.FindRepository();
        string savedPath = Path.Combine(repository, "tests", project, "MusicLists", name + ".txt");
        string newPath = Path.Combine(repository, "artifacts", "music-lists", project, name + ".txt");
        Directory.CreateDirectory(Path.GetDirectoryName(newPath)!);
        File.WriteAllText(newPath, string.Join('\n', lines) + "\n");

        Assert.True(File.Exists(savedPath), $"There is no list yet. If {newPath} is right, copy it to {savedPath}.");
        Assert.Equal(File.ReadAllLines(savedPath), lines);
    }

    private static string Describe(SongPlayer player, float volume)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{player.Name}, {Join(player.State, player.NextState)}, tune {Join(player.Stinger, player.NextStinger)}, "
                + $"{Join(player.Position.Section, player.NextSection)}, volume {volume}{(player.HasEnded ? ", over" : "")}");
    }

    private static string Join(object? now, object? next)
    {
        return next is null ? $"{now ?? "none"}" : $"{now ?? "none"} -> {next}";
    }
}
