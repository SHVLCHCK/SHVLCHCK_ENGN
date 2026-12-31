// 261231_code
// 261231_documentation
using Shvlchck.Enemies;
using Shvlchck.Fights;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>
/// Counts how often each enemy has called others. After its last call, its light goes out and it calls nobody any more, so every fight ends, also when
/// the player only runs around.
/// </summary>
/// <param name="mostCalls">How often one of a kind can call, by the names of the enemies.</param>
internal sealed class CallLimits(IReadOnlyDictionary<string, int> mostCalls)
{
    private readonly Dictionary<int, int> calls = new(capacity: 32);

    /// <summary>Finds out whether the light of an enemy still shines.</summary>
    public bool CanCall(Fighter enemy)
    {
        return enemy.Name is string name && mostCalls.TryGetValue(name, out int most) && calls.GetValueOrDefault(enemy.Number) < most;
    }

    /// <summary>Counts the calls that begin in this step, and stops those that are too many. Call it before the enemies move.</summary>
    /// <param name="fight">The fight, in the middle of a step.</param>
    /// <param name="moves">All moves.</param>
    public void Step(Fight fight, MovesFile moves)
    {
        foreach (FightEvent happened in fight.Events)
        {
            Fighter fighter = happened.Fighter;

            if (happened.Kind == FightEventKind.PartBegan && fighter.Part is CallPart)
            {
                calls[fighter.Number] = calls.GetValueOrDefault(fighter.Number) + 1;
            }
        }

        foreach (Fighter fighter in fight.Fighters)
        {
            if (fighter.PartIndex == 0 && fighter.Move is string move && IsKnown(fighter) && !CanCall(fighter) && CallsSomebody(moves, move))
            {
                fighter.Interrupt(RoomVisit.LanternOut);
            }
        }
    }

    private static bool CallsSomebody(MovesFile moves, string move)
    {
        IReadOnlyList<MovePart> parts = moves.GetMove(move);

        for (int index = 0; index < parts.Count; index++)
        {
            if (parts[index] is CallPart)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsKnown(Fighter fighter)
    {
        return fighter.Name is string name && mostCalls.ContainsKey(name);
    }
}
