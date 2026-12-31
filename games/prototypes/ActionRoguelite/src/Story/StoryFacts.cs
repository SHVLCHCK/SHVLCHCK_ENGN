// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Village;

namespace Shvlchck.Games.ActionRoguelite.Story;

/// <summary>How the last night ended.</summary>
internal enum NightOutcome
{
    None,
    ClimbedUp,
    Beaten,
    Won,
}

/// <summary>
/// What has happened and what was said, for the conversations. A conversation sets <c>said-</c> facts, which stay for good, and
/// <c>tonight-</c> facts, which count only until the next night is over. The others are worked out from the last night and what stands.
/// </summary>
/// <param name="save">Where it is kept.</param>
/// <param name="village">What stands.</param>
internal sealed class StoryFacts(NightSave save, VillageState village)
{
    private const string Said = "said-";
    private const string Tonight = "tonight-";
    private const string Gossip = "gossip-";
    private const int GossipLines = 6;
    private const int ManyBricks = 100;

    /// <summary>The facts that the code says, which conversations may ask for beside the ones of the buildings.</summary>
    public static IEnumerable<string> Computed =>
    [
        "after-rope", "after-beaten", "after-won", "found-lost", "many-bricks",
        .. Enumerable.Range(1, GossipLines).Select(number => $"{Gossip}{number}"),
    ];

    public bool Has(string fact)
    {
        if (fact.StartsWith(Said, StringComparison.Ordinal))
        {
            return save.HasStory(fact);
        }

        if (fact.StartsWith(Tonight, StringComparison.Ordinal))
        {
            return save.HasStory($"{fact}-{save.Nights}");
        }

        if (fact.StartsWith(Gossip, StringComparison.Ordinal))
        {
            return save.Nights > 0 && fact == $"{Gossip}{((save.Nights - 1) % GossipLines) + 1}";
        }

        return fact switch
        {
            "after-rope" => save.LastOutcome == NightOutcome.ClimbedUp,
            "after-beaten" => save.LastOutcome == NightOutcome.Beaten,
            "after-won" => save.LastOutcome == NightOutcome.Won,
            "found-lost" => save.HasFoundLost,
            "many-bricks" => save.KeptBricks >= ManyBricks,
            _ => village.HasFact(fact),
        };
    }

    public void Add(string fact)
    {
        if (fact.StartsWith(Said, StringComparison.Ordinal))
        {
            save.AddStory(fact);
        }
        else if (fact.StartsWith(Tonight, StringComparison.Ordinal))
        {
            save.AddStory($"{fact}-{save.Nights}");
        }
    }
}
