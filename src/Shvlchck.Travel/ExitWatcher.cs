// 261226_code
// 261226_documentation
namespace Shvlchck.Travel;

/// <summary>
/// Notices when somebody goes into an exit. Whoever already stands in one has to step out of it first, so nobody is sent back at once.
/// </summary>
/// <remarks>Create another one whenever somebody arrives in an area or is put somewhere else.</remarks>
public sealed class ExitWatcher
{
    private readonly IReadOnlyDictionary<string, AreaExit> exits;
    private string? lastMark;

    /// <summary>Creates a watcher for one area.</summary>
    /// <param name="exits">The ways out of the area, by the marks of their tiles.</param>
    /// <param name="markAtStart">The mark of the tile where somebody stands at first, or null when it has none.</param>
    public ExitWatcher(IReadOnlyDictionary<string, AreaExit> exits, string? markAtStart)
    {
        ArgumentNullException.ThrowIfNull(exits);
        this.exits = exits;
        lastMark = markAtStart;
    }

    /// <summary>Follows one step.</summary>
    /// <param name="mark">The mark of the tile where somebody stands now, or null when it has none.</param>
    /// <returns>The exit that they went into in this step, or null.</returns>
    public AreaExit? Step(string? mark)
    {
        bool isNew = mark != lastMark;
        lastMark = mark;
        return isNew && mark is not null ? exits.GetValueOrDefault(mark) : null;
    }
}
