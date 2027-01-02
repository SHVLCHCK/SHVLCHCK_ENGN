// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents;

/// <summary>
/// A computer player for any game with <see cref="CardMatch"/>. It gives every choice points and takes the best one. It does not think ahead, so
/// it needs no time, and always chooses the same in the same situation.
/// </summary>
/// <remarks>
/// <para>
/// It cannot cheat. All that it gets is the <see cref="MatchView"/> of its side, and this library can use only what is public there. So the
/// compiler makes sure of it, and no care is needed when something is added here.
/// </para>
/// <para>What it likes is in a <see cref="CardOpponentFile"/>. So a game can have several opponents, each with a file of its own.</para>
/// </remarks>
public sealed class CardOpponent
{
    private readonly CardCatalog catalog;
    private readonly FirstHandPlanner firstHand;
    private readonly ShardPlanner shards;
    private readonly PlayPlanner plays;
    private readonly AttackPlanner attacks;
    private readonly BlockPlanner blocks;
    private readonly ReactionPlanner reactions;

    /// <summary>Makes an opponent for the cards of a game.</summary>
    /// <param name="catalog">The cards and the rules.</param>
    /// <param name="file">What it likes, or null for the usual.</param>
    /// <param name="getLabel">
    /// Gives the label of a card for <see cref="ShardCardNumbers.Labels"/>, such as how rare it is, or null when it has none. It is asked once for
    /// each card, and only when the file has labels.
    /// </param>
    /// <exception cref="ShvlchckException">Thrown when the file has a label that no card has.</exception>
    /// <exception cref="ArgumentException">Thrown when the file has labels, but <paramref name="getLabel"/> is missing.</exception>
    public CardOpponent(CardCatalog catalog, CardOpponentFile? file = null, Func<PrintedCard, string?>? getLabel = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        this.catalog = catalog;
        CardOpponentFile numbers = file ?? new CardOpponentFile();
        AbilityJudge abilities = new(numbers.Effects);
        firstHand = new FirstHandPlanner(numbers.FirstHand);
        shards = new ShardPlanner(numbers.Shards, CardLabels.Read(catalog, numbers.Shards?.Cards?.Labels, getLabel));
        plays = new PlayPlanner(numbers.Plays, abilities);
        attacks = new AttackPlanner(numbers.Fights);
        blocks = new BlockPlanner(numbers.Fights);
        reactions = new ReactionPlanner(numbers.Reactions, abilities);
    }

    /// <summary>Chooses what to do next. Let the match do it, and ask again until it waits for the other side.</summary>
    /// <param name="view">What its side sees.</param>
    /// <returns>The choice. The match always allows it.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the match does not wait for the side of the view.</exception>
    /// <exception cref="ArgumentException">Thrown when the match has other cards than this opponent.</exception>
    public MatchChoice Choose(MatchView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        if (!view.IsChoosing)
        {
            throw new InvalidOperationException("The match does not wait for the side of this view. Ask IsChoosing first.");
        }

        if (view.Catalog != catalog)
        {
            throw new ArgumentException("The match has other cards than this opponent. Make the opponent with the catalog of the match.", nameof(view));
        }

        OwnSight sight = new(view);
        return view.Phase switch
        {
            MatchPhase.FirstHand => firstHand.Choose(sight),
            MatchPhase.Turn => shards.Choose(sight) ?? plays.Choose(sight) ?? attacks.Choose(sight) ?? MatchChoice.EndTurn(),
            MatchPhase.Reaction => reactions.Choose(sight),
            MatchPhase.Block => blocks.Choose(sight),
            _ => throw new InvalidOperationException($"There is nothing to choose in {view.Phase}."),
        };
    }
}
