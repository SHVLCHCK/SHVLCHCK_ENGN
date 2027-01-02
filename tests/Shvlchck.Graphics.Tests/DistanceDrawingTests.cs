// 270102_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws how far away things are with the real graphics card, and reads the numbers.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed unsafe class DistanceDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const float FarBeyondEverything = 1e20f;

    private readonly Camera camera = new() { ViewHeight = Size, View = CameraView.Perspective };

    [Theory]
    [InlineData(CameraView.Flat, 0f)]
    [InlineData(CameraView.Flat, -40f)]
    [InlineData(CameraView.Perspective, 0f)]
    [InlineData(CameraView.Perspective, -500f)]
    [InlineData(CameraView.Perspective, 20f)]
    public void ASpriteAndAMeshAreAsFarAwayAsTheCameraSays(CameraView view, float z)
    {
        camera.View = view;
        float expected = camera.GetDistance(new Vector3(0f, 0f, z), new ScreenSize(Size, Size));

        DrawSprite(Orange, new Vector3(0f, 0f, z), 10f);
        Assert.Equal(expected, ReadDistances()[GetIndex(Middle, Middle)], MathF.Abs(expected * 0.001f) + 0.01f);

        // The box is 12 deep, so its front is nearer.
        StartFrame();
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, z - 6f) });
        Assert.Equal(expected, ReadDistances()[GetIndex(Middle, Middle)], MathF.Abs(expected * 0.001f) + 0.01f);
    }

    [Fact]
    public void ASlantedWayDoesNotMakeSomethingFartherAway()
    {
        DrawSprite(Orange, Vector3.Zero, Size);

        float[] distances = ReadDistances();

        Assert.Equal(distances[GetIndex(Middle, Middle)], distances[GetIndex(2, 2)], 0.05f);
    }

    [Fact]
    public void OnlySolidThingsHaveADistance()
    {
        DrawSprite(Orange, new Vector3(-20f, 0f, 0f), 10f);
        DrawSprite(Orange with { Alpha = 0.3f }, new Vector3(20f, 0f, 0f), 10f);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Tint = Orange with { Alpha = 0.3f }, Position = new Vector3(0f, 20f, 0f) });

        float[] distances = ReadDistances();

        Assert.True(distances[GetIndex(Middle - 20, Middle)] < 1000f);
        Assert.True(distances[GetIndex(Middle + 20, Middle)] > FarBeyondEverything);
        Assert.True(distances[GetIndex(Middle, Middle - 20)] > FarBeyondEverything);
        Assert.True(distances[GetIndex(2, 2)] > FarBeyondEverything);
    }

    [Fact]
    public void ALayerCoversTheDistanceOfTheLayersBelow()
    {
        DrawSprite(Orange, Vector3.Zero, 10f);
        DrawSprite(Orange, new Vector3(0f, 0f, -30f), 10f, layer: 1);

        float expected = camera.GetDistance(new Vector3(0f, 0f, -30f), new ScreenSize(Size, Size));
        Assert.Equal(expected, ReadDistances()[GetIndex(Middle, Middle)], 0.1f);
    }

    [Fact]
    public void ALayerAboveTheEffectsHasNoDistance()
    {
        DrawSprite(Orange, Vector3.Zero, 10f, layer: 3);

        Assert.True(ReadDistances(lastLayer: 2)[GetIndex(Middle, Middle)] > FarBeyondEverything);
    }

    private static int GetIndex(int x, int y)
    {
        return (y * Size) + x;
    }

    private float[] ReadDistances(int lastLayer = int.MaxValue)
    {
        ScreenSize size = new(Size, Size);
        CameraPose pose = new(camera, size);
        DrawPlan plan = new();
        plan.Build(Frame.DrawList, pose, lastLayer);
        using SpriteBuffer sprites = new(Device);
        using DistanceRenderer distances = new(Device);

        SdlGpuCommandBuffer* commandBuffer = Device.StartCommands();
        sprites.Upload(commandBuffer, Frame.DrawList, plan.SpriteOrder, grid: null);
        WorldRenderer.PushCamera(commandBuffer, pose, size);
        SdlGpuTexture* picture = distances.Draw(commandBuffer, new Scene(Frame.DrawList, plan, sprites, Paintings: null, Silhouettes: null, Patterns: null, Guises: null, Water: null, Materials: null, Foliage: null, Weather: null, Memory: null, Flat: null, LivingPictures: null, DeepPictures: null, FreeSprites: null, Reliefs: null), pose, size);
        return PictureReader.Read<float>(Device, commandBuffer, picture, size);
    }
}
