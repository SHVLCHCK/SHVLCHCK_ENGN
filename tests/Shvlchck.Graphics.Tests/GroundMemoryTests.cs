// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class GroundMemoryTests
{
    private const float StepSeconds = 1f / 60f;

    /// <summary>In the front part of the foot below, where the ball of the foot presses.</summary>
    private static readonly Vector2 BelowTheSole = new(1f, 2.06f);

    [Fact]
    public void AMarkIsWhereTheFootWas()
    {
        GroundMemory memory = new();
        memory.Press(CreateFoot());

        Assert.InRange(memory.Find(BelowTheSole).Depth, 0.045f, 0.05f);
        Assert.Equal(0f, memory.Find(BelowTheSole).Rise);
        Assert.Equal(default, memory.Find(new Vector2(1f, 3f)));
        Assert.Equal(default, memory.Find(new Vector2(1.5f, 2f)));
        Assert.Equal(default, memory.Find(new Vector2(500f, 2f)));
    }

    [Fact]
    public void TheToesPointWhereTheFootGoes()
    {
        GroundMemory memory = new();
        memory.Press(GroundPress.Foot(Vector2.Zero, Vector2.UnitX, length: 0.6f, isLeft: true));

        Assert.True(memory.Find(new Vector2(0.25f, 0f)).Depth > 0.02f);
        Assert.True(memory.Find(new Vector2(-0.25f, 0f)).Depth > 0.02f);
        Assert.Equal(0f, memory.Find(new Vector2(0f, 0.25f)).Depth);
    }

    [Fact]
    public void ALeftFootIsTheMirrorOfARightOne()
    {
        GroundPress left = GroundPress.Foot(Vector2.Zero, Vector2.UnitY, length: 1f, isLeft: true);
        GroundPress right = GroundPress.Foot(Vector2.Zero, Vector2.UnitY, length: 1f, isLeft: false);
        Vector2 place = new(0.13f, -0.1f);

        Assert.Equal(left.FindDistance(place), right.FindDistance(place with { X = -place.X }), 0.0001f);
        Assert.NotEqual(left.FindDistance(place), right.FindDistance(place), 0.0001f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.2f)]
    [InlineData(1f)]
    public void TheGroundRisesBesideAMark(float edge)
    {
        GroundMemory memory = new() { Edge = edge };
        memory.Press(GroundPress.Round(Vector2.Zero, Vector2.Zero, radius: 0.3f) with { Depth = 0.1f });

        float highest = Enumerable.Range(0, 40).Max(cell => memory.Find(new Vector2(0.3f + (cell * 0.01f), 0f)).Rise);
        Assert.InRange(highest, edge * 0.04f, edge * 0.11f);
        Assert.Equal(0f, memory.Find(new Vector2(0.45f, 0f)).Rise, 0.0001f);
    }

    [Fact]
    public void PressingTwiceIsNotDeeperThanAllowed()
    {
        GroundMemory memory = new() { MostDepth = 0.08f };
        memory.Press(CreateFoot());
        float once = memory.Find(BelowTheSole).Depth;
        memory.Press(CreateFoot());
        Assert.Equal(once, memory.Find(BelowTheSole).Depth);

        memory.Press(CreateFoot() with { Depth = 5f });
        Assert.InRange(memory.Find(BelowTheSole).Depth, once + 0.01f, 0.08f);
    }

    /// <summary>The square goes along with somebody who walks, and the marks stay exactly where and how they were.</summary>
    [Fact]
    public void MarksStayAsTheyAreWhenTheSquareMoves()
    {
        GroundMemory memory = new(reach: 4f);
        memory.Press(CreateFoot());
        memory.Press(GroundPress.Wheel(new Vector2(-1f, 0f), new Vector2(2f, 1f), width: 0.2f));
        GroundMark[] before = FindMarks(memory);

        for (int step = 0; step <= 100; step++)
        {
            memory.Follow(new Vector2(step * 0.017f, step * -0.013f));
            Assert.Equal(before, FindMarks(memory));
        }
    }

    [Fact]
    public void WhatLeavesTheSquareIsForgotten()
    {
        GroundMemory memory = new(reach: 4f);
        memory.Press(CreateFoot());
        memory.Stir(BelowTheSole, Vector2.UnitX, radius: 0.5f);
        memory.Follow(new Vector2(200f, -300f));
        Assert.Equal(default, memory.Find(BelowTheSole));

        // The rooms of the old tiles belong to other places now, and those are clean.
        Assert.True(memory.Dents.IsEmpty);
        Assert.True(memory.Grass.IsEmpty);
        memory.Follow(Vector2.Zero);
        Assert.Equal(default, memory.Find(BelowTheSole));
    }

    [Fact]
    public void AMarkFillsUpInItsTime()
    {
        GroundMemory memory = new() { SecondsToFill = 2f };
        memory.Press(CreateFoot());
        float fresh = memory.Find(BelowTheSole).Depth;

        Advance(memory, seconds: 1f);
        Assert.Equal(fresh / 2f, memory.Find(BelowTheSole).Depth, 0.001f);
        Assert.False(memory.Dents.IsEmpty);

        Advance(memory, seconds: 1.2f);
        Assert.Equal(0f, memory.Find(BelowTheSole).Depth);
        Assert.True(memory.Dents.IsEmpty);
    }

    [Fact]
    public void ANewMarkBesideAnOldOneHasItsWholeTime()
    {
        GroundMemory memory = new() { SecondsToFill = 2f };
        memory.Press(CreateFoot());
        Advance(memory, seconds: 1.5f);
        Vector2 beside = new(0.3f, 0f);
        memory.Press(GroundPress.Foot(new Vector2(1.3f, 2f), Vector2.UnitY, length: 0.3f, isLeft: true));
        Advance(memory, seconds: 1f);

        Assert.Equal(0f, memory.Find(BelowTheSole).Depth);
        Assert.InRange(memory.Find(BelowTheSole + beside).Depth, 0.02f, 0.03f);
    }

    [Fact]
    public void WithoutATimeAMarkStays()
    {
        GroundMemory memory = new() { SecondsToRise = null };
        memory.Press(CreateFoot());
        GroundMark fresh = memory.Find(BelowTheSole);
        long change = memory.Dents.LastChange;

        Advance(memory, seconds: 100f);

        Assert.Equal(fresh, memory.Find(BelowTheSole));
        Assert.Equal(change, memory.Dents.LastChange);
    }

    [Fact]
    public void GrassLiesInTheDirectionOfTheMovementAndGetsUpSlowly()
    {
        GroundMemory memory = new() { SecondsToRise = 10f };
        memory.Press(GroundPress.Round(new Vector2(-1f, 0f), new Vector2(1f, 0f), radius: 0.3f) with { Depth = 0f });
        Vector2 fresh = memory.Find(Vector2.Zero).Trodden;

        Assert.InRange(fresh.X, 0.85f, 1f);
        Assert.InRange(fresh.Length(), 0.95f, 1.0001f);
        Assert.Equal(0f, memory.Find(Vector2.Zero).Depth);

        // It lies still at first.
        Advance(memory, seconds: 3f);
        Assert.Equal(fresh.X, memory.Find(Vector2.Zero).Trodden.X, 0.001f);

        Advance(memory, seconds: 4f);
        Assert.InRange(memory.Find(Vector2.Zero).Trodden.Length(), 0.2f, 0.8f);

        Advance(memory, seconds: 3.2f);
        Assert.Equal(Vector2.Zero, memory.Find(Vector2.Zero).Trodden);
        Assert.True(memory.Grass.IsEmpty);
    }

    [Fact]
    public void GrassFallsToAllSidesUnderSomethingThatOnlyComesDown()
    {
        GroundMemory memory = new();
        memory.Press(GroundPress.Round(Vector2.Zero, Vector2.Zero, radius: 0.6f));

        Assert.True(memory.Find(new Vector2(0.4f, 0f)).Trodden.X > 0.8f);
        Assert.True(memory.Find(new Vector2(-0.4f, 0f)).Trodden.X < -0.8f);
        Assert.True(memory.Find(new Vector2(0f, 0.4f)).Trodden.Y > 0.8f);
    }

    [Fact]
    public void TheLastOneDecidesWhereTheGrassLiesTo()
    {
        GroundMemory memory = new();
        memory.Press(GroundPress.Round(new Vector2(-1f, 0f), new Vector2(1f, 0f), radius: 0.3f));
        memory.Press(GroundPress.Round(new Vector2(1f, 0f), new Vector2(-1f, 0f), radius: 0.3f));

        Assert.True(memory.Find(Vector2.Zero).Trodden.X < -0.85f);
    }

    [Fact]
    public void FogOpensWhereSomebodyWalksAndCloses()
    {
        GroundMemory memory = new() { SecondsToClose = 4f };
        Vector2 place = Vector2.Zero;

        for (int step = 0; step < 60; step++)
        {
            memory.Stir(place, new Vector2(1.5f, 0f), radius: 0.8f);
            memory.Step(StepSeconds);
            place += new Vector2(1.5f * StepSeconds, 0f);
        }

        float here = memory.Find(place).Stirred;
        float behind = memory.Find(Vector2.Zero).Stirred;
        Assert.True(here > 0.9f, $"It is only {here} open.");
        Assert.InRange(behind, 0.1f, here - 0.1f);
        Assert.Equal(0f, memory.Find(new Vector2(0f, 4f)).Stirred);

        Advance(memory, seconds: 5f);
        Assert.Equal(0f, memory.Find(place).Stirred);
        Assert.True(memory.IsEmpty);
    }

    [Fact]
    public void TheSameCallsGiveTheSameMarks()
    {
        Assert.Equal(WalkAndRemember(), WalkAndRemember());
    }

    [Fact]
    public void ClearForgetsEverything()
    {
        GroundMemory memory = new();
        Walk(memory, steps: 60);
        Assert.False(memory.IsEmpty);

        memory.Clear();

        Assert.True(memory.Dents.IsEmpty);
        Assert.True(memory.Grass.IsEmpty);
        Assert.Equal(default, memory.Find(new Vector2(0.3f, 0f)));
    }

    [Fact]
    public void ItMakesNoGarbage()
    {
        GroundMemory memory = new() { SecondsToFill = 1f };
        Walk(memory, steps: 120);

        GarbageCheck.AssertMakesNone(() => Walk(memory, steps: 240));
    }

    [Fact]
    public void ItSaysWhatIsWrong()
    {
        GroundMemory memory = new();

        Assert.Contains("larger cells", Assert.Throws<ArgumentException>(() => new GroundMemory(reach: 50f)).Message, StringComparison.Ordinal);
        Assert.Contains("GroundPress.Foot", Assert.Throws<ArgumentException>(() => memory.Press(default)).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => memory.SecondsToFill = 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => memory.Edge = 1.5f);
        Assert.ThrowsAny<ArgumentException>(() => memory.Press(CreateFoot() with { Flattens = 2f }));
        Assert.ThrowsAny<ArgumentException>(() => memory.Follow(new Vector2(float.NaN, 0f)));
        Assert.ThrowsAny<ArgumentException>(() => memory.Step(-1f));
    }

    [Fact]
    public void ItReachesAsFarAsTheDescriptionSays()
    {
        GroundMemory memory = new(reach: 12f);
        Vector2 atTheEdge = new(11.9f, -11.9f);
        memory.Press(GroundPress.Round(atTheEdge, atTheEdge, radius: 0.3f));

        Assert.True(memory.Find(atTheEdge).Depth > 0f);
        Assert.Throws<ArgumentException>(() => new GroundMemory(reach: 12.1f));
    }

    private static GroundPress CreateFoot()
    {
        return GroundPress.Foot(new Vector2(1f, 2f), Vector2.UnitY, length: 0.3f, isLeft: false);
    }

    private static void Advance(GroundMemory memory, float seconds)
    {
        for (int step = 0; step < (int)MathF.Round(seconds / StepSeconds); step++)
        {
            memory.Step(StepSeconds);
        }
    }

    private static GroundMark[] FindMarks(GroundMemory memory)
    {
        GroundMark[] marks = new GroundMark[60 * 60];

        for (int index = 0; index < marks.Length; index++)
        {
            marks[index] = memory.Find(new Vector2((index % 60 * 0.05f) - 1f, (index / 60 * 0.05f) - 0.5f));
        }

        return marks;
    }

    private static void Walk(GroundMemory memory, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            Vector2 place = new(step * 0.025f, 0f);
            memory.Follow(place);
            memory.Stir(place, new Vector2(1.5f, 0f), radius: 0.8f);

            if (step % 25 == 0)
            {
                memory.Press(GroundPress.Foot(place, Vector2.UnitX, length: 0.3f, isLeft: step % 50 == 0));
            }

            memory.Step(StepSeconds);
        }
    }

    private static HalfVector2[] WalkAndRemember()
    {
        GroundMemory memory = new(reach: 4f) { SecondsToFill = 3f };
        Walk(memory, steps: 200);
        int length = DentLayer.CellsPerTile * DentLayer.CellsPerTile;
        HalfVector2[] cells = new HalfVector2[length * memory.Dents.Grid.Area.TileCount];

        for (int tile = 0; tile < memory.Dents.Grid.Area.TileCount; tile++)
        {
            memory.Dents.WriteTile(tile, cells.AsSpan(tile * length, length));
        }

        Assert.Contains(cells, cell => cell != default);
        return cells;
    }
}
