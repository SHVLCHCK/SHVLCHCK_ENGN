// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>What somebody can be told to do.</summary>
internal enum CommandKind
{
    /// <summary>Goes to a place.</summary>
    Go,

    /// <summary>Strikes somebody.</summary>
    Strike,

    /// <summary>Does nothing more in this turn.</summary>
    Finish,

    /// <summary>Goes back to where they were before they went.</summary>
    TakeBack,

    /// <summary>Ends the turn of the whole side.</summary>
    EndTurn,
}

/// <summary>
/// One thing that a player does. Nothing else ever changes a battle, so the commands from its beginning on are the whole battle.
/// </summary>
/// <param name="Kind">What to do.</param>
/// <param name="Piece">Who does it, or <see cref="Battle.Nobody"/> for the end of a turn.</param>
/// <param name="Place">Where to go. Only going uses it.</param>
/// <param name="Target">Whom to strike. Only striking uses it.</param>
internal readonly record struct BattleCommand(CommandKind Kind, int Piece, GridPlace Place, int Target)
{
    public static BattleCommand EndTurn { get; } = new(CommandKind.EndTurn, Battle.Nobody, default, Battle.Nobody);

    public static BattleCommand Go(int piece, GridPlace place)
    {
        return new BattleCommand(CommandKind.Go, piece, place, Battle.Nobody);
    }

    public static BattleCommand Strike(int piece, int target)
    {
        return new BattleCommand(CommandKind.Strike, piece, default, target);
    }

    public static BattleCommand Finish(int piece)
    {
        return new BattleCommand(CommandKind.Finish, piece, default, Battle.Nobody);
    }

    public static BattleCommand TakeBack(int piece)
    {
        return new BattleCommand(CommandKind.TakeBack, piece, default, Battle.Nobody);
    }
}
