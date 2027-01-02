// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardMatchViews;

/// <summary>Finds the shards that were used or became ready. The match does not write that down, so this compares all of them.</summary>
internal sealed class ShardWatch(ShownMatch shown)
{
    private readonly List<bool>[] spent = [[], []];

    /// <summary>Takes the shards as they are now.</summary>
    public void Remember()
    {
        for (int side = 0; side < spent.Length; side++)
        {
            spent[side].Clear();
            int count = Count(side);

            for (int index = 0; index < count; index++)
            {
                spent[side].Add(shown.View.GetShard(side, index).IsSpent);
            }
        }
    }

    /// <summary>Shows an effect at every shard that changed, one after the other.</summary>
    /// <param name="effects">Which effect belongs to what.</param>
    /// <param name="queue">Where the effects wait.</param>
    /// <param name="delay">How long each one waits after the one before, in seconds.</param>
    public void ShowChanges(MatchEffects effects, MatchEffectQueue queue, float delay)
    {
        for (int side = 0; side < spent.Length; side++)
        {
            int count = Math.Min(spent[side].Count, Count(side));
            int changed = 0;

            for (int index = 0; index < count; index++)
            {
                MatchShard shard = shown.View.GetShard(side, index);

                if (shard.IsSpent != spent[side][index])
                {
                    MatchEvent change = new() { Kind = MatchEventKind.ExtraShardsAdded, Side = side, Group = shard.Group };
                    queue.Add(shard.IsSpent ? effects.ShardSpent : effects.ShardReady, change, index, changed * delay);
                    changed++;
                }
            }
        }

        Remember();
    }

    private int Count(int side)
    {
        return shown.View.Cards.Count(shown.View.Places.GetShards(side));
    }
}
