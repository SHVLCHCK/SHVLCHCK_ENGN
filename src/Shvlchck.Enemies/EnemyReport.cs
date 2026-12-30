// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Enemies;

/// <summary>Writes enemies, things and waves into the state of a game, for somebody who cannot see the picture.</summary>
internal static class EnemyReport
{
    public static void Write(EnemyGroup group, GameState state)
    {
        state.Add("tempo", group.Tempo);
        state.AddList("enemies", group.All.ToArray(), WriteEnemy);
        state.AddList("things", group.Things.ToArray(), WriteThing);
    }

    public static void Write(EnemyWaves waves, GameState state)
    {
        state.Add("wave", waves.Number);
        state.Add("waveCount", waves.Count);
        state.Add("remaining", waves.RemainingCount);
        state.Add("secondsUntilNext", waves.SecondsUntilNext);
        state.Add("areOver", waves.AreOver);
    }

    private static void WriteEnemy(GameState state, Enemy enemy)
    {
        state.Add("number", enemy.Fighter.Number);
        state.Add("name", enemy.Name);
        state.Add("activity", enemy.Activity);
        state.Add("wave", enemy.Wave);
    }

    private static void WriteThing(GameState state, DroppedThing thing)
    {
        state.Add("name", thing.Name);
        state.Add("place", thing.Place);
        state.Add("isFlying", thing.IsFlying);
        state.Add("timeLeft", thing.TimeLeft);
    }
}
