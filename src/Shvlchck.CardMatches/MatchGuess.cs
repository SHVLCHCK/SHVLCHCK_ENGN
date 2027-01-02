// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Deals the cards that a side does not see anew, so that they could lie like this as far as the side knows.</summary>
internal sealed class MatchGuess(MatchState state)
{
    private readonly int[] hidden = new int[state.Cards.Length];
    private readonly int[] printed = new int[state.Cards.Length];
    private readonly string?[] shardGroups = new string?[state.Cards.Length];

    /// <summary>
    /// For each player, all of their cards that the side does not see change places at random. A shard gets a card of its group, which everybody
    /// sees. How they really lie changes nothing about the guess.
    /// </summary>
    public void Deal(int side, RandomNumbers random)
    {
        for (int home = 0; home < MatchPlaces.SideCount; home++)
        {
            int count = CollectHidden(home, side);
            RememberShardGroups(home);
            ForgetNumbers(count);

            if (home != side)
            {
                count = DealShards(home, count, random);
            }

            DealPlace(state.Places.GetHand(home), side, ref count, random);
            DealPlace(state.Places.GetDeck(home), side, ref count, random);
        }
    }

    /// <summary>Collects them in the order of their numbers, which says nothing about where they are.</summary>
    private int CollectHidden(int home, int side)
    {
        int count = 0;

        for (int card = 0; card < state.Cards.Length; card++)
        {
            if (state.Cards[card].Home == home && !state.Table.CanSee(card, side))
            {
                hidden[count++] = card;
            }
        }

        return count;
    }

    /// <summary>Everybody sees the group of a shard, so it has to stay when its card becomes another one.</summary>
    private void RememberShardGroups(int home)
    {
        ReadOnlySpan<int> shards = state.Table.GetCards(state.Places.GetShards(home));

        for (int index = 0; index < shards.Length; index++)
        {
            shardGroups[index] = state.GetPrinted(shards[index]).Group;
        }
    }

    /// <summary>
    /// Gives what is printed on the hidden cards to their numbers anew, in the order of the catalog. The numbers follow the list of the deck. In a
    /// deck that was not shuffled, they would say which card comes next.
    /// </summary>
    private void ForgetNumbers(int count)
    {
        for (int index = 0; index < count; index++)
        {
            printed[index] = state.Cards[hidden[index]].Printed;
        }

        printed.AsSpan(0, count).Sort();

        for (int index = 0; index < count; index++)
        {
            state.Cards[hidden[index]].Printed = printed[index];
        }
    }

    private int DealShards(int home, int count, RandomNumbers random)
    {
        int place = state.Places.GetShards(home);

        for (int index = 0; index < state.Table.Count(place); index++)
        {
            int shard = state.Table.GetCards(place)[index];
            string? group = shardGroups[index];
            int fitting = 0;

            for (int candidate = 0; candidate < count; candidate++)
            {
                fitting += state.GetPrinted(hidden[candidate]).Group == group ? 1 : 0;
            }

            int chosen = random.NextInteger(0, fitting - 1);

            for (int candidate = 0; candidate < count; candidate++)
            {
                if (state.GetPrinted(hidden[candidate]).Group == group && chosen-- == 0)
                {
                    Put(hidden[candidate], shard);
                    TakeOut(candidate, ref count);
                    break;
                }
            }
        }

        return count;
    }

    private void DealPlace(int place, int side, ref int count, RandomNumbers random)
    {
        for (int index = 0; index < state.Table.Count(place); index++)
        {
            int card = state.Table.GetCards(place)[index];

            if (!state.Table.CanSee(card, side))
            {
                int chosen = random.NextInteger(0, count - 1);
                Put(hidden[chosen], card);
                TakeOut(chosen, ref count);
            }
        }
    }

    /// <summary>Lets a card lie where another one lies now. Whether a shard is spent is seen by everybody, so it stays with the spot.</summary>
    private void Put(int card, int spot)
    {
        state.Table.Exchange(card, spot);
        (state.Cards[card].Marks, state.Cards[spot].Marks) = (state.Cards[spot].Marks, state.Cards[card].Marks);
    }

    /// <summary>The others keep their order, or else the guess would depend on more than the numbers.</summary>
    private void TakeOut(int index, ref int count)
    {
        count--;
        Array.Copy(hidden, index + 1, hidden, index, count - index);
    }
}
