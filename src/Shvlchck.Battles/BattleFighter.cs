// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>Somebody who takes part in a battle. It always says how things are now.</summary>
public sealed class BattleFighter
{
    private readonly Battle battle;

    internal BattleFighter(Battle battle, int number)
    {
        this.battle = battle;
        Number = number;
    }

    /// <summary>Gets the number, which is the place in <see cref="Battle.Fighters"/>.</summary>
    public int Number { get; }

    /// <summary>Gets the name of the kind of fighter, from the file.</summary>
    public string Name => Setup.Name;

    /// <summary>Gets the settings of the kind of fighter.</summary>
    public BattleFighterKind Kind => Setup.Kind;

    /// <summary>Gets the side.</summary>
    public BattleSide Side => Setup.Side;

    /// <summary>Gets how much health is left.</summary>
    public int Health => State.Health;

    /// <summary>Gets the tiles where the fighter stands. It means nothing while <see cref="IsHere"/> is false.</summary>
    public GridArea Area => battle.State.GetArea(Number);

    /// <summary>Gets whether the fighter is on the map.</summary>
    public bool IsHere => State.IsHere;

    /// <summary>Gets whether the fighter has no health left.</summary>
    public bool IsOut => State.IsOut;

    /// <summary>Gets the round in which a fighter comes who is not here yet. It can be later when somebody stands in the way.</summary>
    public int ComesInRound => Setup.Round;

    /// <summary>Gets whether the fighter went already in this turn.</summary>
    public bool HasGone => State.HasGone;

    /// <summary>Gets whether the fighter can still do something in this turn.</summary>
    public bool CanAct => battle.End == BattleEnd.None && BattleRules.CheckFighter(battle.State, Number) == BattleRefusal.None;

    /// <summary>Gets how many steps the fighter can go in a turn before an action, with all conditions.</summary>
    public int Steps => BattleRules.CountSteps(battle.State, Number);

    /// <summary>Gets the conditions of the fighter, with the turns that are left.</summary>
    public IReadOnlyList<LastingCondition> Conditions =>
    [
        .. battle.Setup.ConditionNames.Select((name, index) => new LastingCondition(name, battle.State.GetTurnsLeft(Number, index)))
            .Where(condition => condition.TurnsLeft > 0),
    ];

    private FighterSetup Setup => battle.Setup.Fighters[Number];

    private FighterState State => battle.State[Number];

    /// <summary>Says how often the fighter can still do an action in this battle.</summary>
    /// <param name="action">The name of the action.</param>
    /// <returns>The number, or null when there is no limit.</returns>
    /// <exception cref="ArgumentException">Thrown when the fighter does not have this action.</exception>
    public int? GetUsesLeft(string action)
    {
        int index = BattleRules.FindAction(battle.State, Number, action);

        return index < 0
            ? throw new ArgumentException($"The {Name} has no action '{action}'. The actions are {BattleMistakes.ListNames(Kind.Actions)}.", nameof(action))
            : Setup.Actions[index].Action.Uses is null ? null : battle.State.GetUsesLeft(Number, index);
    }
}

/// <summary>A condition that a fighter has.</summary>
/// <param name="Name">Its name, from the file.</param>
/// <param name="TurnsLeft">How many ends of the fighter's own turns it still lasts.</param>
public readonly record struct LastingCondition(string Name, int TurnsLeft);
