// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>What changes about a fighter, without conditions and uses.</summary>
internal readonly record struct FighterState
{
    /// <summary>The lower left tile. It means nothing while they have not arrived.</summary>
    public GridPlace Place { get; init; }

    /// <summary>Where they were before they went in this turn.</summary>
    public GridPlace PlaceBefore { get; init; }

    public int Health { get; init; }

    /// <summary>True until they come into the battle.</summary>
    public bool IsWaiting { get; init; }

    /// <summary>True when they went in this turn.</summary>
    public bool HasGone { get; init; }

    /// <summary>True when they went so far that they can do nothing else in this turn.</summary>
    public bool HasRun { get; init; }

    /// <summary>True when they have done everything in this turn.</summary>
    public bool IsFinished { get; init; }

    public bool IsOut => Health == 0;

    public bool IsHere => !IsWaiting && !IsOut;
}

/// <summary>
/// The situation of a battle: everything that changes. The computer opponent copies it many thousand times in a turn, so it is only numbers in
/// arrays, and copying makes no garbage. <see cref="BattleRules"/> changes it.
/// </summary>
internal sealed class BattleState
{
    public const int Nobody = -1;

    private readonly FighterState[] fighters;

    /// <summary>For each fighter and each condition, how many turns are left.</summary>
    private readonly int[] turnsLeft;

    /// <summary>For each fighter and each action, how often it is still possible.</summary>
    private readonly int[] usesLeft;

    /// <summary>Who stands on each tile.</summary>
    private readonly short[] standing;

    /// <summary>Makes the beginning of a battle.</summary>
    public BattleState(BattleSetup setup)
    {
        Setup = setup;
        fighters = new FighterState[setup.Fighters.Length];
        turnsLeft = new int[fighters.Length * setup.Conditions.Length];
        usesLeft = new int[fighters.Length * setup.MostActions];
        standing = new short[setup.Map.TileCount];
        Array.Fill(standing, (short)Nobody);

        for (int fighter = 0; fighter < fighters.Length; fighter++)
        {
            FighterSetup who = setup.Fighters[fighter];
            fighters[fighter] = new FighterState { Health = who.Kind.Health, IsWaiting = true };

            for (int action = 0; action < who.Actions.Length; action++)
            {
                usesLeft[(fighter * setup.MostActions) + action] = who.Actions[action].Action.Uses ?? 0;
            }
        }

        BattleRules.LetSomebodyArrive(this);
    }

    public BattleSetup Setup { get; }

    /// <summary>Counts from 1. It is one more than the last round when the battle was fought to its end.</summary>
    public int Round { get; set; } = 1;

    public BattleSide Turn { get; set; } = BattleSide.Heroes;

    public int FighterCount => fighters.Length;

    /// <summary>Where the rules write down what happens, or null when nobody wants to know.</summary>
    public List<BattleEvent>? Events { get; set; }

    public FighterState this[int fighter]
    {
        get => fighters[fighter];
        set => fighters[fighter] = value;
    }

    public GridArea GetArea(int fighter)
    {
        return new GridArea(fighters[fighter].Place, Setup.Fighters[fighter].Size);
    }

    /// <summary>Says who stands on a tile, or <see cref="Nobody"/>. That is also the answer outside the map.</summary>
    public int FindFighterAt(GridPlace tile)
    {
        return Setup.Map.Contains(tile) ? standing[Setup.Map.GetIndex(tile)] : Nobody;
    }

    /// <summary>Says whether an area is open ground where nobody stands, or only somebody who does not count.</summary>
    public bool IsFree(GridArea area, int except = Nobody, int alsoExcept = Nobody)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            GridPlace tile = area.GetTile(index);

            if (Setup.Map.IsClosed(tile))
            {
                return false;
            }

            int other = FindFighterAt(tile);

            if (other != Nobody && other != except && other != alsoExcept)
            {
                return false;
            }
        }

        return true;
    }

    public int GetTurnsLeft(int fighter, int condition)
    {
        return turnsLeft[(fighter * Setup.Conditions.Length) + condition];
    }

    public void SetTurnsLeft(int fighter, int condition, int turns)
    {
        turnsLeft[(fighter * Setup.Conditions.Length) + condition] = turns;
    }

    public int GetUsesLeft(int fighter, int action)
    {
        return usesLeft[(fighter * Setup.MostActions) + action];
    }

    public void SetUsesLeft(int fighter, int action, int uses)
    {
        usesLeft[(fighter * Setup.MostActions) + action] = uses;
    }

    /// <summary>Adds up what all conditions of a fighter change.</summary>
    public ConditionSum AddUpConditions(int fighter)
    {
        ConditionSum sum = default;

        for (int condition = 0; condition < Setup.Conditions.Length; condition++)
        {
            if (GetTurnsLeft(fighter, condition) > 0)
            {
                sum = sum.Add(Setup.Conditions[condition]);
            }
        }

        return sum;
    }

    /// <summary>Puts somebody somewhere who stands somewhere else.</summary>
    public void MoveTo(int fighter, GridPlace place)
    {
        Occupy(fighter, Nobody);
        fighters[fighter] = fighters[fighter] with { Place = place };
        Occupy(fighter, fighter);
    }

    /// <summary>Puts somebody into the battle.</summary>
    public void Arrive(int fighter, GridPlace place)
    {
        fighters[fighter] = fighters[fighter] with { Place = place, PlaceBefore = place, IsWaiting = false };
        Occupy(fighter, fighter);
    }

    /// <summary>Takes health, or gives it when the number is below 0. Whoever has none left is off the map.</summary>
    public void TakeHealth(int fighter, int health)
    {
        fighters[fighter] = fighters[fighter] with { Health = fighters[fighter].Health - health };

        if (fighters[fighter].IsOut)
        {
            Occupy(fighter, Nobody);
        }
    }

    /// <summary>Becomes the same as another situation of the same battle. It makes no garbage.</summary>
    public void CopyFrom(BattleState other)
    {
        other.fighters.AsSpan().CopyTo(fighters);
        other.turnsLeft.AsSpan().CopyTo(turnsLeft);
        other.usesLeft.AsSpan().CopyTo(usesLeft);
        other.standing.AsSpan().CopyTo(standing);
        Round = other.Round;
        Turn = other.Turn;
    }

    /// <summary>Makes a second situation that is the same now, and in which nothing is written down.</summary>
    public BattleState Copy()
    {
        BattleState copy = new(Setup);
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>Puts everybody onto the map anew, after the fighters were changed one by one.</summary>
    public void OccupyAll()
    {
        Array.Fill(standing, (short)Nobody);

        for (int fighter = 0; fighter < fighters.Length; fighter++)
        {
            if (fighters[fighter].IsHere)
            {
                Occupy(fighter, fighter);
            }
        }
    }

    /// <summary>
    /// Makes one number of the whole situation. The hash codes of .NET would be other ones in each run of the game.
    /// </summary>
    public ulong FindKey()
    {
        ulong key = Mix(((ulong)Round << 1) + (ulong)Turn, 1);

        for (int fighter = 0; fighter < fighters.Length; fighter++)
        {
            FighterState state = fighters[fighter];
            ulong flags = (state.IsWaiting ? 1UL : 0) + (state.HasGone ? 2UL : 0) + (state.HasRun ? 4UL : 0) + (state.IsFinished ? 8UL : 0);
            key = Mix(key, ((ulong)(uint)state.Place.Column << 40) + ((ulong)(uint)state.Place.Row << 24) + ((ulong)(uint)state.Health << 4) + flags);
        }

        foreach (int turns in turnsLeft)
        {
            key = Mix(key, (ulong)turns);
        }

        foreach (int uses in usesLeft)
        {
            key = Mix(key, (ulong)uses);
        }

        return key;
    }

    private static ulong Mix(ulong key, ulong value)
    {
        // Multiplying with an odd number and folding the upper half down spreads each bit over the whole number.
        ulong mixed = (key ^ value) * 0x9E3779B97F4A7C15UL;
        return mixed ^ (mixed >> 32);
    }

    private void Occupy(int fighter, int number)
    {
        GridArea area = GetArea(fighter);

        for (int index = 0; index < area.TileCount; index++)
        {
            standing[Setup.Map.GetIndex(area.GetTile(index))] = (short)number;
        }
    }
}

/// <summary>What all conditions of a fighter change together.</summary>
internal readonly record struct ConditionSum(bool MissesTurn, bool CannotGo, int MoreSteps, int MoreDamage, int MoreDamageTaken)
{
    public ConditionSum Add(BattleCondition condition)
    {
        return new ConditionSum(
            MissesTurn || condition.MissesTurn == true,
            CannotGo || condition.CannotGo == true,
            MoreSteps + (condition.MoreSteps ?? 0),
            MoreDamage + (condition.MoreDamage ?? 0),
            MoreDamageTaken + (condition.MoreDamageTaken ?? 0));
    }
}
