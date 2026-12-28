// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The three ways in which the graphics card finds out what shines by itself, with or without a haze or bright light.</summary>
internal sealed unsafe class GlowPipelines : IDisposable
{
    private readonly GraphicsDevice device;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in both pictures.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    /// <param name="hasHaze">Whether things far away get the color of a haze.</param>
    /// <param name="isBright">Whether light can be brighter than white. Meshes can shine by themselves then, and there always is a haze.</param>
    public GlowPipelines(
        GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool hasHaze, bool isBright)
    {
        this.device = device;
        string sprite = hasHaze ? "HazyGlowingSprite" : "GlowingSprite";
        PipelineSettings sprites = new(sprite, isBright ? "BrightGlowingSprite" : sprite)
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = hasHaze ? HazeRenderer.UniformBufferCount : 0,
            SamplerCount = 1,
            ColorFormat = targetFormat,
            HasSecondPicture = true,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        };
        Sprites = PipelineFactory.CreateForGlowingSprites(device, sprites);

        PipelineSettings solidMeshes = sprites with
        {
            VertexShader = isBright ? "BrightMesh" : "Mesh",
            FragmentShader = isBright ? "BrightGlowingMesh" : "DarkMesh",
            VertexUniformBufferCount = 2,
            FragmentUniformBufferCount = isBright ? HazeRenderer.UniformBufferCount : 0,
            IsSeeThrough = false,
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
