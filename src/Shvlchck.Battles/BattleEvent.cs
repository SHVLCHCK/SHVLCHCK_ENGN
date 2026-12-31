// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>Something that happened in a battle, for pictures and sounds. They come in the order in which they happened.</summary>
public readonly record struct BattleEvent
{
    /// <summary>The number that <see cref="Fighter"/> has when it is about nobody.</summary>
    public const int Nobody = BattleState.Nobody;

    /// <summary>Gets what happened. It says which of the others mean something.</summary>
    public required BattleEventKind Kind { get; init; }

    /// <summary>Gets the number of the fighter whom it happened to, or <see cref="Nobody"/>.</summary>
    public required int Fighter { get; init; }

    /// <summary>Gets the number of the fighter who is the target of an action.</summary>
    public int Target { get; init; }

    /// <summary>Gets how much health it was.</summary>
    public int Health { get; init; }

    /// <summary>Gets where the fighter was before.</summary>
    public GridPlace From { get; init; }

    /// <summary>Gets where the fighter is now.</summary>
    public GridPlace To { get; init; }

    /// <summary>Gets the name of the action or of the condition, or null.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the side whose turn begins, or that has won.</summary>
    public BattleSide Side { get; init; }
}

/// <summary>What a <see cref="BattleEvent"/> is about.</summary>
public enum BattleEventKind
{
    /// <summary>The fighter went from <see cref="BattleEvent.From"/> to <see cref="BattleEvent.To"/>.</summary>
    Went,

    /// <summary>The fighter took back where they went, and is at <see cref="BattleEvent.To"/> again.</summary>
    WentBack,

    /// <summary>The fighter does the action <see cref="BattleEvent.Name"/> to <see cref="BattleEvent.Target"/>. What comes of it follows.</summary>
    Acted,

    /// <summary>The fighter ran from <see cref="BattleEvent.From"/> to <see cref="BattleEvent.To"/> as a part of their action.</summary>
    Charged,

    /// <summary>The fighter ran against a wall, and the action ends there.</summary>
    HitWall,

    /// <summary>The fighter lost <see cref="BattleEvent.Health"/>.</summary>
    LostHealth,

    /// <summary>The fighter got <see cref="BattleEvent.Health"/> back.</summary>
    GotHealth,

    /// <summary>The fighter was pushed from <see cref="BattleEvent.From"/> to <see cref="BattleEvent.To"/>.</summary>
    WasPushed,

    /// <summary>The fighter was pushed against a wall or somebody. Whatever health that took follows.</summary>
    WasPushedAgainst,

    /// <summary>The condition <see cref="BattleEvent.Name"/> began, or lasts longer now.</summary>
    ConditionBegan,

    /// <summary>The condition <see cref="BattleEvent.Name"/> is over.</summary>
    ConditionEnded,

    /// <summary>The fighter has no health left, and is off the map.</summary>
    WentOut,

    /// <summary>The fighter came into the battle at <see cref="BattleEvent.To"/>.</summary>
    Arrived,

    /// <summary>The turn of <see cref="BattleEvent.Side"/> began.</summary>
    TurnBegan,

    /// <summary>The battle is over, and <see cref="BattleEvent.Side"/> has won.</summary>
    Ended,
}
