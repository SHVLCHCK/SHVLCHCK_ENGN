// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>What one attack has done so far, so that it hits everybody only once.</summary>
internal sealed class AttackMarks
{
    /// <summary>
    /// Whom the attack has reached already, by their numbers. It has room for a few from the beginning, because each enemy of a large crowd
    /// would otherwise make garbage at its first hit.
    /// </summary>
    private readonly List<int> reached = new(capacity: 4);

    /// <summary>Gets or sets whether this attack has let the fight stand still already. Once is enough, however many it hits.</summary>
    public bool HasFrozen { get; set; }

    /// <summary>Begins another attack.</summary>
    public void Clear()
    {
        reached.Clear();
        HasFrozen = false;
    }

    /// <summary>Says whether the attack has reached somebody already.</summary>
    public bool HasReached(int number)
    {
        return reached.Contains(number);
    }

    /// <summary>Notes that the attack reached somebody.</summary>
    /// <returns>False when it had reached them before.</returns>
    public bool NoteReached(int number)
    {
        if (HasReached(number))
        {
            return false;
        }

        reached.Add(number);
        return true;
    }
}

/// <summary>An attack that goes on: a move of a fighter, or one that a weapon of the fighter runs beside it.</summary>
/// <param name="Attacker">Whose attack it is. It comes from the body of this fighter.</param>
/// <param name="Aim">Where it aims, one tile long.</param>
/// <param name="Move">The name of the move.</param>
/// <param name="Moves">The file in which the move, its shots and its clouds are.</param>
/// <param name="Marks">Whom it has reached.</param>
internal readonly record struct Attack(Fighter Attacker, Vector2 Aim, string Move, MovesFile Moves, AttackMarks Marks);
