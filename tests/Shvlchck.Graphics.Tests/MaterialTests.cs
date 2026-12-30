// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>What is found out about materials without a graphics card.</summary>
public sealed class MaterialTests
{
    [Fact]
    public void NumbersThatAreNotPossibleAreRefused()
    {
        Material material = new();

        Assert.ThrowsAny<ArgumentException>(() => material.Roughness = 1.1f);
        Assert.ThrowsAny<ArgumentException>(() => material.Metalness = -0.1f);
        Assert.ThrowsAny<ArgumentException>(() => material.Coat = float.NaN);
        Assert.ThrowsAny<ArgumentException>(() => material.GlowStrength = -1f);
        Assert.ThrowsAny<ArgumentException>(() => material.Pattern = (MaterialPattern)99);
        Assert.ThrowsAny<ArgumentException>(() => material.PatternStrength = 2f);
        Assert.ThrowsAny<ArgumentException>(() => material.PatternSize = 0f);
        Assert.ThrowsAny<ArgumentException>(() => material.PatternOffset = new Vector3(0f, float.NaN, 0f));
        Assert.ThrowsAny<ArgumentException>(() => material.Bumps = -1f);
        Assert.ThrowsAny<ArgumentException>(() => material.Wetness = 1.5f);
        Assert.ThrowsAny<ArgumentException>(() => material.Seconds = float.PositiveInfinity);
        Assert.ThrowsAny<ArgumentException>(() => material.Clearness = -0.5f);
        Assert.ThrowsAny<ArgumentException>(() => material.Thickness = 0f);
        Assert.ThrowsAny<ArgumentException>(() => material.Bending = 4f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(2048)]
    public void SurroundingsHaveOnlySomeSizes(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Surroundings { Size = size });
    }

    [Fact]
    public void ARoomNeedsAnInside()
    {
        Surroundings surroundings = new();

        Assert.Throws<ArgumentException>(() => surroundings.SetRoom(Vector3.One, new Vector3(2f, 1f, 2f)));
        surroundings.SetRoom(Vector3.Zero, Vector3.One);
        Assert.Equal((Vector3.Zero, Vector3.One), (surroundings.RoomFrom, surroundings.RoomTo));
        surroundings.RemoveRoom();
        Assert.Null(surroundings.RoomFrom);
    }

    /// <summary>The shaders read these blocks in groups of four numbers, and no part may lie across two of them.</summary>
    [Fact]
    public void TheBlocksForTheShadersHaveTheirSizes()
    {
        Assert.Equal(144, Unsafe.SizeOf<MaterialUniforms>());
        Assert.Equal(160, Unsafe.SizeOf<MaterialViewUniforms>());
    }

    [Fact]
    public void AMaterialBelongsToTheMeshThatHasIt()
    {
        DrawList list = new();
        MeshInstance mesh = FakeGraphics.CreateMesh();
        list.Add(mesh);
        Assert.True(list.Materials.IsEmpty);

        list.Add(mesh with { Material = new Material { Metalness = 1f } });
        list.Add(mesh);
        list.Add(mesh with { Material = new Material { Clearness = 0.5f } });

        Assert.Equal([0f, 1f, 0f, 0f], list.Materials.ToArray().Select(material => material.Metalness));
        Assert.True(list.HasGlass);
        Assert.Equal(DrawKind.Glass, list.Items[^1].Kind);

        list.Clear();
        Assert.True(list.Materials.IsEmpty && !list.HasGlass);
    }

    /// <summary>The place 0.3 beside the thing is three patterns beside its start, however the thing is turned and scaled.</summary>
    [Fact]
    public void APatternMovesTurnsAndKeepsItsSizeWithTheThing()
    {
        Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
        MeshInstance mesh = FakeGraphics.CreateMesh() with { Position = new Vector3(5f, 6f, 7f), Rotation = turn, Scale = new Vector3(3f) };

        MaterialUniforms uniforms = MaterialUniforms.From(new Material { PatternSize = 0.1f }, mesh);

        Vector4 place = new(mesh.Position + new Vector3(0f, 0.3f, 0f), 1f);
        Assert.Equal(3f, Vector4.Dot(uniforms.ToPatternX, place), 0.001f);
        Assert.Equal(0f, Vector4.Dot(uniforms.ToPatternY, place), 0.001f);
        Assert.Equal(0f, Vector4.Dot(uniforms.ToPatternZ, place), 0.001f);
    }

    [Fact]
    public void GlassNeedsACameraInSpace()
    {
        Frame frame = FakeGraphics.CreateFrame();
        frame.Begin(blend: 1f, new ScreenSize(320, 200));
        frame.Draw(FakeGraphics.CreateMesh() with { Material = new Material { Clearness = 1f } });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(frame.ThrowIfWrong);
        Assert.Contains("CameraView.Perspective", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GlassMustBeBelowTheEndOfTheEffects()
    {
        Frame frame = FakeGraphics.CreateFrame();
        frame.Begin(blend: 1f, new ScreenSize(320, 200));
        frame.UseCamera(new Camera { View = CameraView.Perspective });
        frame.UseEffects(new WorldEffects { LastLayer = 2 });
        frame.Draw(FakeGraphics.CreateMesh(layer: 3) with { Material = new Material { Clearness = 1f } });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(frame.ThrowIfWrong);
        Assert.Contains("layer 3", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LampsAroundAPlaceCountOnAllSides()
    {
        LampLight[] places = new LampLight[Lamp.MostInSpace];
        Lamp[] lamps = [new(5f) { Position = new Vector3(0f, 0f, 9f) }, new(5f) { Position = new Vector3(0f, 0f, -9f) }];

        Assert.Equal(2, new LampChooser().ChooseAround(lamps, Vector3.Zero, places));
    }
}
