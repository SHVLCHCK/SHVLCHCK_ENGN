// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the sky behind everything else.</summary>
/// <remarks>It exists only from the first frame with a sky on, so that other games do not pay for it.</remarks>
internal sealed unsafe class SkyRenderer : IDisposable
{
    private const uint UniformSlot = 0;

    private readonly GraphicsDevice device;
    private readonly SdlGpuPipeline* pipeline;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public SkyRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool isBright)
    {
        this.device = device;
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("Sky", isBright ? "BrightSky" : "Sky")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = 1,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
        });
    }

    /// <summary>Draws the sky of a frame that has one. Do this before the uniforms of the world, which use the same places.</summary>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in SkyPose sky, Frame frame, float aspectRatio)
    {
        SkyViewUniforms view = SkyViewUniforms.From(frame.CameraPose, aspectRatio);
        SdlGpu.PushVertexUniformData(commandBuffer, UniformSlot, &view, (uint)sizeof(SkyViewUniforms));
        PushColors(commandBuffer, sky, frame);
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.DrawWholePicture(renderPass);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
    }

    private static void PushColors(SdlGpuCommandBuffer* commandBuffer, in SkyPose sky, Frame frame)
    {
        if (frame.BrightLightPose is BrightLightPose bright)
        {
            BrightSkyUniforms brightColors = BrightSkyUniforms.From(sky, bright, frame.CameraPose.Eye is null ? null : frame.LightPose);
            SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &brightColors, (uint)sizeof(BrightSkyUniforms));
            return;
        }

        SkyUniforms colors = SkyUniforms.From(sky);
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &colors, (uint)sizeof(SkyUniforms));
    }
}
