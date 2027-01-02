// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.Graphics;

namespace Shvlchck.CardMatchViews;

/// <summary>What only the game knows about its table: where things without a card are, and what its cards look like.</summary>
/// <remarks>All places are on a lying table, as in <see cref="CardViews.CardSpread"/>: X goes to the right, Y up, and Z toward the player.</remarks>
public interface IMatchTable
{
    /// <summary>Finds where the life of a player is shown.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <returns>The place.</returns>
    Vector3 FindPlayer(int side);

    /// <summary>Finds a shard.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <param name="index">Which one, from 0.</param>
    /// <returns>The place.</returns>
    Vector3 FindShard(int side, int index);

    /// <summary>Finds the middle of a deck, a hand or a graveyard.</summary>
    /// <param name="place">The number of the place, from <see cref="MatchPlaces"/>.</param>
    /// <returns>The place.</returns>
    Vector3 FindPile(int place);

    /// <summary>Finds the middle of the table, where a card that is used up does its work.</summary>
    /// <returns>The place.</returns>
    Vector3 FindMiddle();

    /// <summary>Says which grade a card has, such as how rare it is.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The name of the grade as in the file with the faces, or null when the game has none.</returns>
    string? GetGrade(PrintedCard card);

    /// <summary>Draws a card with its front up, for an effect that acts on the whole card. The camera looks at it already.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="card">The card as it was at that moment.</param>
    /// <param name="pose">Where it is on the lying table. Draw it standing up, as the whole table.</param>
    void DrawCard(Frame frame, MatchCard card, Pose pose);
}
