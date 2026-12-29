// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the solid things of the world once more, on a picture that says how far away each pixel is.</summary>
/// <remarks>
/// The depth of the world itself cannot be used. With smooth edges it has four samples for each pixel, which SDL cannot give to a shader,
/// and mixing them would give an edge a distance at which nothing is.<br/>
/// It exists only from the first frame on which something needs distances, so that other games do not pay for it.
/// </remarks>
internal sealed unsafe class DistanceRenderer : IDisposable
{
    public const SdlGpuTextureFormat Format = SdlGpuTextureFormat.Float32;

    /// <summary>Where there is nothing. It is far more than any world has.</summary>
    private const float Nothing = 1e30f;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture picture;
    private readonly Canvas canvas;
    private readonly SdlGpuPipeline* sprites;
    private readonly SdlGpuPipeline* solidMeshes;

    public DistanceRenderer(GraphicsDevice device)
    {
        this.device = device;
        picture = ResizableTexture.CreatePicture(device, Format);
        canvas = new Canvas(device, Format, SdlGpuSampleCount.One);

        PipelineSettings settings = new("Sprite", "SpriteDistance")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = 1,
            SamplerCount = 1,
            ColorFormat = Format,
            DepthFormat = Canvas.DepthFormat,
        };
        // As in the world, their order decides which one covers another.
        sprites = PipelineFactory.CreateForSprites(device, settings with { HidesNothing = true });
        solidMeshes = PipelineFactory.CreateForMeshes(device, settings with
        {
            VertexShader = "MeshDistance",
            FragmentShader = "MeshDistance",
            VertexUniformBufferCount = 2,
            SamplerCount = 0,
            HidesBacks = true,
        });
    }

    /// <summary>Makes distances without anything solid, for a view for which nobody works them out. Soft edges of smoke then do not show there.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="distances">The picture to fill.</param>
    /// <param name="size">Its size.</param>
    public static void FillWithNothing(SdlGpuCommandBuffer* commandBuffer, ResizableTexture distances, ScreenSize size)
    {
        distances.Resize(size);
        SdlGpuColorTargetInfo target = new()
        {
            Texture = distances.Handle,
            ClearColor = SdlFColor.FromPremultiplied(new Color(Nothing, 0f, 0f)),
            LoadOperation = SdlGpuLoadOperation.Clear,
            StoreOperation = SdlGpuStoreOperation.Store,
        };
        SdlGpuRenderPass* renderPass = SdlGpu.BeginRenderPass(commandBuffer, in target, colorTargetCount: 1, null);
        SdlGpuError.ThrowIfNull(renderPass, "Could not start drawing distances.");
        SdlGpu.EndRenderPass(renderPass);
    }

    /// <summary>Draws the distances. Give the camera to the shaders first.</summary>
    /// <returns>A picture in which each pixel is a distance straight along the view, in units of the world.</returns>
    public SdlGpuTexture* Draw(SdlGpuCommandBuffer* commandBuffer, in Scene world, in CameraPose camera, ScreenSize size)
    {
        DistanceUniforms uniforms = DistanceUniforms.From(camera);
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(DistanceUniforms));
        picture.Resize(size);
        canvas.Prepare(picture.Handle, size);

        DrawPart part = world.Plan.MainPart;
        DistancePainter painter = new(sprites, solidMeshes);
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, new Color(Nothing, 0f, 0f), BatchDrawer.FindFirstPassEnd(world.Plan, part, painter));
        BatchDrawer.Draw(commandBuffer, renderPass, canvas, world, part, painter);
        return picture.Handle;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, solidMeshes);
        SdlGpu.ReleasePipeline(device.Handle, sprites);
        canvas.Dispose();
        picture.Dispose();
    }
}
