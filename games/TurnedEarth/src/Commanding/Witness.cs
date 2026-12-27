// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Commanding;

/// <summary>
/// Says what a side sees of a command. Somebody can come out of the dark in the middle of a way and go back into it, so what a side
/// sees afterwards is not enough.
/// </summary>
internal static class Witness
{
    /// <summary>Describes a command that is about to be done.</summary>
    /// <param name="battle">The situation before it.</param>
    /// <param name="rules">The rules, for finding the way.</param>
    /// <param name="command">The command. It must be allowed.</param>
    /// <param name="side">The side that watches.</param>
    public static DoneCommand Describe(Battle battle, BattleRules rules, BattleCommand command, Side side)
    {
        BlowResult? blow = command.Kind == CommandKind.Strike
            ? Blows.Foresee(battle, command.Piece, battle.GetPiece(command.Piece).Place, command.Target)
            : null;
        DoneCommand done = new(command, FindWay(battle, rules, command, blow), blow);

        if (command.Piece == Battle.Nobody)
        {
            return done with { IsSeen = battle.Turn == side };
        }

        bool[] hiddenOnWay = [.. done.Way.Select(place => !SeesArea(battle, side, new GridArea(place, battle.GetKind(command.Piece).Size)))];
        bool isOwn = battle.GetSide(command.Piece) == side;
        bool isActorSeen = isOwn || battle.SeesPiece(side, command.Piece) || hiddenOnWay.Contains(false);
        bool isTargetSeen = command.Target != Battle.Nobody && (battle.GetSide(command.Target) == side || battle.SeesPiece(side, command.Target));

        return done with
        {
            HiddenOnWay = isOwn || !hiddenOnWay.Contains(true) ? [] : hiddenOnWay,
            Actor = isActorSeen ? SideView.Describe(battle, command.Piece, side) : null,
            Target = isTargetSeen ? SideView.Describe(battle, command.Target, side) : null,
            IsSeen = isOwn || (isActorSeen && command.Kind != CommandKind.Finish) || IsNoticed(battle, side, command),
        };
    }

    private static List<GridPlace> FindWay(Battle battle, BattleRules rules, BattleCommand command, BlowResult? blow)
    {
        List<GridPlace> way = [];

        if (command.Kind == CommandKind.Go)
        {
            rules.FindWay(battle, command.Piece, command.Place, way);
        }
        else if (command.Kind == CommandKind.TakeBack)
        {
            way.Add(battle.GetPiece(command.Piece).Place);
            way.Add(battle.GetPiece(command.Piece).PlaceBefore);
        }
        else if (blow?.StrikerGoesTo is GridPlace end)
        {
            // A charge goes straight ahead.
            GridPlace place = battle.GetPiece(command.Piece).Place;
            GridPlace step = new(Math.Sign(end.Column - place.Column), Math.Sign(end.Row - place.Row));
            way.Add(place);

            while (place != end)
            {
                place = new GridPlace(place.Column + step.Column, place.Row + step.Row);
                way.Add(place);
            }
        }

        return way;
    }

    /// <summary>
    /// Says whether a side notices what somebody does whom it does not see: somebody of it is struck, the ground changes, it sees farther
    /// or less far, or a hole is closed in which somebody of it waits.
    /// </summary>
    private static bool IsNoticed(Battle battle, Side side, BattleCommand command)
    {
        // Somebody who stays and does nothing more is nothing to see, and neither is a way in the dark.
        if (command.Kind is CommandKind.Finish or CommandKind.Go or CommandKind.TakeBack)
        {
            return false;
        }

        // The whole command could also end the round, and that is something else to notice.
        Battle after = battle.Copy();
        BattleRules.DoLastThing(after, command);
        after.LookAround();
        return !new SideView(battle, side).IsSameAs(new SideView(after, side));
    }

    private static bool SeesArea(Battle battle, Side side, GridArea area)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            if (battle.Sees(side, area.GetTile(index)))
            {
                return true;
            }
        }

        return false;
    }
}
