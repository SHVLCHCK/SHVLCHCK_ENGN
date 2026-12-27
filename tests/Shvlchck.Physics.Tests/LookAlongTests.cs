// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics.Tests;

public sealed class LookAlongTests
{
    private static readonly SurfaceMaterial Stone = Ground.CreateMaterial(friction: 0.8f);

    [Fact]
    public void LookingDownFindsTheGroundAndHowFarItIs()
    {
        PhysicsWorld world = CreateWorld(Ground.CreateFlat(10f, 4, Stone));

        LineHit? hit = world.LookAlong(new Vector3(1.3f, 3f, -2.1f), new Vector3(0f, -5f, 0f), 4f);

        Assert.NotNull(hit);
        Assert.Equal(new Vector3(1.3f, 0f, -2.1f), hit.Value.Position);
        Assert.Equal(Vector3.UnitY, hit.Value.Normal);
        Assert.Equal(3f, hit.Value.Distance);
        Assert.Same(Stone, hit.Value.Material);
        Assert.Null(hit.Value.MovingSurface);
    }

    [Theory]
    [InlineData(2.99f, false)]
    [InlineData(3.01f, true)]
    public void NothingIsFoundThatIsFartherThanTheLineIsLong(float distance, bool isFound)
    {
        PhysicsWorld world = CreateWorld(Ground.CreateFlat(10f, 4, Stone));

        Assert.Equal(isFound, world.LookAlong(new Vector3(1f, 3f, 1f), -Vector3.UnitY, distance) is not null);
    }

    [Fact]
    public void TheBackOfASurfaceCannotBeSeen()
    {
        PhysicsWorld world = CreateWorld(Ground.CreateFlat(10f, 4, Stone));

        Assert.Null(world.LookAlong(new Vector3(1f, -3f, 1f), Vector3.UnitY, 10f));
    }

    [Fact]
    public void TheNearestSurfaceCountsHoweverTheyWereAdded()
    {
        PhysicsWorld world = CreateWorld(Ground.CreateFlat(10f, 4, Stone));
        MovingSurface platform = new(Ground.CreateFlat(2f, 1, Stone), new Vector3(5f, 1f, 5f));
        world.Add(platform);

        LineHit? onPlatform = world.LookAlong(new Vector3(5f, 3f, 5f), -Vector3.UnitY, 10f);
        LineHit? besideIt = world.LookAlong(new Vector3(0f, 3f, 0f), -Vector3.UnitY, 10f);

        Assert.Same(platform, onPlatform!.Value.MovingSurface);
        Assert.Equal(2f, onPlatform.Value.Distance);
        Assert.Null(besideIt!.Value.MovingSurface);
    }

    /// <summary>A wheel that looks exactly through the seam between two triangles must not fall into the ground.</summary>
    [Fact]
    public void NoLineSlipsThroughASeamOrACorner()
    {
        // The heights make every triangle face another way, so that rounding is different on both sides of each seam.
        float[] lines = Ground.CreateLines(-7.3f, 8.1f, 23);
        PhysicsWorld world = CreateWorld(Ground.CreateGrid(lines, lines, GetHeight, Stone));

        for (int column = 1; column < lines.Length - 2; column++)
        {
            for (int row = 1; row < lines.Length - 2; row++)
            {
                Vector3 corner = GetCorner(column, row);

                foreach (Vector3 neighbor in new[] { GetCorner(column + 1, row), GetCorner(column, row + 1), GetCorner(column + 1, row + 1) })
                {
                    for (int part = 0; part <= 8; part++)
                    {
                        Vector3 place = corner + ((neighbor - corner) * part / 8f);
                        Assert.NotNull(world.LookAlong(place + (Vector3.UnitY * 2f), -Vector3.UnitY, 5f));
                        Assert.NotNull(world.LookAlong(place + new Vector3(0.7f, 2f, -0.4f), new Vector3(-0.7f, -2f, 0.4f), 5f));
                    }
                }
            }
        }

        Vector3 GetCorner(int column, int row)
        {
            return new Vector3(lines[column], GetHeight(column, row), lines[row]);
        }

        static float GetHeight(int column, int row)
        {
            return ((column * 7) + (row * 13)) % 5 * 0.07f;
        }
    }

    /// <summary>Looks in thousands of directions, and compares each result with a slow look at every triangle.</summary>
    [Fact]
    public void TheFastLookFindsTheSameAsLookingAtEveryTriangle()
    {
        Random random = new(5);
        float[] lines = Ground.CreateLines(-20f, 20f, 30);
        float[,] heights = new float[lines.Length, lines.Length];

        for (int index = 0; index < heights.Length; index++)
        {
            heights[index / lines.Length, index % lines.Length] = random.NextSingle() * 3f;
        }

        Surface surface = Ground.CreateGrid(lines, lines, (column, row) => heights[column, row], Stone);
        PhysicsWorld world = CreateWorld(surface);
        int foundCount = 0;

        for (int count = 0; count < 5000; count++)
        {
            Vector3 start = new((random.NextSingle() * 40f) - 20f, 3f + (random.NextSingle() * 4f), (random.NextSingle() * 40f) - 20f);
            Vector3 direction = Vector3.Normalize(new Vector3(
                random.NextSingle() - 0.5f, -random.NextSingle() * 0.5f, random.NextSingle() - 0.5f));
            float? slow = LookAtEveryTriangle(surface, start, direction, 25f);
            float? fast = world.LookAlong(start, direction, 25f)?.Distance;

            Assert.Equal(slow is null, fast is null);
            Assert.Equal(slow ?? 0f, fast ?? 0f, 0.0001f);
            foundCount += fast is null ? 0 : 1;
        }

        Assert.InRange(foundCount, 1000, 4999);
    }

    [Fact]
    public void ALineWithoutADirectionOrALengthIsRefused()
    {
        PhysicsWorld world = CreateWorld(Ground.CreateFlat(10f, 4, Stone));

        ArgumentException exception = Assert.Throws<ArgumentException>(() => world.LookAlong(Vector3.UnitY, Vector3.Zero, 1f));
        Assert.Contains("points nowhere", exception.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.LookAlong(Vector3.UnitY, -Vector3.UnitY, 0f));
        Assert.Throws<ArgumentException>(() => world.LookAlong(new Vector3(float.NaN), -Vector3.UnitY, 1f));
    }

    private static PhysicsWorld CreateWorld(Surface surface)
    {
        PhysicsWorld world = new() { Gravity = new Vector3(0f, -10f, 0f) };
        world.Add(surface);
        return world;
    }

    /// <summary>Written in another way than the engine's own calculation, so that one mistake is not in both.</summary>
    private static float? LookAtEveryTriangle(Surface surface, Vector3 start, Vector3 direction, float distance)
    {
        float? nearest = null;

        foreach (SurfaceTriangle triangle in surface.Triangles)
        {
            Vector3 first = triangle.First.Start.ToVector3();
            Vector3 toSecond = triangle.Second.Start.ToVector3() - first;
            Vector3 toThird = triangle.Third.Start.ToVector3() - first;
            Vector3 across = Vector3.Cross(direction, toThird);
            float size = Vector3.Dot(toSecond, across);

            if (size <= 1e-7f)
            {
                continue;
            }

            Vector3 toStart = start - first;
            Vector3 other = Vector3.Cross(toStart, toSecond);
            float shareOfSecond = Vector3.Dot(toStart, across) / size;
            float shareOfThird = Vector3.Dot(direction, other) / size;
            float found = Vector3.Dot(toThird, other) / size;

            if (shareOfSecond >= 0f && shareOfThird >= 0f && shareOfSecond + shareOfThird <= 1f && found >= 0f
                && found <= (nearest ?? distance))
            {
                nearest = found;
            }
        }

        return nearest;
    }
}
