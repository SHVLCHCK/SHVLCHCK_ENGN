// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The ways in which the graphics card draws a world whose light can be brighter than white.</summary>
/// <remarks>There is only one of each kind. Its shaders always have a haze and glow, which are 0 on a frame without them.</remarks>
internal sealed unsafe class BrightPipelines : IDisposable
{
    private readonly GraphicsDevice device;

    /// <param name="device">The device to draw with.</param>
    /// <param name="sampleCount">How many samples the picture keeps for each pixel.</param>
    public BrightPipelines(GraphicsDevice device, SdlGpuSampleCount sampleCount)
    {
        this.device = device;

        PipelineSettings sprites = new("HazyGlowingSprite", "BrightSprite")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = HazeRenderer.UniformBufferCount,
            SamplerCount = 1,
            ColorFormat = LampRenderer.LightFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        };
        Sprites = PipelineFactory.CreateForGlowingSprites(device, sprites);

        PipelineSettings meshes = sprites with
        {
            VertexShader = "BrightMesh",
            FragmentShader = "BrightMesh",
            VertexUniformBufferCount = 2,
            IsSeeThrough = false,
            HidesBacks = true,
        };
        SolidMeshes = PipelineFactory.CreateForMeshes(device, meshes);
        SeeThroughMeshes = PipelineFactory.CreateForMeshes(device, meshes with { IsSeeThrough = true });

        PipelineSettings litMeshes = meshes with { FragmentShader = "BrightLitMesh", SamplerCount = 2 };
        LitSolidMeshes = PipelineFactory.CreateForMeshes(device, litMeshes);
        LitSeeThroughMeshes = PipelineFactory.CreateForMeshes(device, litMeshes with { IsSeeThrough = true });
    }

    public SdlGpuPipeline* Sprites { get; }

    public SdlGpuPipeline* SolidMeshes { get; }

    public SdlGpuPipeline* SeeThroughMeshes { get; }

    public SdlGpuPipeline* LitSolidMeshes { get; }

    public SdlGpuPipeline* LitSeeThroughMeshes { get; }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, Sprites);
        SdlGpu.ReleasePipeline(device.Handle, SolidMeshes);
        SdlGpu.ReleasePipeline(device.Handle, SeeThroughMeshes);
        SdlGpu.ReleasePipeline(device.Handle, LitSolidMeshes);
        SdlGpu.ReleasePipeline(device.Handle, LitSeeThroughMeshes);
    }
}
