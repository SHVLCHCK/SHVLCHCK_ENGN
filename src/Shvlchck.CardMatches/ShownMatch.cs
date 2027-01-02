// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>
/// A match as a picture shows it: one event after the other, so that each of them can take its time. A match does everything that follows from a
/// choice at once, and this remembers how it was after each event.
/// </summary>
/// <remarks>
/// Draw everything from <see cref="View"/>, and ask a view of the <see cref="CardMatch"/> itself what the player can do. The match never waits, so
/// both can be at different moments. Call <see cref="ShowNext"/> whenever the next event should be seen, and <see cref="ShowAll"/> when the last
/// one was seen long enough, or when somebody does not want to wait. After that, the picture is exactly as the match is.<br/>
/// It keeps the memory of the events that were shown for the next ones, so it makes garbage only when more wait than ever before.<br/>
/// Dispose it when the match goes on without this picture. Otherwise it remembers every event for as long as the match lives.
/// </remarks>
public sealed class ShownMatch : IDisposable
{
    private readonly CardMatch match;
    private readonly CardMatch shown;
    private readonly MatchLog log;
    private readonly Queue<MatchState> waiting = new();
    private readonly Stack<MatchState> free = new();
    private long shownVersion;

    internal ShownMatch(CardMatch match, MatchLog log, int? side)
    {
        this.match = match;
        this.log = log;
        shown = match.CreateCopy(seed: 0);
        View = new MatchView(shown, side);
        ShowAll();
        log.Written += Remember;
    }

    /// <summary>Gets the match as it is shown now, for the side that looks. It has no events itself, so read them with <see cref="GetEvent"/>.</summary>
    public MatchView View { get; }

    /// <summary>Gets how many events there were in the match until now.</summary>
    public int EventCount => match.Events.Count;

    /// <summary>Gets how many of them were shown. This is also the number of the next one.</summary>
    public int ShownCount { get; private set; }

    /// <summary>Gets whether events wait to be shown. After <see cref="Dispose"/>, none does.</summary>
    public bool HasNext => waiting.Count > 0;

    /// <summary>Gets whether the picture is exactly as the match is now.</summary>
    public bool IsUpToDate => !HasNext && shownVersion == match.Version;

    /// <summary>Gets something that happened, as the side that looks saw it. It can also be one that was not shown yet.</summary>
    /// <param name="number">The number of the event, from 0 to one below <see cref="EventCount"/>.</param>
    /// <returns>The event. It has no card when that was hidden from this side.</returns>
    public MatchEvent GetEvent(int number)
    {
        return match.Events[number].ShowTo(View.Side);
    }

    /// <summary>Shows the match as it was right after the next event.</summary>
    /// <returns>The event.</returns>
    /// <exception cref="InvalidOperationException">Thrown when nothing waits. Ask <see cref="HasNext"/> before.</exception>
    public MatchEvent ShowNext()
    {
        if (!HasNext)
        {
            throw new InvalidOperationException("Every event was shown. Ask HasNext before ShowNext.");
        }

        MatchState next = waiting.Dequeue();
        shown.Follow(next);
        free.Push(next);
        ShownCount++;
        return GetEvent(ShownCount - 1);
    }

    /// <summary>Shows the match as it is now. Events that still wait count as shown.</summary>
    public void ShowAll()
    {
        while (waiting.TryDequeue(out MatchState? state))
        {
            free.Push(state);
        }

        shown.Follow(match.State);
        ShownCount = EventCount;
        shownVersion = match.Version;
    }

    /// <summary>Stops remembering what happens in the match. <see cref="View"/> stays as it was shown last.</summary>
    public void Dispose()
    {
        log.Written -= Remember;
        waiting.Clear();
        free.Clear();
    }

    private void Remember()
    {
        MatchState state = free.Count > 0 ? free.Pop() : new MatchState(match.Catalog, match.Places, match.State.Table.Deck);
        state.Follow(match.State);
        waiting.Enqueue(state);
    }
}
