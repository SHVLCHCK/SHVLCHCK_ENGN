// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Has what is needed to draw sprites and meshes in a haze.</summary>
/// <remarks>It exists only from the first frame with a haze on, so that other games do not pay for it.</remarks>
internal sealed unsafe class HazeRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    /// <summary>Every shader with haze has this many, because the first one belongs to the light.</summary>
    public const uint UniformBufferCount = 2;

    private const uint UniformSlot = 1;

    private LitPipelines? litPipelines;

    /// <summary>The ways to draw without a light.</summary>
    public ScenePipelines Pipelines { get; } = new(device, targetFormat, sampleCount, hasHaze: true);

    /// <summary>The ways to draw with a light. They exist only from the first frame with both.</summary>
    public LitPipelines LitPipelines => litPipelines ??= new LitPipelines(device, targetFormat, sampleCount, hasHaze: true);

    /// <summary>Gives the haze to the shaders.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="uniforms">The haze.</param>
    public static void Push(SdlGpuCommandBuffer* commandBuffer, HazeUniforms uniforms)
    {
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(HazeUniforms));
    }

    public void Dispose()
    {
        litPipelines?.Dispose();
        Pipelines.Dispose();
    }
}
