// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.TopDown.Tests;

/// <summary>Walls stop somebody who walks, but nothing else does.</summary>
public sealed class WalkerCollisionTests
{
    private const float StepSeconds = 1f / TestWalk.StepsPerSecond;

    public static TheoryData<float, float> Boxes { get; } = new()
    {
        { 0.25f, 0.25f },
        { 0.625f, 0.375f },
        { 1f, 1f },
        { 1.75f, 1f },
        { 2.5f, 1.5f },
    };

    /// <summary>
    /// The player changes the direction again and again. The place is compared with the walls by another calculation, and a line of
    /// small steps between two places shows that nothing was jumped over.
    /// </summary>
    [Theory]
    [MemberData(nameof(Boxes))]
    public void NobodyWalksIntoOrThroughAWall(float width, float height)
    {
        Random random = new(Seed: 35);

        foreach (float tilesPerSecond in new[] { 1f, 6f, 45f })
        {
            for (int walk = 0; walk < 8; walk++)
            {
                TileMap map = CreateRandomMap(random, solidShare: width > 1f ? 0.06 : 0.22, width, height);
                Walker walker = new(map, CreateSettings(width, height, tilesPerSecond), new Vector2(3f, 0f), TestWalk.StepsPerSecond);
                Assert.True(walker.IsFree);
                Vector2 steering = Vector2.Zero;

                for (int step = 0; step < 600; step++)
                {
                    steering = step % 12 == 0 ? ChooseSteering(random) : steering;
                    walker.Step(steering);

                    Assert.False(
                        GroundCheck.IsInsideGround(map, width, height, walker.Feet), $"At {walker.Feet} the box is in a wall.");
                    Assert.True(
                        MathF.Abs(walker.Feet.X - walker.PreviousFeet.X) + MathF.Abs(walker.Feet.Y - walker.PreviousFeet.Y)
                            <= (tilesPerSecond * StepSeconds * 1.4143f) + (4f * TileBox.SmallestMove),
                        "The step was too long.");
                }
            }
        }
    }

    /// <summary>One tile of wall at any height of the way must stop even somebody who goes several tiles in each step.</summary>
    [Theory]
    [MemberData(nameof(Boxes))]
    public void AThinWallStopsAnySpeed(float width, float height)
    {
        string[] rows = [.. Enumerable.Repeat("..........#..........", 12)];

        foreach (float tilesPerSecond in new[] { 3f, 60f, 100f })
        {
            for (int degrees = -80; degrees <= 80; degrees += 10)
            {
                (float sine, float cosine) = MathF.SinCos(degrees * MathF.PI / 180f);
                Walker walker = new(
                    TestWalk.ReadMap(rows), CreateSettings(width, height, tilesPerSecond), new Vector2(3f, 5f), TestWalk.StepsPerSecond);

                Walk(walker, new Vector2(cosine, sine), 1200);

                Assert.Equal(10f - (width / 2f), walker.Feet.X);
            }
        }
    }

    /// <summary>Along a wall the speed is the part of the steering that goes along it, over every join between two tiles.</summary>
    [Theory]
    [MemberData(nameof(Boxes))]
    public void SomeoneSlidesAlongAWallWithoutCatching(float width, float height)
    {
        TileMap below = TestWalk.ReadMap([.. Enumerable.Repeat(new string('.', 60), 5), new string('#', 60)]);
        TileMap atRight = TestWalk.ReadMap([.. Enumerable.Repeat(".....#", 60)]);
        WalkSettings settings = CreateSettings(width, height, 6f) with { SecondsToFullSpeed = 0f };

        foreach (float degrees in new[] { 1f, 20f, 45f, 70f, 85f })
        {
            (float across, float along) = MathF.SinCos(degrees * MathF.PI / 180f);
            Walker alongRow = new(below, settings, new Vector2(3f, 1f), TestWalk.StepsPerSecond);
            Walker alongColumn = new(atRight, settings, new Vector2(5f - (width / 2f), 2f), TestWalk.StepsPerSecond);

            for (int step = 1; step <= 400; step++)
            {
                alongRow.Step(new Vector2(along, -across));
                alongColumn.Step(new Vector2(across, along));
                float expected = along * settings.TilesPerSecond * step * StepSeconds;

                Assert.Equal(3f + expected, alongRow.Feet.X, tolerance: 0.01f);
                Assert.Equal(2f + expected, alongColumn.Feet.Y, tolerance: 0.01f);
                Assert.Equal((1f, 5f - (width / 2f)), (alongRow.Feet.Y, alongColumn.Feet.X));
            }
        }
    }

    /// <summary>
    /// Stairs of walls have a corner at every tile. Somebody who leans against them at an angle goes on in every step, whether
    /// the stairs are on the left or the right.
    /// </summary>
    [Theory]
    [MemberData(nameof(Boxes))]
    public void NothingCatchesOnStairsOfWalls(float width, float height)
    {
        const int Size = 30;
        string[] rows = [.. Enumerable.Range(0, Size).Select(row => new string('.', Size - 1 - row) + new string('#', row + 1))];
        WalkSettings settings = CreateSettings(width, height, 6f);

        foreach (float up in new[] { 0.5f, 0.75f, 1f, 1.5f })
        {
            AssertNeverStands(new Vector2(2f, 5f), new Vector2(1f, up), walker => walker.Feet.Y > 20f);
            AssertNeverStands(new Vector2(17f, 20f), new Vector2(-up, -1f), walker => walker.Feet.X < 2f);
        }

        void AssertNeverStands(Vector2 start, Vector2 steering, Predicate<Walker> hasArrived)
        {
            Walker walker = new(TestWalk.ReadMap(rows), settings, start, TestWalk.StepsPerSecond);
            Assert.True(walker.IsFree);

            for (int step = 0; step < 1200 && !hasArrived(walker); step++)
            {
                walker.Step(steering);
                Assert.True(walker.Feet != walker.PreviousFeet, $"The walker stands still at {walker.Feet}.");
            }

            Assert.True(hasArrived(walker));
        }
    }

    /// <summary>The end of a wall is in the way by less than the help reaches, so the walker gets around it, on either side.</summary>
    [Theory]
    [MemberData(nameof(Boxes))]
    public void SomeoneWhoWalksStraightGetsAroundACorner(float width, float height)
    {
        const float InTheWay = 0.2f;
        TileMap map = TestWalk.ReadMap(CreateRowsWithBlock());
        WalkSettings settings = CreateSettings(width, height, 6f);
        float halfWidth = width / 2f;

        AssertPasses(new Vector2(9f - halfWidth + InTheWay, 5f), Vector2.UnitY, walker => walker.Feet.Y > 12f);
        AssertPasses(new Vector2(12f + halfWidth - InTheWay, 5f), Vector2.UnitY, walker => walker.Feet.Y > 12f);
        AssertPasses(new Vector2(9f - halfWidth + InTheWay, 15f), -Vector2.UnitY, walker => walker.Feet.Y < 6f);
        AssertPasses(new Vector2(5f, 9f - height + InTheWay), Vector2.UnitX, walker => walker.Feet.X > 15f);
        AssertPasses(new Vector2(5f, 12f - InTheWay), Vector2.UnitX, walker => walker.Feet.X > 15f);
        AssertPasses(new Vector2(16f, 12f - InTheWay), -Vector2.UnitX, walker => walker.Feet.X < 6f);

        void AssertPasses(Vector2 start, Vector2 steering, Predicate<Walker> hasPassed)
        {
            Walker walker = new(map, settings, start, TestWalk.StepsPerSecond);
            Assert.True(walker.IsFree);
            float longestStep = 0f;

            for (int step = 0; step < 240 && !hasPassed(walker); step++)
            {
                walker.Step(steering);
                float way = MathF.Abs(walker.Feet.X - walker.PreviousFeet.X) + MathF.Abs(walker.Feet.Y - walker.PreviousFeet.Y);
                longestStep = MathF.Max(longestStep, way);
            }

            Assert.True(hasPassed(walker), $"From {start} to {steering} the walker got only to {walker.Feet}.");

            // The way around is a walk and not a jump.
            Assert.InRange(longestStep, 0f, (settings.TilesPerSecond * StepSeconds) + (2f * TileBox.SmallestMove));
        }
    }

    [Theory]
    [InlineData(0.3f, 0f, 0.25f)]
    [InlineData(0.2f, 0f, 0f)]
    [InlineData(0.2f, 0.3f, 0.25f)]
    public void AWallStopsWhenTheHelpDoesNotCount(float inTheWay, float lean, float tilesAside)
    {
        WalkSettings settings = TestWalk.Usual with { CornerHelp = new CornerHelp { TilesAside = tilesAside, MostLean = 0.25f } };
        float halfWidth = settings.Box.TilesWide / 2f;
        Walker walker = new(
            TestWalk.ReadMap(CreateRowsWithBlock()), settings, new Vector2(9f - halfWidth + inTheWay, 5f), TestWalk.StepsPerSecond);

        // Someone who leans toward the middle of the block wants to go there, and not around it.
        Walk(walker, new Vector2(lean, 1f), 60);

        Assert.Equal(9f - settings.Box.TilesHigh, walker.Feet.Y);
    }

    /// <summary>A way that is one tile wide can be entered by somebody who does not aim exactly, and left again.</summary>
    [Fact]
    public void ANarrowDoorIsEasyToEnter()
    {
        TileMap map = TestWalk.ReadMap(
            ".........",
            ".........",
            "####.####",
            "####.####",
            ".........",
            ".........");

        foreach (float x in new[] { 4.1f, 4.3f, 4.5f, 4.7f, 4.9f })
        {
            Walker walker = new(map, TestWalk.Usual, new Vector2(x, 0f), TestWalk.StepsPerSecond);
            Walk(walker, Vector2.UnitY, 80);
            Assert.True(walker.Feet.Y > 4f, $"From {x} the walker got only to {walker.Feet}.");
        }
    }

    [Fact]
    public void SomeoneInACornerStandsStillAndLeavesItAtOnce()
    {
        Walker walker = new(TestWalk.CreateField(6, 6), TestWalk.Usual, new Vector2(3f, 3f), TestWalk.StepsPerSecond);
        Vector2 corner = new(6f - 0.3125f, 6f - 0.375f);

        Walk(walker, new Vector2(1f, 1f), 120);
        Assert.Equal((corner, corner), (walker.Feet, walker.PreviousFeet));

        // One step takes the speed away, and the next one goes.
        Walk(walker, new Vector2(-1f, -1f), 2);
        Assert.True(walker.Feet.X < corner.X && walker.Feet.Y < corner.Y);
    }

    /// <summary>At the end of a wall the way that it stopped is free at once, without speeding up again.</summary>
    [Fact]
    public void TheEndOfAWallCostsNoSpeed()
    {
        TileMap map = TestWalk.ReadMap([.. Enumerable.Repeat("..........", 6), .. Enumerable.Repeat("....#.....", 6)]);
        Walker walker = new(map, TestWalk.Usual, new Vector2(3f, 1f), TestWalk.StepsPerSecond);
        float usualStep = TestWalk.Usual.TilesPerSecond * StepSeconds / MathF.Sqrt(2f);

        while (walker.Feet.X <= 4f - 0.3125f)
        {
            walker.Step(new Vector2(1f, 1f));
        }

        walker.Step(new Vector2(1f, 1f));
        Assert.Equal(usualStep, walker.Feet.X - walker.PreviousFeet.X, tolerance: 2f * TileBox.SmallestMove);
    }

    private static WalkSettings CreateSettings(float width, float height, float tilesPerSecond)
    {
        return TestWalk.Usual with
        {
            Box = new BoxSize { TilesWide = width, TilesHigh = height },
            TilesPerSecond = tilesPerSecond,
        };
    }

    /// <summary>A field with a block of 3 by 3 tiles, whose lower left corner is at 9, 9.</summary>
    private static string[] CreateRowsWithBlock()
    {
        return [.. Enumerable.Range(0, 21).Select(row => row is >= 9 and < 12 ? ".........###........." : new string('.', 21))];
    }

    private static TileMap CreateRandomMap(Random random, double solidShare, float width, float height)
    {
        const int Size = 24;
        TileShape[,] shapes = new TileShape[Size, Size];

        for (int column = 0; column < Size; column++)
        {
            for (int row = 0; row < Size; row++)
            {
                bool isAtStart = MathF.Abs(column + 0.5f - 3f) < (width / 2f) + 0.5f && row < height;
                shapes[column, row] = !isAtStart && random.NextDouble() < solidShare ? TileShape.Solid : TileShape.Empty;
            }
        }

        return new TileMap(shapes) { IsSolidAboveAndBelow = true };
    }

    /// <summary>A key, two keys, or a stick at any angle.</summary>
    private static Vector2 ChooseSteering(Random random)
    {
        if (random.Next(2) == 0)
        {
            return new Vector2(random.Next(-1, 2), random.Next(-1, 2));
        }

        (float sine, float cosine) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        return new Vector2(cosine, sine) * random.NextSingle();
    }

    private static void Walk(Walker walker, Vector2 steering, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            walker.Step(steering);
        }
    }
}
