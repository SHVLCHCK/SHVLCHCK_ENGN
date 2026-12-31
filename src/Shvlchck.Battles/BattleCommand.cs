// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>Something that one side of a battle wants to do. Make one with the methods of this type.</summary>
public readonly record struct BattleCommand
{
    /// <summary>Gets what it is.</summary>
    public required BattleCommandKind Kind { get; init; }

    /// <summary>Gets the number of the fighter who does it. It means nothing for the end of a turn.</summary>
    public int Fighter { get; init; }

    /// <summary>Gets where the fighter goes. It means something only for going.</summary>
    public GridPlace Place { get; init; }

    /// <summary>Gets the name of the action, or null when it is no action.</summary>
    public string? Action { get; init; }

    /// <summary>Gets the number of the fighter to whom the action is done. It means something only for an action.</summary>
    public int Target { get; init; }

    /// <summary>Lets a fighter go somewhere. They can go once in a turn, before their action.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <param name="place">The tile. Somebody large stands there with the lower left tile.</param>
    /// <returns>The command.</returns>
    public static BattleCommand Go(int fighter, GridPlace place)
    {
        return new BattleCommand { Kind = BattleCommandKind.Go, Fighter = fighter, Place = place };
    }

    /// <summary>Lets a fighter do an action. After it, they are finished in this turn.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <param name="action">The name of the action.</param>
    /// <param name="target">The number of the fighter to whom it is done. For 'self' it is the fighter's own number.</param>
    /// <returns>The command.</returns>
    public static BattleCommand Act(int fighter, string action, int target)
    {
        return new BattleCommand { Kind = BattleCommandKind.Act, Fighter = fighter, Action = action, Target = target };
    }

    /// <summary>Lets a fighter do nothing more in this turn.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <returns>The command.</returns>
    public static BattleCommand Finish(int fighter)
    {
        return new BattleCommand { Kind = BattleCommandKind.Finish, Fighter = fighter };
    }

    /// <summary>Puts a fighter back to where they were before they went in this turn.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <returns>The command.</returns>
    public static BattleCommand TakeBack(int fighter)
    {
        return new BattleCommand { Kind = BattleCommandKind.TakeBack, Fighter = fighter };
    }

    /// <summary>Ends the turn of the side, whoever could still do something.</summary>
    /// <returns>The command.</returns>
    public static BattleCommand EndTurn()
    {
        return new BattleCommand { Kind = BattleCommandKind.EndTurn, Fighter = BattleState.Nobody };
    }
}

/// <summary>What a <see cref="BattleCommand"/> does.</summary>
public enum BattleCommandKind
{
    /// <summary>A fighter goes.</summary>
    Go,

    /// <summary>A fighter does an action.</summary>
    Act,

    /// <summary>A fighter does nothing more in this turn.</summary>
    Finish,

    /// <summary>A fighter goes back to where they were.</summary>
    TakeBack,

    /// <summary>The turn is over.</summary>
    EndTurn,
}
