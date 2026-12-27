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

    /// <summary>Digs up a tile and throws the earth on another one.</summary>
    Dig,

    /// <summary>Gives hearts back to a friend.</summary>
    Feed,

    /// <summary>Gives another turn to a friend.</summary>
    Whistle,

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
/// <param name="Place">Where to go, or which tile to dig up.</param>
/// <param name="Onto">Where to throw the earth. Only digging uses it.</param>
/// <param name="Target">Whom to strike, to feed or to whistle for.</param>
internal readonly record struct BattleCommand(CommandKind Kind, int Piece, GridPlace Place, GridPlace Onto, int Target)
{
    public static BattleCommand EndTurn { get; } = new(CommandKind.EndTurn, Battle.Nobody, default, default, Battle.Nobody);

    public static BattleCommand Go(int piece, GridPlace place)
    {
        return new BattleCommand(CommandKind.Go, piece, place, default, Battle.Nobody);
    }

    public static BattleCommand Strike(int piece, int target)
    {
        return new BattleCommand(CommandKind.Strike, piece, default, default, target);
    }

    public static BattleCommand Dig(int piece, GridPlace tile, GridPlace onto)
    {
        return new BattleCommand(CommandKind.Dig, piece, tile, onto, Battle.Nobody);
    }

    public static BattleCommand Feed(int piece, int target)
    {
        return new BattleCommand(CommandKind.Feed, piece, default, default, target);
    }

    public static BattleCommand Whistle(int piece, int target)
    {
        return new BattleCommand(CommandKind.Whistle, piece, default, default, target);
    }

    public static BattleCommand Finish(int piece)
    {
        return new BattleCommand(CommandKind.Finish, piece, default, default, Battle.Nobody);
    }

    public static BattleCommand TakeBack(int piece)
    {
        return new BattleCommand(CommandKind.TakeBack, piece, default, default, Battle.Nobody);
    }
}
