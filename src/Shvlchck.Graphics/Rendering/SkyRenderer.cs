// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the sky behind everything else.</summary>
/// <remarks>It exists only from the first frame with a sky on, so that other games do not pay for it.</remarks>
internal sealed unsafe class SkyRenderer : IDisposable
{
    private const uint UniformSlot = 0;
    private const uint CornerCount = 3;

    private readonly GraphicsDevice device;
    private readonly SdlGpuPipeline* pipeline;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    public SkyRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("Sky", "Sky")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = 1,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
        });
    }

    /// <summary>Gives the sky to the shaders. Do this before the uniforms of the world, which use the same places.</summary>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in SkyPose sky, in CameraPose camera, float aspectRatio)
    {
        SkyViewUniforms view = SkyViewUniforms.From(camera, aspectRatio);
        SkyUniforms colors = SkyUniforms.From(sky);
        SdlGpu.PushVertexUniformData(commandBuffer, UniformSlot, &view, (uint)sizeof(SkyViewUniforms));
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &colors, (uint)sizeof(SkyUniforms));
        SdlGpu.BindPipeline(renderPass, pipeline);
        SdlGpu.DrawPrimitives(renderPass, CornerCount, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
    }
}
