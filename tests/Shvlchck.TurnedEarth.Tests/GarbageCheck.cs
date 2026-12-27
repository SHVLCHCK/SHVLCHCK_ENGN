// 261227_code
// 261227_documentation
namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Finds out whether code makes garbage.</summary>
internal static class GarbageCheck
{
    private const int Attempts = 5;

    /// <summary>Fails when code makes garbage each time that it runs.</summary>
    /// <remarks>
    /// The runtime sometimes counts a few kilobytes that nobody made, when many tests run at once. So one run without garbage is
    /// enough: code that makes some does it in every run.
    /// </remarks>
    public static void AssertMakesNone(Action action)
    {
        // The first run fills lists and arrays that are used again.
        action();
        long least = long.MaxValue;

        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            action();
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);
    }
}
