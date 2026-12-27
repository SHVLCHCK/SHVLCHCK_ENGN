// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Opponent;

/// <summary>How important each question about a situation is for one kind of piece. Only the relations between the numbers count.</summary>
/// <param name="Standing">What it is worth that somebody of this kind is not out.</param>
/// <param name="Heart">What each of their hearts is worth.</param>
/// <param name="MissedTurn">What it costs when they miss a turn. When they only cannot go, it costs half as much.</param>
/// <param name="CautionPercent">
/// How much of what they can lose in the next turn counts, in percent. Somebody who dares a lot has a small number.
/// </param>
/// <param name="StepToGoal">What each step costs that they are too far away from somebody to strike them.</param>
/// <param name="FriendNear">What it is worth to have a friend near.</param>
internal sealed record PieceWeights(int Standing, int Heart, int MissedTurn, int CautionPercent, int StepToGoal, int FriendNear);

/// <summary>How the computer judges a situation.</summary>
/// <param name="AttackPercent">
/// How much the others count, in percent, compared with the own side. With 100 an even exchange of blows is worth nothing, so both
/// sides could wait for each other forever. More makes somebody attack.
/// </param>
/// <param name="LaterPercent">
/// How much danger counts, in percent, for a side that can answer before anybody strikes. It is less than 100, because they can go away.
/// </param>
/// <param name="FarthestSteps">More steps to the goal than this do not make a situation worse.</param>
/// <param name="NearSteps">How many tiles away a friend counts as near.</param>
/// <param name="Pieces">The weights for each kind of piece, by its key.</param>
internal sealed record JudgeSettings(
    int AttackPercent, int LaterPercent, int FarthestSteps, int NearSteps, IReadOnlyDictionary<string, PieceWeights> Pieces);
