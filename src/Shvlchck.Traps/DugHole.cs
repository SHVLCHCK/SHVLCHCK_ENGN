// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Fights;

namespace Shvlchck.Traps;

/// <summary>One hole that somebody dug.</summary>
public sealed class DugHole
{
    private readonly List<Captive> captives = [];

    internal DugHole(int number, Vector2 place)
    {
        Number = number;
        Place = place;
    }

    /// <summary>Gets its number. No other hole has the same, and a new one has the highest.</summary>
    public int Number { get; }

    /// <summary>Gets its middle, in tiles.</summary>
    public Vector2 Place { get; }

    /// <summary>Gets how long it has been there, in seconds.</summary>
    public float Age { get; internal set; }

    /// <summary>Gets how many are in it.</summary>
    public int HeldCount => captives.Count;

    /// <summary>Whether somebody who was in it got out, so that it closes.</summary>
    internal bool LetGo { get; private set; }

    internal bool Holds(Fighter fighter)
    {
        foreach (Captive captive in captives)
        {
            if (captive.Fighter == fighter && captive.Number == fighter.Number)
            {
                return true;
            }
        }

        return false;
    }

    internal void Hold(Fighter fighter)
    {
        captives.Add(new Captive(fighter, fighter.Number));
    }

    /// <summary>Forgets everybody who is not in it anymore.</summary>
    /// <param name="move">The move of those who are in a hole.</param>
    internal void Look(string move)
    {
        for (int index = captives.Count - 1; index >= 0; index--)
        {
            Captive captive = captives[index];

            // A fight uses the object of somebody who is gone again for the next one who comes.
            if (captive.Fighter.Number != captive.Number || captive.Fighter.IsGone || captive.Fighter.Move != move)
            {
                captives.RemoveAt(index);
                LetGo = true;
            }
        }
    }

    private readonly record struct Captive(Fighter Fighter, int Number);
}
