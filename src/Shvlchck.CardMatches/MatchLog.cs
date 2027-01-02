// 270102_code
// 270102_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>Everything that happened in a match, and all choices. A copy for trying things out has none of it, so that it makes no garbage.</summary>
internal sealed class MatchLog
{
    public List<WrittenEvent> Events { get; } = [];

    public List<MatchChoice> Choices { get; } = [];

    /// <summary>Called after each event, while the match is as it was at that moment.</summary>
    public event Action? Written;

    public void Add(in MatchEvent happened, CardSight sight)
    {
        Events.Add(new WrittenEvent(happened, sight));
        Written?.Invoke();
    }
}
