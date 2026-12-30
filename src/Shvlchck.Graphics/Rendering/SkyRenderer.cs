// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the sky behind everything else.</summary>
/// <remarks>It exists only from the first frame with a sky on, so that other games do not pay for it.</remarks>
internal sealed unsafe class SkyRenderer : IDisposable
{
    private const uint UniformSlot = 0;

    private readonly GraphicsDevice device;
    private readonly SdlGpuPipeline* pipeline;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly bool isBright;

    /// <summary>For a sky with a sun, clouds or anything else on it, or null before the first one.</summary>
    private SdlGpuPipeline* paintedPipeline;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public SkyRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool isBright)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        this.isBright = isBright;
        pipeline = CreatePipeline(isBright ? "BrightSky" : "Sky");
    }

    /// <summary>Draws the sky of a frame that has one. Do this before the uniforms of the world, which use the same places.</summary>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in SkyPose sky, Frame frame, in WorldView view)
    {
        SkyViewUniforms directions = view.Sky;
        SdlGpu.PushVertexUniformData(commandBuffer, UniformSlot, &directions, (uint)sizeof(SkyViewUniforms));
        bool hasSun = view.HasSun && view.Eye is not null;

        if (sky.Painting is PaintedSkyUniforms painting)
        {
            PushPainting(commandBuffer, sky, painting, frame, hasSun);
            SdlGpu.BindPipeline(renderPass, GetPaintedPipeline());
        }
        else
        {
            PushColors(commandBuffer, sky, frame, hasSun);
            SdlGpu.BindPipeline(renderPass, pipeline);
        }

        PicturePass.DrawWholePicture(renderPass);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, paintedPipeline);
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
    }

    private SdlGpuPipeline* GetPaintedPipeline()
    {
        if (paintedPipeline == null)
        {
            paintedPipeline = CreatePipeline(isBright ? "BrightPaintedSky" : "PaintedSky");
        }

        return paintedPipeline;
    }

    private SdlGpuPipeline* CreatePipeline(string fragmentShader)
    {
        return PipelineFactory.CreateForWholePicture(device, new PipelineSettings("Sky", fragmentShader)
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = 1,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
        });
    }

    private void PushPainting(
        SdlGpuCommandBuffer* commandBuffer, in SkyPose sky, PaintedSkyUniforms painting, Frame frame, bool hasSun)
    {
        painting.Colors = SkyUniforms.From(sky);

        if (!hasSun)
        {
            painting.SunLight = default;
        }
        else if (painting.SunRadius == 0f && isBright && frame.BrightLightPose is BrightLightPose bright && frame.LightPose is LightPose light)
        {
            painting.AddSunOfBrightLight(bright, light);
        }

        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &painting, (uint)sizeof(PaintedSkyUniforms));
    }

    private void PushColors(SdlGpuCommandBuffer* commandBuffer, in SkyPose sky, Frame frame, bool hasSun)
    {
        if (isBright)
        {
            // Without a bright light on the frame, only the surroundings are drawn like this, and they never show the sun.
            BrightSkyUniforms brightColors = BrightSkyUniforms.From(
                sky, frame.BrightLightPose ?? default, hasSun ? frame.LightPose : null);
            SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &brightColors, (uint)sizeof(BrightSkyUniforms));
            return;
        }

        SkyUniforms colors = SkyUniforms.From(sky);
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &colors, (uint)sizeof(SkyUniforms));
    }
}
