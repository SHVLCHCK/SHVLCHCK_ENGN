// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Opponent;

/// <summary>
/// Makes one number of a whole situation, so that the computer sees at once when two plans lead to the same one. The hash codes of
/// .NET would be other ones in each run of the game.
/// </summary>
internal static class SituationKey
{
    public static ulong Find(Battle battle)
    {
        ulong key = Mix(BattleJudge.GetEarthKey(battle), ((ulong)battle.Round << 1) + (ulong)battle.Turn);

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            PieceState state = battle.GetPiece(piece);
            key = Mix(key, Pack(state.Place.Column, state.Place.Row, state.Hearts, state.UsesLeft));
            key = Mix(key, Pack(state.TurnsHeld, state.TurnsDazed, state.StepsTaken, Math.Min(state.ReadyInRound, ushort.MaxValue)));
            key = Mix(key, (state.IsWaiting ? 1UL : 0) + (state.IsFinished ? 2UL : 0) + (state.HasGone ? 4UL : 0) + (state.CameUnseen ? 8UL : 0));
        }

        return key;
    }

    /// <summary>Mixes another number into a key.</summary>
    public static ulong Mix(ulong key, ulong value)
    {
        // Multiplying with an odd number and folding the upper half down spreads each bit over the whole number.
        ulong mixed = (key ^ value) * 0x9E3779B97F4A7C15UL;
        return mixed ^ (mixed >> 32);
    }

    private static ulong Pack(int first, int second, int third, int fourth)
    {
        return ((ulong)(ushort)first << 48) | ((ulong)(ushort)second << 32) | ((ulong)(ushort)third << 16) | (ushort)fourth;
    }
}
