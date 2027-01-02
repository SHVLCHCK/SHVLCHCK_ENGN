// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>A moment in a match at which the powers of cards can begin.</summary>
internal enum MatchMoment
{
    /// <summary>The card came onto the table.</summary>
    Entered,

    /// <summary>The card was played and is used up. It lies in the graveyard already.</summary>
    Used,

    /// <summary>The card attacks. All attackers are named before the first one has its moment.</summary>
    Attacks,

    /// <summary>The card blocks. All blockers are named before the first one has its moment.</summary>
    Blocks,

    /// <summary>The card took damage, and may be destroyed soon.</summary>
    Damaged,

    /// <summary>The card dealt damage to the other player in a fight.</summary>
    HitPlayer,

    /// <summary>The card is destroyed or sacrificed. It is still on the table, and leaves it right after.</summary>
    Leaves,

    /// <summary>The side put a shard down.</summary>
    ShardPut,

    /// <summary>The turn of the side has begun, and it has drawn.</summary>
    TurnBegan,

    /// <summary>The turn of the side is about to end.</summary>
    TurnEnds,
}

/// <summary>A power that waits for its turn.</summary>
/// <param name="Power">Which power it is, as a number that only <see cref="IMatchPowers"/> understands.</param>
/// <param name="Card">The card that has the power.</param>
/// <param name="CardSerial">The serial number of that card, because a token that is gone can have left its number to another one.</param>
/// <param name="Side">The side that the card was on when the power began. It may be on another side now.</param>
/// <param name="Subject">The card that set it off, or <see cref="MatchState.NoCard"/>.</param>
/// <param name="SubjectSerial">The serial number of that card.</param>
internal readonly record struct WaitingPower(int Power, int Card, int CardSerial, int Side, int Subject, int SubjectSerial);

/// <summary>What cards do beyond fighting. This is the one place at which powers come into a match.</summary>
internal interface IMatchPowers
{
    /// <summary>Says that something happened. Powers that it begins go into the queue, and change nothing yet.</summary>
    /// <param name="table">The match.</param>
    /// <param name="moment">What happened.</param>
    /// <param name="card">The card that it is about, or <see cref="MatchState.NoCard"/>.</param>
    /// <param name="side">The side that it is about.</param>
    void Notice(MatchTable table, MatchMoment moment, int card, int side);

    /// <summary>Does what a power says, when its turn in the queue has come.</summary>
    /// <param name="table">The match.</param>
    /// <param name="power">The power.</param>
    void Resolve(MatchTable table, in WaitingPower power);
}

/// <summary>Cards without powers.</summary>
internal sealed class NoPowers : IMatchPowers
{
    public void Notice(MatchTable table, MatchMoment moment, int card, int side)
    {
    }

    public void Resolve(MatchTable table, in WaitingPower power)
    {
    }
}
