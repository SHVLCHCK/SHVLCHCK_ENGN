// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class RiverTests
{
    /// <summary>It flows to the right, gets narrow, and falls 2 units at X = 20.</summary>
    private static readonly RiverPoint[] Points =
    [
        new RiverPoint(new Vector3(0f, 3f, 0f), 6f),
        new RiverPoint(new Vector3(10f, 3f, 0f), 3f),
        new RiverPoint(new Vector3(20f, 3f, 0f), 6f) { Fall = 2f },
        new RiverPoint(new Vector3(40f, 1f, 0f), 6f),
    ];

    private readonly River river = new(Points);

    [Fact]
    public void ItIsFasterInTheMiddleAndInNarrowPlaces()
    {
        float middle = FindSpeed(new Vector2(3f, 0f));
        float nearBank = FindSpeed(new Vector2(3f, 2.2f));
        float narrow = FindSpeed(new Vector2(10f, 0f));

        Assert.True(middle > nearBank * 1.5f, $"{middle} and {nearBank}");
        Assert.True(narrow > middle * 1.5f, $"{narrow} and {middle}");
        Assert.True(nearBank > 0.1f);
    }

    /// <summary>As much water leaves each place as comes to it, so the speed times the width is the same everywhere.</summary>
    [Fact]
    public void TheSameWaterGoesThroughEachPlace()
    {
        Assert.Equal(AddUp(2f), AddUp(10f), 0.15f);
        Assert.Equal(AddUp(2f), AddUp(35f), 0.15f);

        float AddUp(float x)
        {
            const float Way = 0.01f;
            float sum = 0f;

            for (float z = -4f; z < 4f; z += Way)
            {
                sum += (river.FindPoint(new Vector2(x, z))?.Velocity.X ?? 0f) * Way;
            }

            return sum;
        }
    }

    [Fact]
    public void AFallHasTwoHeightsAtOnePlace()
    {
        Assert.Equal(3f, river.FindPoint(new Vector2(19.9f, 0f))!.Value.Height, 0.001f);
        Assert.Equal(1f, river.FindPoint(new Vector2(20.1f, 0f))!.Value.Height, 0.001f);
        Assert.Equal(40f, river.Length, 0.1f);
        Assert.Equal(3f, river.GetPlace(20f).Position.Y, 0.001f);
        Assert.Equal(1f, river.GetPlace(20.5f).Position.Y, 0.001f);
    }

    [Fact]
    public void BesideTheRiverThereIsNoWater()
    {
        Assert.Null(river.FindPoint(new Vector2(3f, 4f)));
        Assert.Null(river.FindPoint(new Vector2(-2f, 0f)));
        Assert.Null(river.FindPoint(new Vector2(42f, 0f)));
        Assert.False(river.IsWater(new Vector2(3f, 4f)));
        Assert.True(river.IsWater(new Vector2(3f, 1f)));
    }

    [Fact]
    public void TheWaterGoesAroundARockAndIsQuietBehindIt()
    {
        River withRock = new(Points, [new RiverRock(new Vector2(30f, 0f), 0.6f)]);

        Assert.False(withRock.IsWater(new Vector2(30f, 0.3f)));
        Assert.Equal(Vector3.Zero, withRock.FindPoint(new Vector2(30f, 0.3f))!.Value.Velocity);

        // In front of the rock it stops, at its sides it is fast, and behind it slow.
        float open = river.FindPoint(new Vector2(30f, 0.7f))!.Value.Velocity.X;
        Assert.True(withRock.FindPoint(new Vector2(29.35f, 0f))!.Value.Velocity.X < open * 0.3f);
        Assert.True(withRock.FindPoint(new Vector2(30f, 0.7f))!.Value.Velocity.X > open * 1.4f);
        Assert.True(withRock.FindPoint(new Vector2(31.5f, 0f))!.Value.Velocity.X < open * 0.5f);

        // Beside the front of the rock, the water goes to the side.
        Assert.True(withRock.FindPoint(new Vector2(29.5f, 0.5f))!.Value.Velocity.Z > 0.1f);
    }

    /// <summary>The mesh has the way of the water in its texture coordinates and the foam in its red.</summary>
    [Fact]
    public void TheSurfaceHasTheSameWaterAsTheCode()
    {
        River withRock = new(Points, [new RiverRock(new Vector2(30f, 0f), 0.6f)]) { Speed = 1f };
        MeshData surface = withRock.CreateSurface(0.25f);
        int compared = 0;

        foreach (ref readonly MeshVertex vertex in surface.Vertices)
        {
            Vector2 place = new(vertex.Position.X, vertex.Position.Z);

            // At the fall and at the banks, the code finds the other side.
            if (MathF.Abs(place.X - 20f) < 0.1f || withRock.FindPoint(place * new Vector2(1f, 0.99f)) is not WaterPoint point)
            {
                continue;
            }

            compared++;
            Assert.Equal(vertex.Position.Y, point.Height, 0.01f);
            Assert.True(Vector2.Distance(vertex.TextureCoordinates, new Vector2(point.Velocity.X, point.Velocity.Z)) < 0.2f);
        }

        Assert.True(compared > 2000);
        Assert.True(FindFoam(31.2f, 0f) > 0.5f, "There is foam behind the rock.");
        Assert.True(FindFoam(20.5f, 0f) > 0.7f, "There is foam below the fall.");
        Assert.True(FindFoam(5f, 0f) < 0.05f, "There is none in the middle of a quiet river.");

        float FindFoam(float x, float z)
        {
            MeshVertex nearest = surface.Vertices.ToArray().MinBy(
                vertex => vertex.Position.X < 20.05f && x > 20f ? 1000f : Vector2.Distance(new Vector2(vertex.Position.X, vertex.Position.Z), new Vector2(x, z)));
            return nearest.Color.Red;
        }
    }

    /// <summary>A triangle that is seen from above has its corners counterclockwise.</summary>
    [Fact]
    public void AllTrianglesOfTheSurfaceFaceUp()
    {
        MeshData surface = new River(
            [
                new RiverPoint(new Vector3(0f, 1f, 0f), 2f), new RiverPoint(new Vector3(6f, 0.8f, -5f), 2f),
                new RiverPoint(new Vector3(1f, 0.5f, -11f), 3f),
            ]).CreateSurface();

        for (int index = 0; index < surface.Indices.Length; index += 3)
        {
            Vector3 first = surface.Vertices[surface.Indices[index]].Position;
            Vector3 second = surface.Vertices[surface.Indices[index + 1]].Position;
            Vector3 third = surface.Vertices[surface.Indices[index + 2]].Position;
            Assert.True(Vector3.Cross(second - first, third - first).Y > 0f);
        }
    }

    [Fact]
    public void ImpossibleRiversAreRefused()
    {
        RiverPoint start = new(Vector3.Zero, 2f);
        Assert.Throws<ArgumentException>(() => new River([start]));
        Assert.Contains("upward", Assert.Throws<ArgumentException>(
            () => new River([start, new RiverPoint(new Vector3(5f, 1f, 0f), 2f)])).Message, StringComparison.Ordinal);
        Assert.Contains("upward", Assert.Throws<ArgumentException>(
            () => new River([start with { Fall = 1f }, new RiverPoint(new Vector3(5f, -0.5f, 0f), 2f)])).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => new River([start, start]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new River([start with { Width = 0f }, new RiverPoint(Vector3.UnitX, 2f)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new River([start, new RiverPoint(Vector3.UnitX, 2f)], [new RiverRock(Vector2.Zero, 0f)]));
        Assert.Throws<ArgumentException>(() => river.CreateSurface(0.0001f));
    }

    [Fact]
    public void FindingWaterMakesNoGarbage()
    {
        GarbageCheck.AssertMakesNone(() => river.FindPoint(new Vector2(25f, 1f)));
    }

    private float FindSpeed(Vector2 place)
    {
        return river.FindPoint(place)!.Value.Velocity.Length();
    }
}
