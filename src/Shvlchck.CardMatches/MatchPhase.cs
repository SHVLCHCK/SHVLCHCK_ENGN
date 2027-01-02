// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>What a match waits for.</summary>
public enum MatchPhase
{
    /// <summary>Both sides look at their first hand, one after the other, and keep it or put it back.</summary>
    FirstHand,

    /// <summary>The side whose turn it is plays cards, attacks or ends the turn.</summary>
    Turn,

    /// <summary>The side that is attacked can play reactions. A match waits for that only when one can be played.</summary>
    Reaction,

    /// <summary>The side that is attacked says who blocks. A match waits for that only when somebody can block.</summary>
    Block,

    /// <summary>The match is over.</summary>
    Over,
}

/// <summary>Why a match is over.</summary>
public enum MatchEnd
{
    /// <summary>It is not over.</summary>
    None,

    /// <summary>Somebody has no life left. When it is both at once, it is a draw.</summary>
    NoLife,

    /// <summary>Somebody had to draw a card from an empty deck.</summary>
    EmptyDeck,

    /// <summary>The last turn is over. Whoever has more life has won, and the same life is a draw.</summary>
    LastTurn,
}
