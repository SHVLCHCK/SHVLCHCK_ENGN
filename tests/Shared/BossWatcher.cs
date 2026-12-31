// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Tests.Shared;

/// <summary>Fails when something is not true that must be true in each step of a fight with a boss, whatever the player does.</summary>
/// <param name="fight">The fight.</param>
/// <param name="map">The map.</param>
/// <param name="boss">The boss.</param>
/// <param name="moves">The file with its moves.</param>
internal sealed class BossWatcher(Fight fight, TileMap map, Enemy boss, MovesFile moves)
{
    private const int StepsPerSecond = 60;

    /// <summary>No warning is made shorter than this.</summary>
    private const float ShortestWarning = 0.4f;
    private const int MostStepsWithoutMove = 6 * StepsPerSecond;

    private readonly HashSet<(int Attack, int Target)> hitByAttack = [];
    private int attack;
    private float secondsOfWarning;
    private int stepsWithoutMove;

    public void Look()
    {
        Fighter fighter = boss.Fighter;
        Vector2 body = fighter.Body;
        Assert.False(GroundCheck.IsInsideGround(map, body.X, body.Y, fighter.Feet), $"The boss is in a wall at {fighter.Feet}.");

        foreach (FightEvent happened in fight.Events)
        {
            if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter == fighter)
            {
                attack++;
                secondsOfWarning = 0f;
            }
            else if (happened.Kind == FightEventKind.Hit && happened.Attacker == fighter && happened is { Move: string move, Thing: null })
            {
                WarnPart warn = moves.GetMove(move).OfType<WarnPart>().First();
                float expected = MathF.Min(warn.Seconds, MathF.Max(warn.Seconds / fighter.Tempo, ShortestWarning));
                Assert.True(secondsOfWarning >= expected - (1.5f / StepsPerSecond), $"{move} hurt after {secondsOfWarning} s of warning.");
                Assert.True(hitByAttack.Add((attack, happened.Fighter.Number)), $"{move} hit twice.");
            }
        }

        secondsOfWarning += fighter.Part is WarnPart ? 1f / StepsPerSecond : 0f;
        stepsWithoutMove = fighter.Move is null && !fighter.IsBeaten ? stepsWithoutMove + 1 : 0;
        Assert.True(stepsWithoutMove < MostStepsWithoutMove, $"The boss does nothing in stage {fighter.Stage}.");
    }
}
