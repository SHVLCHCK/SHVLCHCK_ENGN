// 261228_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Adds up the light of all lamps of a flat view on a picture of its own.</summary>
internal sealed unsafe class LampRenderer(GraphicsDevice device) : IDisposable
{
    /// <summary>The light is soft, so half as many pixels in each direction look the same and take a quarter of the time.</summary>
    private const int PixelsForOne = 2;

    private const uint CornersPerLamp = 4;

    private readonly InstanceBuffer<LampInstance> buffer = new(device);
    private readonly ResizableTexture picture = ResizableTexture.CreatePicture(device, LightFormat);

    private readonly SdlGpuPipeline* pipeline = PipelineFactory.CreateForLamps(device, new PipelineSettings("Lamp", "Lamp")
    {
        VertexUniformBufferCount = 1,
        ColorFormat = LightFormat,
        AddsUp = true,
    });

    /// <summary>The kind of pixels for light. It can be above 1, and has so many steps that soft light shows no rings.</summary>
    public static SdlGpuTextureFormat LightFormat => SdlGpuTextureFormat.RgbaFloat16;

    /// <summary>Draws the light. Give the camera to the shaders first.</summary>
    /// <returns>The light for each place, where the whole picture is 1.</returns>
    public SdlGpuTexture* Draw(SdlGpuCommandBuffer* commandBuffer, ReadOnlySpan<Lamp> lamps, ScreenSize size)
    {
        Span<LampInstance> memory = buffer.Map(lamps.Length);

        for (int index = 0; index < lamps.Length; index++)
        {
            memory[index] = LampInstance.Create(lamps[index]);
        }

        buffer.Upload(commandBuffer, lamps.Length);
        picture.Resize(size.ShrinkBy(PixelsForOne));

        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, picture.Handle);
        SdlGpuBufferBinding instances = new() { Buffer = buffer.Handle };
        SdlGpu.BindPipeline(renderPass, pipeline);
        SdlGpu.BindVertexBuffers(renderPass, firstSlot: 0, in instances, bindingCount: 1);
        SdlGpu.DrawPrimitives(renderPass, CornersPerLamp, (uint)lamps.Length, firstVertex: 0, firstInstance: 0);
        SdlGpu.EndRenderPass(renderPass);
        return picture.Handle;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
        picture.Dispose();
        buffer.Dispose();
    }
}
