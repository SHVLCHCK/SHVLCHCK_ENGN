// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Commanding;

/// <summary>What choosing a tile would do.</summary>
internal enum OfferKind
{
    /// <summary>Nothing. When somebody is chosen, they are not chosen any more.</summary>
    Nothing,

    /// <summary>Chooses somebody.</summary>
    Choose,

    /// <summary>The chosen one goes there.</summary>
    Go,

    /// <summary>The chosen one strikes somebody, after going to a better place when that is needed.</summary>
    Strike,

    /// <summary>The turn ends, although somebody could still do something. No tile offers this, only its button.</summary>
    EndTurn,
}

/// <summary>What the player can do with one press, and exactly what will happen then.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Piece">Who is chosen, goes or strikes.</param>
/// <param name="Place">Where they go, or where they strike from.</param>
/// <param name="Steps">How many steps the way takes. It is 0 when they do not go.</param>
/// <param name="Target">Who is struck.</param>
/// <param name="Blow">What the blow does.</param>
internal readonly record struct Offer(OfferKind Kind, int Piece, GridPlace Place, int Steps, int Target, BlowResult Blow)
{
    public static Offer Nothing { get; } = new(OfferKind.Nothing, Battle.Nobody, default, 0, Battle.Nobody, default);

    public static Offer EndTurn { get; } = Nothing with { Kind = OfferKind.EndTurn };
}
