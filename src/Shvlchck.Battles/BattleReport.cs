// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>Writes a battle into the state of a game, for somebody who cannot see the picture.</summary>
internal static class BattleReport
{
    public static void Write(Battle battle, GameState state)
    {
        state.Add("level", battle.Level);
        state.Add("aim", battle.Aim.Kind);
        state.Add("round", battle.Round);
        state.Add("lastRound", battle.Aim.LastRound);
        state.Add("turn", battle.Turn);
        state.Add("end", battle.End);
        state.AddList("fighters", battle.Fighters, WriteFighter);
    }

    private static void WriteFighter(GameState state, BattleFighter fighter)
    {
        state.Add("number", fighter.Number);
        state.Add("name", fighter.Name);
        state.Add("side", fighter.Side);
        state.Add("health", fighter.Health);

        if (!fighter.IsHere)
        {
            state.Add("isOut", fighter.IsOut);
            state.Add("comesInRound", fighter.ComesInRound);
            return;
        }

        state.Add("column", fighter.Area.Place.Column);
        state.Add("row", fighter.Area.Place.Row);
        state.Add("canAct", fighter.CanAct);
        state.Add("hasGone", fighter.HasGone);
        state.AddList("conditions", fighter.Conditions, (item, condition) =>
        {
            item.Add("name", condition.Name);
            item.Add("turnsLeft", condition.TurnsLeft);
        });
        state.AddList("usesLeft", fighter.Kind.Actions.Where(action => fighter.GetUsesLeft(action) is not null), (item, action) =>
        {
            item.Add("action", action);
            item.Add("uses", fighter.GetUsesLeft(action)!.Value);
        });
    }
}
