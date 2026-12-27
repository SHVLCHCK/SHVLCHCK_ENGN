// 261226_code
// 261226_documentation
namespace Shvlchck.Games.DeepSett.Traveling;

/// <summary>
/// Notices when somebody goes into an exit. Whoever already stands in one has to step out of it first, so nobody is sent back at once.
/// </summary>
/// <param name="exits">The ways out of the area, by the marks of their tiles.</param>
/// <param name="markAtStart">The mark of the tile where somebody stands at first, or null.</param>
internal sealed class ExitWatcher(IReadOnlyDictionary<string, AreaExit> exits, string? markAtStart)
{
    private string? lastMark = markAtStart;

    /// <summary>Follows one step.</summary>
    /// <param name="mark">The mark of the tile where somebody stands now, or null.</param>
    /// <returns>The exit that they went into in this step, or null.</returns>
    public AreaExit? Step(string? mark)
    {
        bool isNew = mark != lastMark;
        lastMark = mark;
        return isNew && mark is not null ? exits.GetValueOrDefault(mark) : null;
    }
}
