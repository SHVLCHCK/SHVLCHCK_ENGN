// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Physics;

namespace Shvlchck.Roadworks.Tests.Area;

public sealed class TestAreaTests
{
    private static readonly AreaFile File = TestFiles.Game.Area;
    private static readonly TestArea Real = new(File);

    /// <summary>The step asks for flat ground, hills, a banked curve, walls and rough ground.</summary>
    [Fact]
    public void TheRealAreaHasEverythingToTryACarOn()
    {
        Assert.NotEmpty(File.Hills);
        Assert.NotEmpty(File.BankedCurves);
        Assert.NotEmpty(File.Ramps);
        Assert.NotEmpty(File.RoughPlaces);
        Assert.NotEmpty(File.Walls);
        Assert.Equal(0f, Look(File.Start.X, File.Start.Z).Position.Y);
        Assert.Equal(0f, Look(File.Start.X, 0f).Position.Y);
    }

    [Fact]
    public void TheGroundIsAsHighAsTheFileSays()
    {
        AreaHill hill = File.Hills[0];
        AreaBankedCurve curve = File.BankedCurves[0];
        AreaRamp ramp = File.Ramps[0];

        Assert.Equal(hill.Height, Look(hill.X, hill.Z).Position.Y, 0.2f);
        Assert.Equal(curve.Height, Look(curve.X, curve.Z - curve.OuterRadius).Position.Y, 0.6f);
        Assert.Equal(0f, Look(curve.X, curve.Z - curve.InnerRadius + 4f).Position.Y, 0.0001f);
        Assert.Equal(0f, Look(curve.X + curve.OuterRadius, curve.Z + 1f).Position.Y, 0.0001f);
        Assert.Equal(ramp.Height * 0.75f, Look(ramp.X, ramp.Z - (ramp.Length * 0.75f)).Position.Y, 0.05f);
    }

    [Fact]
    public void RoughPlacesHaveTheirOwnGroundAndBumps()
    {
        AreaRoughPlace rough = File.RoughPlaces[0];

        LineHit hit = Look(rough.X + 1.3f, rough.Z + 0.7f);

        Assert.Same(File.RoughGround, hit.Material);
        Assert.InRange(hit.Position.Y, 0f, rough.BumpHeight);
        Assert.Same(File.SmoothGround, Look(File.Start.X, File.Start.Z).Material);
    }

    /// <summary>Looks down everywhere, also exactly between two fields. Nowhere may be a hole.</summary>
    [Fact]
    public void TheGroundHasNoHole()
    {
        float half = File.Fields * File.FieldSize / 2f;
        PhysicsWorld world = CreateWorld();

        for (float x = -half + 0.5f; x < half; x += 1.25f)
        {
            for (float z = -half + 0.5f; z < half; z += 1.25f)
            {
                Assert.NotNull(world.LookAlong(new Vector3(x, 50f, z), -Vector3.UnitY, 100f));
            }
        }
    }

    [Fact]
    public void AWallStandsWhereTheFileSaysAndTheFenceGoesAllAround()
    {
        PhysicsWorld world = CreateWorld();
        AreaWall turned = File.Walls.First(wall => wall.DegreesAround == 45f);
        float half = File.Fields * File.FieldSize / 2f;

        // Turned to the left, its right end is at the far side.
        float reach = turned.Length / 2f * 0.7f * MathF.Sqrt(0.5f) * 1.2f;
        Vector3 rightEnd = new(turned.X + reach, 10f, turned.Z - reach);
        Assert.Equal(turned.Height, world.LookAlong(rightEnd, -Vector3.UnitY, 20f)!.Value.Position.Y, 0.001f);

        foreach (Vector3 direction in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
        {
            Vector3 atTheEdge = (direction * (half - 5f)) + (Vector3.UnitY * (File.FenceHeight - 0.1f));
            LineHit hit = Assert.NotNull(world.LookAlong(atTheEdge, direction, 10f));
            Assert.Equal(5f, hit.Distance, 0.001f);
            Assert.Equal(-direction, hit.Normal);
        }
    }

    private static LineHit Look(float x, float z)
    {
        return Assert.NotNull(CreateWorld().LookAlong(new Vector3(x, 100f, z), -Vector3.UnitY, 200f));
    }

    private static PhysicsWorld CreateWorld()
    {
        PhysicsWorld world = new() { Gravity = -Vector3.UnitY };

        foreach (Surface surface in Real.Surfaces)
        {
            world.Add(surface);
        }

        return world;
    }
}
