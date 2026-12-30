// 261228_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The two ways in which the graphics card draws meshes with a light.</summary>
internal sealed unsafe class LitPipelines : IDisposable
{
    private readonly GraphicsDevice device;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    /// <param name="hasHaze">Whether things far away get the color of a haze.</param>
    /// <param name="hasLamps">Whether lamps shine too. Without them, the shader has less to do.</param>
    public LitPipelines(
        GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool hasHaze, bool hasLamps)
    {
        this.device = device;

        PipelineSettings solidMeshes = new("LitMesh", (hasHaze ? "Hazy" : "") + (hasLamps ? "Lamp" : "") + "LitMesh")
        {
            VertexUniformBufferCount = 2,
            FragmentUniformBufferCount = hasHaze ? HazeRenderer.UniformBufferCount : 1,
            SamplerCount = 2,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            HidesBacks = true,
        };
        SolidMeshes = PipelineFactory.CreateForMeshes(device, solidMeshes);
        SeeThroughMeshes = PipelineFactory.CreateForMeshes(device, solidMeshes with { IsSeeThrough = true });
    }

    public SdlGpuPipeline* SolidMeshes { get; }

    public SdlGpuPipeline* SeeThroughMeshes { get; }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, SolidMeshes);
        SdlGpu.ReleasePipeline(device.Handle, SeeThroughMeshes);
    }
}
