// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The three ways in which the graphics card draws a scene without a light, with or without a haze.</summary>
internal sealed unsafe class ScenePipelines : IDisposable
{
    private readonly GraphicsDevice device;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    /// <param name="hasHaze">Whether things far away get the color of a haze.</param>
    public ScenePipelines(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool hasHaze)
    {
        this.device = device;
        string sprite = hasHaze ? "HazySprite" : "Sprite";
        string mesh = hasHaze ? "HazyMesh" : "Mesh";
        uint fragmentUniformBufferCount = hasHaze ? HazeRenderer.UniformBufferCount : 0;

        // A mirrored sprite, or one seen from behind, is still visible.
        Sprites = PipelineFactory.CreateForSprites(device, new PipelineSettings(sprite, sprite)
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = fragmentUniformBufferCount,
            SamplerCount = 1,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        });

        PipelineSettings solidMeshes = new(mesh, mesh)
        {
            VertexUniformBufferCount = 2,
            FragmentUniformBufferCount = fragmentUniformBufferCount,
            SamplerCount = 1,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            HidesBacks = true,
        };
        SolidMeshes = PipelineFactory.CreateForMeshes(device, solidMeshes);
        SeeThroughMeshes = PipelineFactory.CreateForMeshes(device, solidMeshes with { IsSeeThrough = true });
    }

    public SdlGpuPipeline* Sprites { get; }

    public SdlGpuPipeline* SolidMeshes { get; }

    public SdlGpuPipeline* SeeThroughMeshes { get; }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, Sprites);
        SdlGpu.ReleasePipeline(device.Handle, SolidMeshes);
        SdlGpu.ReleasePipeline(device.Handle, SeeThroughMeshes);
    }
}
