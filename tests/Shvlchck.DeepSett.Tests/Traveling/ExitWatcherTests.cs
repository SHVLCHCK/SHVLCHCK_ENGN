// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Traveling;

namespace Shvlchck.DeepSett.Tests.Traveling;

public sealed class ExitWatcherTests
{
    private static readonly AreaExit Exit = new() { LeadsTo = "areas/second.json", Place = "arrival" };
    private static readonly Dictionary<string, AreaExit> Exits = new() { ["way-out"] = Exit };

    [Fact]
    public void OnlyGoingIntoAnExitCounts()
    {
        ExitWatcher watcher = new(Exits, markAtStart: null);

        Assert.Equal([null, null, Exit, null, null, Exit], Follow(watcher, null, "path", "way-out", "way-out", null, "way-out"));
    }

    [Fact]
    public void WhoBeginsInAnExitHasToStepOutFirst()
    {
        ExitWatcher watcher = new(Exits, markAtStart: "way-out");

        Assert.Equal([null, null, Exit], Follow(watcher, "way-out", "path", "way-out"));
    }

    private static IEnumerable<AreaExit?> Follow(ExitWatcher watcher, params string?[] marks)
    {
        return marks.Select(watcher.Step);
    }
}
