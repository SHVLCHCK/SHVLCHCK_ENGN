// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Hillside;
using Shvlchck.Platforming;

namespace Shvlchck.CommonGround.Tests;

/// <summary>
/// Plays the hillside like somebody who sees enemies and shots a quarter of a second late. It runs to the right, jumps over what comes near and
/// up walls, and throws at whoever is in front of it. It jumps over the boar, and throws only when the boar is stunned.
/// </summary>
internal sealed class SlowPlayer(HillsideField field)
{
    private const int StepsLate = 15;
    private const float ThrowTiles = 7f;
    private const float JumpTiles = 2.6f;

    private const float TilesOfFightWithBoar = 9f;

    private readonly Queue<(Vector2[] Enemies, Vector2[] Shots, BoarSight? Boar)> seen = [];
    private int stepsOfJump;
    private int stepsStuck;

    public HillsideWish Choose()
    {
        Vector2 here = field.Hero.Center;
        seen.Enqueue((
            [.. field.Enemies.All.ToArray().Where(enemy => !enemy.Fighter.IsBeaten && enemy.Name != "boar").Select(enemy => enemy.Fighter.Center)],
            [.. field.Fight.Shots.ToArray().Where(shot => shot.Owner != field.Hero).Select(shot => shot.Place)],
            SeeBoar()));

        if (seen.Count <= StepsLate)
        {
            return default;
        }

        (Vector2[] enemies, Vector2[] shots, BoarSight? boar) = seen.Dequeue();

        if (boar is not null && here.X > boar.Home.X - TilesOfFightWithBoar)
        {
            return FaceBoar(boar, here);
        }

        stepsStuck = field.Character.IsOnGround && MathF.Abs(field.Character.Velocity.X) < 0.1f ? stepsStuck + 1 : 0;
        bool isInDanger = enemies.Concat(shots).Any(place => IsAhead(place - here, JumpTiles));
        bool wantsToJump = field.Character.IsOnGround && (isInDanger || stepsStuck > 5);
        stepsOfJump = wantsToJump ? 1 : stepsOfJump > 0 ? stepsOfJump + 1 : 0;
        bool hasTarget = enemies.Any(place => IsAhead(place - here, ThrowTiles));
        return new HillsideWish(new PlatformerInput(1f, wantsToJump, IsJumpHeld: stepsOfJump is > 0 and < 30, 0f), hasTarget && field.Hero.Move is null);
    }

    private BoarSight? SeeBoar()
    {
        Enemy? boar = field.Enemies.All.ToArray().FirstOrDefault(enemy => enemy is { Name: "boar", Fighter.IsBeaten: false });
        return boar is null ? null : new BoarSight(boar.Fighter.Center, boar.Home, boar.Fighter.Part, boar.Fighter.Move, boar.Fighter.Aim.X);
    }

    private HillsideWish FaceBoar(BoarSight boar, Vector2 here)
    {
        if (here.Y > boar.Home.Y + 2f && field.Character.IsOnGround)
        {
            // It jumped out of the pit and goes back.
            return new HillsideWish(new PlatformerInput(MathF.Sign(boar.Home.X - here.X), false, false, 0f));
        }

        const float TilesToJump = 4.2f;
        const float TilesToThrow = 5f;
        float way = boar.Middle.X - here.X;
        float side = MathF.Sign(way);
        bool isJumping = !field.Character.IsOnGround;

        if (boar.Part is RestPart { IsOpen: true })
        {
            bool isNear = MathF.Abs(way) < TilesToThrow;
            float direction = isNear ? side * 0.01f : side;
            return new HillsideWish(new PlatformerInput(direction, false, false, 0f), IsThrowing: isNear && field.Hero.Move is null);
        }

        if (boar is { Part: DashPart } && boar.Direction * way < 0f)
        {
            // It runs against the boar and jumps, so that they pass each other sooner.
            return new HillsideWish(new PlatformerInput(side, !isJumping && MathF.Abs(way) < TilesToJump, IsJumpHeld: true, 0f));
        }

        // Whoever stands still is where the leap ends.
        bool isLeaping = boar.Part is JumpPart || (boar.Move == "leap" && boar.Part is WarnPart);
        float away = here.X > boar.Home.X ? -1f : 1f;
        return new HillsideWish(new PlatformerInput(isLeaping && boar.Part is JumpPart ? away : isJumping ? side : 0f, false, isJumping, 0f));
    }

    private static bool IsAhead(Vector2 way, float tiles)
    {
        return way.X > -0.5f && way.X < tiles && MathF.Abs(way.Y) < 1.5f;
    }

    private sealed record BoarSight(Vector2 Middle, Vector2 Home, MovePart? Part, string? Move, float Direction);
}
