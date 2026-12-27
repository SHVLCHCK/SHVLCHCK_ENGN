// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth;

/// <summary>Describes a battle for someone who cannot see the picture: who stands where, whose turn it is and what is possible.</summary>
internal static class BattleReport
{
    public static void Add(GameState state, BattleDesk desk, HudTexts texts)
    {
        Commander commander = desk.Commander;
        Battle battle = commander.Battle;
        List<BattleCommand> commands = [];
        new BattleRules(battle.Setup).ListCommands(battle, commands);

        state.Add("round", battle.Round);
        state.Add("turn", battle.Turn);
        state.Add("winner", battle.Winner?.ToString().ToLowerInvariant());
        state.AddList("pieces", Enumerable.Range(0, battle.PieceCount), (group, piece) => AddPiece(group, battle, piece, commands));
        state.Add("pointsAt", desk.Pointer.Tile?.ToString());
        state.Add("chosen", commander.Chosen == Battle.Nobody ? null : battle.Setup.Pieces[commander.Chosen].Name);
        state.Add("waitsForSecondPress", commander.Proposal is not null);
        state.Add("nextPress", OfferText.Describe(commander, texts));
        state.AddList("map", DrawMap(battle), (group, row) => group.Add("row", row));
        state.Add("viewCenter", desk.View.Center);
    }

    private static void AddPiece(GameState group, Battle battle, int piece, List<BattleCommand> commands)
    {
        PieceState pieceState = battle.GetPiece(piece);
        BattleCommand[] own = [.. commands.Where(command => command.Piece == piece)];
        group.Add("name", battle.Setup.Pieces[piece].Name);
        group.Add("side", battle.GetSide(piece));
        group.Add("place", pieceState.Place.ToString());
        group.Add("size", battle.GetKind(piece).Size);
        group.Add("hearts", pieceState.Hearts);
        group.Add("isOut", pieceState.IsOut);
        group.Add("hasGone", pieceState.HasGone);
        group.Add("isFinished", pieceState.IsFinished);
        group.Add("canGoTo", string.Join(' ', own.Where(command => command.Kind == CommandKind.Go).Select(command => command.Place)));
        group.Add("canStrike", string.Join(", ", own
            .Where(command => command.Kind == CommandKind.Strike)
            .Select(command => battle.Setup.Pieces[command.Target].Name)));
        group.Add("canTakeBack", own.Any(command => command.Kind == CommandKind.TakeBack));
    }

    /// <summary>Draws the map as text, from the top to the bottom: the first letter of everybody, a # where nobody can stand, or a dot.</summary>
    private static IEnumerable<string> DrawMap(Battle battle)
    {
        BattleMap map = battle.Setup.Map;
        return Enumerable.Range(0, map.Rows).Reverse().Select(row => string.Concat(
            Enumerable.Range(0, map.Columns).Select(column => DrawTile(battle, new GridPlace(column, row)))));
    }

    private static char DrawTile(Battle battle, GridPlace tile)
    {
        int piece = battle.FindPieceAt(tile);
        return piece != Battle.Nobody ? battle.Setup.Pieces[piece].Name[0]
            : battle.Setup.Map.IsClosed(tile) ? '#'
            : '.';
    }
}
