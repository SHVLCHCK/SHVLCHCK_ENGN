// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Hillside;
using Shvlchck.Platforming;

namespace Shvlchck.CommonGround.Tests;

/// <summary>
/// Plays the hillside like somebody who sees enemies and shots a quarter of a second late. It runs to the right, jumps over what comes near and
/// up walls, and throws at whoever is in front of it.
/// </summary>
internal sealed class SlowPlayer(HillsideField field)
{
    private const int StepsLate = 15;
    private const float ThrowTiles = 7f;
    private const float JumpTiles = 2.6f;

    private readonly Queue<(Vector2[] Enemies, Vector2[] Shots)> seen = [];
    private int stepsOfJump;
    private int stepsStuck;

    public HillsideWish Choose()
    {
        Vector2 here = field.Hero.Middle;
        seen.Enqueue((
            [.. field.Enemies.All.ToArray().Where(enemy => !enemy.Fighter.IsBeaten).Select(enemy => enemy.Fighter.Middle)],
            [.. field.Fight.Shots.ToArray().Where(shot => shot.Owner != field.Hero).Select(shot => shot.Place)]));

        if (seen.Count <= StepsLate)
        {
            return default;
        }

        (Vector2[] enemies, Vector2[] shots) = seen.Dequeue();
        stepsStuck = field.Character.IsOnGround && MathF.Abs(field.Character.Speed.X) < 0.1f ? stepsStuck + 1 : 0;
        bool isInDanger = enemies.Concat(shots).Any(place => IsAhead(place - here, JumpTiles));
        bool wantsToJump = field.Character.IsOnGround && (isInDanger || stepsStuck > 5);
        stepsOfJump = wantsToJump ? 1 : stepsOfJump > 0 ? stepsOfJump + 1 : 0;
        bool hasTarget = enemies.Any(place => IsAhead(place - here, ThrowTiles));
        return new HillsideWish(new PlatformerInput(1f, wantsToJump, IsJumpHeld: stepsOfJump is > 0 and < 30, 0f), hasTarget && field.Hero.Move is null);
    }

    private static bool IsAhead(Vector2 way, float tiles)
    {
        return way.X > -0.5f && way.X < tiles && MathF.Abs(way.Y) < 1.5f;
    }
}
