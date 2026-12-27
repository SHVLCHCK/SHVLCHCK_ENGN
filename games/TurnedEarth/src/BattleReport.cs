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
/// <remarks>
/// It tells everything, also what the side whose turn it is cannot see. What that side knows is in <c>isSeen</c> of everybody and in
/// <c>seenMap</c>.
/// </remarks>
internal static class BattleReport
{
    /// <summary>The signs for everybody on the maps, by their number in the battle.</summary>
    private const string PieceSigns = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static void Add(GameState state, BattleDesk desk, HudTexts texts)
    {
        Commander commander = desk.Commander;
        Battle battle = commander.Battle;
        List<BattleCommand> commands = [];
        new BattleRules(battle.Setup).ListCommands(battle, commands);

        state.Add("round", battle.Round);
        state.Add("turn", battle.Turn);
        state.Add("winner", battle.Winner?.ToString().ToLowerInvariant());
        state.AddList("pieces", Enumerable.Range(0, battle.PieceCount), (group, piece) => AddPiece(group, battle, piece, commands, texts.States));
        state.AddList("holes", battle.Setup.Holes, (group, hole) => AddHole(group, battle, hole));
        state.Add("pointsAt", desk.Pointer.Tile?.ToString());
        state.Add("chosen", GetName(battle, commander.Chosen));
        state.Add("usesSpecial", commander.IsUsingSpecial);
        state.Add("specialTiles", string.Join(' ', commander.SpecialTiles));
        state.Add("isDangerShown", commander.IsDangerShown);
        state.Add("watched", GetName(battle, commander.Watched));
        state.Add("waitsForSecondPress", commander.Proposal is not null);
        state.Add("nextPress", OfferText.Describe(commander, texts));
        state.AddList("map", DrawMap(battle, tile => DrawTile(battle, tile)), (group, row) => group.Add("row", row));
        state.AddList("seenMap", DrawMap(battle, tile => DrawSeenTile(commander.View, tile)), (group, row) => group.Add("row", row));
        state.AddList("dangerMap", DrawMap(battle, tile => commander.IsInDanger(tile) ? 'x' : '.'), (group, row) => group.Add("row", row));
        state.Add("viewCenter", desk.View.Center);
    }

    private static void AddPiece(GameState group, Battle battle, int piece, List<BattleCommand> commands, HudStates texts)
    {
        PieceState pieceState = battle.GetPiece(piece);
        BattleCommand[] own = [.. commands.Where(command => command.Piece == piece)];
        group.Add("name", battle.Setup.Pieces[piece].Name);
        group.Add("sign", GetSign(piece).ToString());
        group.Add("side", battle.GetSide(piece));
        group.Add("place", pieceState.Place.ToString());
        group.Add("size", battle.GetKind(piece).Size);
        group.Add("hearts", pieceState.Hearts);
        group.Add("isOut", pieceState.IsOut);
        group.Add("waitsInHole", pieceState.IsWaiting);
        group.Add("isSeen", battle.SeesPiece(battle.Turn, piece));
        group.Add("hasGone", pieceState.HasGone);
        group.Add("isFinished", pieceState.IsFinished);
        group.Add("states", string.Join(", ", StateText.ListStates(pieceState, texts)));
        group.Add("canGoTo", string.Join(' ', own.Where(command => command.Kind == CommandKind.Go).Select(command => command.Place)));
        group.Add("canStrike", ListTargets(battle, own, CommandKind.Strike));
        group.Add("canDig", string.Join(", ", own
            .Where(command => command.Kind == CommandKind.Dig)
            .Select(command => $"{command.Place} onto {command.Onto}")));
        group.Add("canFeed", ListTargets(battle, own, CommandKind.Feed));
        group.Add("canWhistleFor", ListTargets(battle, own, CommandKind.Whistle));
        group.Add("canTakeBack", own.Any(command => command.Kind == CommandKind.TakeBack));
    }

    private static string ListTargets(Battle battle, BattleCommand[] commands, CommandKind kind)
    {
        return string.Join(", ", commands.Where(command => command.Kind == kind).Select(command => GetName(battle, command.Target)));
    }

    private static void AddHole(GameState group, Battle battle, GridPlace hole)
    {
        int next = battle.FindNextOutOf(hole, battle.Round + 1);
        group.Add("place", hole.ToString());
        group.Add("isOpen", battle.HasOpenHole(hole));
        group.Add("comesNextRound", GetName(battle, next));
    }

    private static string? GetName(Battle battle, int piece)
    {
        return piece == Battle.Nobody ? null : battle.Setup.Pieces[piece].Name;
    }

    /// <summary>Draws the map as text, from the top to the bottom.</summary>
    private static IEnumerable<string> DrawMap(Battle battle, Func<GridPlace, char> drawTile)
    {
        BattleMap map = battle.Setup.Map;
        return Enumerable.Range(0, map.Rows).Reverse().Select(row => string.Concat(
            Enumerable.Range(0, map.Columns).Select(column => drawTile(new GridPlace(column, row)))));
    }

    private static char DrawTile(Battle battle, GridPlace tile)
    {
        int piece = battle.FindPieceAt(tile);
        return piece != Battle.Nobody ? GetSign(piece)
            : battle.Setup.Map.IsClosed(tile) ? '#'
            : DrawEarth(battle.GetEarth(tile), battle.HasOpenHole(tile));
    }

    private static char DrawSeenTile(SideView view, GridPlace place)
    {
        SeenTile tile = view.GetTile(place);
        return view.FindPieceAt(place) is SeenPiece piece ? GetSign(piece.Number)
            : tile.Sight == TileSight.Hidden ? '?'
            : tile.Ground is { Steps: < 0 } ? '#'
            : DrawEarth(tile.Earth, tile.Hole == HoleKind.Open);
    }

    /// <summary>Gives the sign of open ground: a ditch, a heap, an open hole or nothing special.</summary>
    private static char DrawEarth(Earth earth, bool isOpenHole)
    {
        return earth switch
        {
            Earth.Ditch => '-',
            Earth.Heap => '^',
            _ => isOpenHole ? '*' : '.',
        };
    }

    private static char GetSign(int piece)
    {
        return piece < PieceSigns.Length ? PieceSigns[piece] : '+';
    }
}
