// 261230_code
// 261230_documentation
namespace Shvlchck.Composing.Writing;

/// <summary>The chords of the three sections that repeat, with one for each bar.</summary>
internal sealed record SongChords(IReadOnlyList<int> A, IReadOnlyList<int> B, IReadOnlyList<int> C)
{
    /// <summary>
    /// Each section gets other chords, so that it sounds like a new part. When a genre has only two for a scale, C gets the
    /// two halves of A the other way round.
    /// </summary>
    /// <param name="random">The random numbers of the song's setup.</param>
    /// <param name="progressions">What the genre has for the scale. Each entry has two halves of four bars.</param>
    public static SongChords Pick(RandomStream random, int[][][] progressions)
    {
        int a = random.Next(progressions.Length);
        int b = (a + 1 + random.Next(progressions.Length - 1)) % progressions.Length;
        int[] unused = [.. Enumerable.Range(0, progressions.Length).Where(index => index != a && index != b)];
        int[][] c = unused.Length > 0
            ? progressions[random.Pick(unused)]
            : [progressions[a][1], progressions[a][0]];
        return new SongChords(Join(progressions[a]), Join(progressions[b]), Join(c));
    }

    private static int[] Join(int[][] halves)
    {
        return [.. halves[0], .. halves[1]];
    }
}
