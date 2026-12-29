// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>A picture of the world from straight above, which keeps for each place how high the highest thing is. Below that, everything stays dry.</summary>
internal sealed unsafe class RoofMap : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly SdlGpuTexture* texture;
    private readonly SdlGpuPipeline* meshes;

    /// <summary>For which weather and which search the picture was taken.</summary>
    private Weather? owner;
    private int search;

    public RoofMap(GraphicsDevice device)
    {
        this.device = device;

        SdlGpuTextureCreateInfo info = new()
        {
            Format = ShadowMap.Format,
            Usage = SdlGpuTextureUsages.DepthStencilTarget | SdlGpuTextureUsages.Sampler,
            Width = RoofPose.Size,
            Height = RoofPose.Size,
            LayerCountOrDepth = 1,
            LevelCount = 1,
        };
        texture = SdlGpu.CreateTexture(device.Handle, in info);
        SdlGpuError.ThrowIfNull(texture, $"Could not make a {RoofPose.Size} by {RoofPose.Size} picture of the roofs.");

        meshes = PipelineFactory.CreateForMeshes(device, new PipelineSettings("Mesh", "MeshShadow")
        {
            VertexUniformBufferCount = 2,
            DepthFormat = ShadowMap.Format,
            KeepsWhatIsOutOfReach = true,
        });
    }

    /// <summary>What the picture shows.</summary>
    public RoofPose Pose { get; private set; }

    /// <summary>How often the picture was taken, for tests.</summary>
    public int TakenCount { get; private set; }

    /// <summary>What a shader needs to read the picture. Heights must not be mixed, so it has hard pixels.</summary>
    public SdlGpuTextureSamplerBinding Binding => new() { Texture = texture, Sampler = device.GetSampler(TextureFilter.Pixelated) };

    /// <summary>Takes the picture again when the game asked for it, or when the camera has gone far. Do this before drawing the world starts.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="weather">The weather of the frame.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="scene">The things of the world.</param>
    /// <param name="size">The size of the player's picture.</param>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, in WeatherPose weather, Frame frame, in Scene scene, ScreenSize size)
    {
        CameraPose camera = frame.CameraPose;
        bool isCurrent = owner == weather.Owner && search == weather.RoofSearches && Pose.IsGoodFor(camera.Target, weather.RoofReach);

        if (isCurrent)
        {
            return;
        }

        owner = weather.Owner;
        search = weather.RoofSearches;
        Pose = RoofPose.Around(camera.Target, weather.RoofReach);
        TakenCount++;
        DrawCommands.PushScene(commandBuffer, new SceneUniforms { WorldToClip = Pose.WorldToRoofs });
        SdlGpuRenderPass* renderPass = BeginPass(commandBuffer);
        SdlGpu.BindPipeline(renderPass, meshes);
        DrawMeshes(commandBuffer, renderPass, scene, isLit: frame.LightPose is not null);
        DrawWaters(commandBuffer, renderPass, scene.List.Waters);
        scene.Foliage?.DrawRoofs(commandBuffer, renderPass, scene.List.Foliage!, Pose.WorldToRoofs, camera, size);
        SdlGpu.EndRenderPass(renderPass);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, meshes);
        SdlGpu.ReleaseTexture(device.Handle, texture);
    }

    /// <summary>On a frame with a light, what throws no shadow is no roof either, such as a painted sky around the world.</summary>
    private static void DrawMeshes(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in Scene scene, bool isLit)
    {
        foreach (DrawBatch batch in scene.Plan.Batches)
        {
            if (batch.Kind is DrawKind.SolidMesh or DrawKind.Glass && (!isLit || scene.List.Meshes[batch.First].IsLit))
            {
                DrawCommands.DrawMesh(commandBuffer, renderPass, scene.List.Meshes[batch.First]);
            }
        }
    }

    /// <summary>Drops land on water. A sea has no mesh of its own, so the shaders know its height.</summary>
    private void DrawWaters(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, ReadOnlySpan<WaterInstance> waters)
    {
        foreach (ref readonly WaterInstance water in waters)
        {
            if (water.Mesh is Mesh mesh)
            {
                DrawCommands.DrawMesh(commandBuffer, renderPass, new MeshInstance(mesh, device.White) { Position = water.Position });
            }
        }
    }

    private SdlGpuRenderPass* BeginPass(SdlGpuCommandBuffer* commandBuffer)
    {
        SdlGpuDepthStencilTargetInfo depthTarget = new()
        {
            Texture = texture,
            ClearDepth = 0f,
            LoadOperation = SdlGpuLoadOperation.Clear,
            StoreOperation = SdlGpuStoreOperation.Store,
            StencilLoadOperation = SdlGpuLoadOperation.DoNotCare,
            StencilStoreOperation = SdlGpuStoreOperation.DoNotCare,

            // Gives other memory while the graphics card still draws an earlier frame with the old picture.
            Cycle = 1,
        };

        SdlGpuColorTargetInfo noColorTarget = default;
        SdlGpuRenderPass* renderPass = SdlGpu.BeginRenderPass(commandBuffer, in noColorTarget, colorTargetCount: 0, in depthTarget);
        SdlGpuError.ThrowIfNull(renderPass, "Could not start drawing the picture of the roofs.");
        return renderPass;
    }
}
