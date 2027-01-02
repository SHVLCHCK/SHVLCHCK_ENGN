// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming.Tests;

/// <summary>Something else carries the character, such as the push or the dash of a fight.</summary>
public sealed class GlideTests
{
    private const float HalfWidth = 0.3125f;
    private const float Tolerance = 2f * TileBox.SmallestMove;

    private static readonly TileMap Hall = MapDrawing.Read(
        "####################",
        "#..................#",
        "#..................#",
        "#..................#",
        "#..................#",
        "#..................#",
        "#.........====.....#",
        "#..................#",
        "#..................#",
        "####################");

    [Fact]
    public void ItGoesAsFarAsItIsCarriedAndWallsStopIt()
    {
        PlatformerCharacter character = Create(5f, 1f);

        Glide(character, new Vector2(6f, 0f), steps: 60);
        Assert.Equal(11f, character.Feet.X, Tolerance);
        Assert.True(character.IsOnGround);
        Assert.Equal(6f, character.Velocity.X);

        Glide(character, new Vector2(100f, 0f), steps: 60);
        Assert.Equal((19f - HalfWidth, 0f), (character.Feet.X, character.Velocity.X));
    }

    [Fact]
    public void ADashThroughTheAirStaysAtItsHeightAndThenItFallsAgain()
    {
        PlatformerCharacter character = Create(8f, 5.5f);

        Glide(character, new Vector2(-10f, 0f), steps: 30);
        Assert.Equal(new Vector2(3f, 5.5f), character.Feet, new NearlyEqual());
        Assert.False(character.IsOnGround);

        StepUntilOnGround(character);
        Assert.Equal(1f, character.Feet.Y);
    }

    [Fact]
    public void ItRisesAndLandsWithoutGoingThroughACeilingOrTheGround()
    {
        PlatformerCharacter character = Create(3f, 1f);

        Glide(character, new Vector2(0f, 30f), steps: 60);
        Assert.Equal((9f - 1.875f, 0f, false), (character.Feet.Y, character.Velocity.Y, character.IsOnGround));

        Glide(character, new Vector2(0f, -30f), steps: 60);
        Assert.Equal((1f, 0f, true), (character.Feet.Y, character.Velocity.Y, character.IsOnGround));
    }

    [Fact]
    public void AfterARiseItGoesOnRisingAndComesDownWhateverTheButtonDoes()
    {
        PlatformerCharacter tapped = Create(3f, 1f);
        PlatformerCharacter held = Create(3f, 1f);

        foreach (PlatformerCharacter character in new[] { tapped, held })
        {
            Glide(character, new Vector2(0f, 6f), steps: 5);

            for (int step = 0; step < 10; step++)
            {
                character.Step(new PlatformerInput(0f, false, IsJumpHeld: character == held, 0f));
            }
        }

        Assert.Equal(held.Feet, tapped.Feet);
        Assert.InRange(tapped.Feet.Y, 1.6f, 3f);
        StepUntilOnGround(tapped);
    }

    [Fact]
    public void LandingIsReportedOnceAndALedgeCatchesIt()
    {
        PlatformerCharacter character = Create(12f, 6f);
        int landings = 0;

        for (int step = 0; step < 60; step++)
        {
            character.Glide(new Vector2(0f, -10f));
            landings += character.HasLanded ? 1 : 0;
        }

        Assert.Equal((4f, 1), (character.Feet.Y, landings));
    }

    [Fact]
    public void WhoeverIsCarriedOverAnEdgeFallsAndCannotJumpThereAnymore()
    {
        TileMap cliff = MapDrawing.Read("........", "........", "........", "####....", "####....", "########");
        PlatformerCharacter character = new(cliff, TestFeel.Normal, new Vector2(3.5f, 3f), TestFeel.StepsPerSecond);

        Glide(character, new Vector2(10f, 0f), steps: 10);
        Assert.False(character.IsOnGround);
        character.Step(new PlatformerInput(0f, IsJumpPressed: true, IsJumpHeld: true, 0f));

        Assert.False(character.HasJumped);
        Assert.True(character.Velocity.Y < 0f);
    }

    [Fact]
    public void TheShareOfTheSpeedSlowsOnlyRunning()
    {
        PlatformerCharacter character = new(Hall, TestFeel.WithSpeed(6f), new Vector2(5f, 1f), TestFeel.StepsPerSecond);

        for (int step = 0; step < 61; step++)
        {
            character.Step(new PlatformerInput(1f, false, false, 0f), speedShare: 0.5f);
        }

        Assert.Equal(3f, character.Velocity.X);
        character.Step(new PlatformerInput(1f, IsJumpPressed: true, IsJumpHeld: true, 0f), speedShare: 0f);
        Assert.Equal(0f, character.Velocity.X);
        Assert.True(character.HasJumped);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WhateverCarriesItItIsNeverInsideTheGround(int seed)
    {
        TileMap map = MapDrawing.Read(
            "####################",
            "#..............rR###",
            "#.===.........######",
            "#.........###......#",
            "#..................#",
            "#...===........d===#",
            "#.rR#Ll.d#b...d#...#",
            "####################");
        Random random = new(seed);
        PlatformerCharacter character = new(map, TestFeel.Normal, new Vector2(1.5f, 1f), TestFeel.StepsPerSecond);

        for (int round = 0; round < 1500; round++)
        {
            Vector2 velocity = new(random.Next(-30, 31), random.Next(-30, 31));
            bool isCarried = random.Next(2) == 0;
            float direction = random.Next(-1, 2);

            for (int step = random.Next(1, 20); step > 0; step--)
            {
                if (isCarried)
                {
                    character.Glide(velocity);
                }
                else
                {
                    character.Step(new PlatformerInput(direction, step == 5, step > 2, 0f));
                }

                Assert.False(GroundCheck.IsInsideGround(map, 0.625f, 1.875f, character.Feet), $"It is inside the ground at {character.Feet}.");
            }
        }
    }

    [Fact]
    public void RunningAndGlidingMakeNoGarbage()
    {
        PlatformerCharacter character = Create(5f, 1f);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 2000; step++)
            {
                if (step % 100 < 20)
                {
                    character.Glide(new Vector2(step % 200 < 100 ? 9f : -9f, 4f));
                }
                else
                {
                    character.Step(new PlatformerInput(step % 200 < 100 ? 1f : -1f, step % 50 == 0, step % 50 < 9, 0f));
                }
            }
        });
    }

    private static PlatformerCharacter Create(float x, float y)
    {
        return new PlatformerCharacter(Hall, TestFeel.Normal, new Vector2(x, y), TestFeel.StepsPerSecond);
    }

    private static void Glide(PlatformerCharacter character, Vector2 velocity, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            character.Glide(velocity);
        }
    }

    private static void StepUntilOnGround(PlatformerCharacter character)
    {
        for (int step = 0; step < 300 && !character.IsOnGround; step++)
        {
            character.Step(default);
        }

        Assert.True(character.IsOnGround);
    }

    private sealed class NearlyEqual : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 one, Vector2 other)
        {
            return Vector2.Distance(one, other) <= Tolerance;
        }

        public int GetHashCode(Vector2 place)
        {
            return 0;
        }
    }
}
