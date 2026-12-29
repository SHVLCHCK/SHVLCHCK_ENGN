// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Checks copies of meshes, grass and flags without a graphics card.</summary>
public sealed class FoliageTests : IDisposable
{
    private readonly GraphicsDevice device = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;

    public FoliageTests()
    {
        frame = new Frame(device);
        frame.Begin(blend: 1f, new ScreenSize(320, 200));
    }

    public void Dispose()
    {
        ((IDisposable)device).Dispose();
    }

    /// <summary>The graphics card wants groups of four numbers, and the shaders expect exactly these sizes.</summary>
    [Fact]
    public void TheNumbersForTheShadersHaveTheRightSize()
    {
        Assert.Equal(32, Unsafe.SizeOf<WindUniforms>());
        Assert.Equal(48, Unsafe.SizeOf<CopiesUniforms>());
        Assert.Equal(320, Unsafe.SizeOf<GrassUniforms>());
        Assert.Equal(64, Unsafe.SizeOf<FlagUniforms>());
        Assert.Equal(16, Unsafe.SizeOf<FoliageLightUniforms>());
        Assert.Equal(44, Unsafe.SizeOf<GpuMeshCopy>());
        Assert.Equal(20, Unsafe.SizeOf<GrassBlade>());
    }

    [Fact]
    public void TheSameNumberGivesTheSameMeadow()
    {
        (GrassBlade[] first, CopyGroup[] firstGroups) = GrassScatterer.Scatter(CreateGround(), new GrassPlan { Chance = 7 });
        (GrassBlade[] again, CopyGroup[] groupsAgain) = GrassScatterer.Scatter(CreateGround(), new GrassPlan { Chance = 7 });
        (GrassBlade[] other, _) = GrassScatterer.Scatter(CreateGround(), new GrassPlan { Chance = 8 });

        Assert.Equal(first, again);
        Assert.Equal(firstGroups, groupsAgain);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void ThereAreAsManyBladesAsThePlanSays()
    {
        using GrassField field = device.CreateGrassField(CreateGround(), new GrassPlan { BladesPerUnit = 50f });

        Assert.InRange(field.BladeCount, 19995, 20000);
    }

    [Fact]
    public void BladesStandOnTheGroundAndInTheirGroup()
    {
        (GrassBlade[] blades, CopyGroup[] groups) = GrassScatterer.Scatter(CreateGround(slope: 0.5f), new GrassPlan());

        foreach (CopyGroup group in groups)
        {
            for (int index = group.First; index < group.First + group.Count; index++)
            {
                Vector3 place = blades[index].Position;
                Assert.Equal(place.X * 0.5f, place.Y, 3);
                Assert.True(Vector3.Distance(place, group.Center) <= group.Radius + 0.001f);
                Assert.True(index == group.First || blades[index].GroundAndOrder.Alpha >= blades[index - 1].GroundAndOrder.Alpha);
            }
        }

        Assert.Equal(blades.Length, groups.Sum(group => group.Count));
    }

    [Fact]
    public void GrassGrowsNeitherOnSteepSidesNorWhereThePlanSaysNo()
    {
        (GrassBlade[] onSteep, _) = GrassScatterer.Scatter(CreateGround(slope: 2f), new GrassPlan());
        (GrassBlade[] beside, _) = GrassScatterer.Scatter(CreateGround(), new GrassPlan { FindAmount = place => place.X < 0f ? 0f : 1f });
        (GrassBlade[] half, _) = GrassScatterer.Scatter(CreateGround(), new GrassPlan { FindAmount = _ => 0.5f });

        Assert.Empty(onSteep);
        Assert.All(beside, blade => Assert.True(blade.Position.X >= 0f));
        Assert.InRange(beside.Length, 39000, 41000);
        Assert.InRange(half.Length, 39000, 41000);
    }

    /// <summary>Close blades would look like a clump, and the grass would have holes elsewhere.</summary>
    [Fact]
    public void BladesAreSpreadEvenly()
    {
        (GrassBlade[] blades, _) = GrassScatterer.Scatter(CreateGround(), new GrassPlan { BladesPerUnit = 25f });
        int[] inSquare = new int[400];

        foreach (GrassBlade blade in blades)
        {
            inSquare[((int)(blade.Position.X + 10f) * 20) + (int)(blade.Position.Z + 10f)]++;
        }

        Assert.InRange(inSquare.Min(), 18, 25);
        Assert.InRange(inSquare.Max(), 25, 32);
    }

    [Fact]
    public void TooMuchGrassIsRefused()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => device.CreateGrassField(CreateGround(), new GrassPlan { BladesPerUnit = 10000f }));

        Assert.Contains("BladesPerUnit", error.Message);
    }

    /// <summary>Those that are left out have no width at that distance, so nobody sees them go.</summary>
    [Fact]
    public void FarAwayFewerBladesAreDrawn()
    {
        GrassUniforms look = GrassUniforms.From(new GrassLook { FullDistance = 10f, Reach = 100f }, default, []);
        CopyGroup group = new(First: 0, Count: 1000, Vector3.Zero, Radius: 1f, LargestScale: 0f);

        Assert.Equal(1000, FoliageRenderer.CountBlades(look, group, distance: 5f));
        Assert.Equal(1000, FoliageRenderer.CountBlades(look, group, distance: 10f));
        Assert.InRange(FoliageRenderer.CountBlades(look, group, distance: 50f), 230, 232);
        Assert.Equal(0, FoliageRenderer.CountBlades(look, group, distance: 100f));
    }

    [Fact]
    public void WhatIsFarOutsideThePictureIsLeftOut()
    {
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(Vector3.Zero, -Vector3.UnitZ * 10f);
        frame.UseCamera(camera);
        ViewLimits limits = ViewLimits.OfCamera(frame.CameraPose.GetWorldToClip(1.6f));

        Assert.True(limits.CanShow(new Vector3(0f, 0f, -10f), radius: 1f));
        Assert.True(limits.CanShow(new Vector3(0f, 0f, -5000f), radius: 1f));
        Assert.True(limits.CanShow(new Vector3(0f, 0f, 0.5f), radius: 1f));
        Assert.False(limits.CanShow(new Vector3(0f, 0f, 10f), radius: 1f));
        Assert.False(limits.CanShow(new Vector3(100f, 0f, -10f), radius: 1f));
        Assert.True(limits.CanShow(new Vector3(100f, 0f, -10f), radius: 100f));
        Assert.False(limits.CanShow(new Vector3(0f, 100f, -10f), radius: 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(3f)]
    [InlineData(8f)]
    [InlineData(25f)]
    public void AFlagNeverGetsLonger(float speed)
    {
        FlagUniforms flag = CreateFlagShape(speed, seconds: 3f);

        foreach (float down in (ReadOnlySpan<float>)[0f, 0.4f, 1f])
        {
            float length = 0f;

            for (int column = 0; column < FlagUniforms.Columns; column++)
            {
                length += Vector3.Distance(flag.FindPlace(column, down), flag.FindPlace(column + 1, down));
            }

            Assert.Equal(3f, length, 3);
        }
    }

    [Fact]
    public void AFlagHangsWithoutWindAndIsFlatInAStrongOne()
    {
        Vector3 hanging = FindEnd(0f);
        Vector3 waving = FindEnd(6f);
        Vector3 flat = FindEnd(25f);

        Assert.InRange(hanging.Y, -3f, -2.2f);
        Assert.InRange(waving.Y, -2f, -0.3f);
        Assert.InRange(flat.Y, -0.3f, 0f);
        Assert.InRange(flat.X, 2.7f, 3f);
        Assert.True(CreateFlagShape(25f, 1f).Waving < CreateFlagShape(8f, 1f).Waving);

        static Vector3 FindEnd(float speed) => CreateFlagShape(speed, seconds: 3f).FindPlace(FlagUniforms.Columns, down: 0f);
    }

    [Fact]
    public void AFlagWavesFasterInAStrongWind()
    {
        float slow = CreateFlagShape(4f, 0.1f).Phase - CreateFlagShape(4f, 0f).Phase;
        float fast = CreateFlagShape(16f, 0.1f).Phase - CreateFlagShape(16f, 0f).Phase;

        Assert.Equal(slow * 4f, fast, 3);
    }

    [Fact]
    public void TheGroundColorIsBetweenTheColorsOfTheBlades()
    {
        GrassLook green = new() { Dryness = 0f };
        GrassLook dry = new() { Dryness = 1f };

        Assert.InRange(green.GroundColor.Green, green.RootColor.Green, green.TipColor.Green);
        Assert.True(dry.GroundColor.Red > green.GroundColor.Red);
    }

    [Fact]
    public void WrongUseIsRefusedWithAReason()
    {
        Mesh box = device.CreateMesh(MeshData.CreateBox(Vector3.One));
        Texture texture = device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White));
        Texture glass = device.CreateTexture(TestImages.CreatePlain(1, 1, new Color(1f, 1f, 1f, 0.5f)));
        MeshCopies copies = device.CreateMeshCopies([new MeshCopy(Vector3.Zero)]);
        GrassField field = device.CreateGrassField(CreateGround(), new GrassPlan { BladesPerUnit = 1f });
        Grass grass = new(field, new GrassLook());

        Assert.Throws<ArgumentException>(() => frame.Draw(default(CopiedMesh)));
        Assert.Throws<ArgumentException>(() => frame.Draw(default(Grass)));
        Assert.Throws<ArgumentException>(() => frame.Draw(default(Flag)));
        Assert.Throws<ArgumentException>(() => frame.Draw(new CopiedMesh(box, glass, copies)));
        Assert.ThrowsAny<ArgumentException>(() => frame.Draw(new CopiedMesh(box, texture, copies) { Sway = new Sway(0f, 10f) }));
        Assert.ThrowsAny<ArgumentException>(() => frame.Draw(new Flag(texture, Vector3.Zero, Vector2.Zero)));
        Assert.Throws<ArgumentException>(() => frame.Draw(grass, new GrassPush[Grass.MostPushes + 1]));
        Assert.ThrowsAny<ArgumentException>(() => frame.Draw(grass, [new GrassPush(Vector3.Zero, -1f)]));
        Assert.ThrowsAny<ArgumentException>(() => device.CreateMeshCopies([new MeshCopy(new Vector3(float.NaN))]));

        frame.Draw(grass);
        frame.Draw(new CopiedMesh(box, texture, copies));
        copies.Dispose();
        field.Dispose();
        Assert.Throws<ObjectDisposedException>(() => frame.Draw(new CopiedMesh(box, texture, copies)));
        Assert.Throws<ObjectDisposedException>(() => frame.Draw(grass));
    }

    /// <summary>The copies are sorted into groups of neighbors, but none may get lost.</summary>
    [Fact]
    public void EveryCopyIsInOneGroupThatReachesAroundIt()
    {
        MeshCopy[] places = [.. Enumerable.Range(0, 1000).Select(index => new MeshCopy(new Vector3(index * 37 % 100, 0f, index * 61 % 83)))];
        MeshCopies copies = device.CreateMeshCopies(places);

        Assert.Equal(1000, copies.Count);
        Assert.Equal(1000, copies.Groups.ToArray().Sum(group => group.Count));
        Assert.True(copies.Groups.ToArray().Average(group => group.Radius) < 40f);
    }

    private static FlagUniforms CreateFlagShape(float speed, float seconds)
    {
        Wind wind = new() { Speed = speed, Gusts = 0f };
        wind.Step(seconds);
        return FlagUniforms.From(new Flag(null!, Vector3.Zero, new Vector2(3f, 2f)), wind.GetPose(1f));
    }

    /// <summary>Makes a square of ground that is 20 units wide, and gets higher along X.</summary>
    private static MeshData CreateGround(float slope = 0f)
    {
        const float Half = 10f;

        return new MeshData(
            [CreateCorner(-Half, -Half), CreateCorner(-Half, Half), CreateCorner(Half, Half), CreateCorner(Half, -Half)],
            [0, 1, 2, 0, 2, 3]);

        MeshVertex CreateCorner(float x, float z) => new(new Vector3(x, x * slope, z), Vector2.Zero, Color.White);
    }
}
