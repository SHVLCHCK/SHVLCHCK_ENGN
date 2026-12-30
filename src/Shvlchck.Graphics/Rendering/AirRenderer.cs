// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Lays fog on the ground and beams of light over the finished picture of the world.</summary>
/// <remarks>
/// It walks along the way of the view on a picture with half as many pixels in each direction, mixes neighbors there, and lays the result over the
/// world. The distances say where each way ends, so nothing gets an edge of fog around it.<br/>
/// It exists only from the first frame with fog or beams on, so that other games do not pay for it.
/// </remarks>
internal sealed unsafe class AirRenderer : IDisposable
{
    private const uint StirredSlot = 2;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture samples;
    private readonly ResizableTexture mixed;
    private readonly SdlGpuPipeline* takeSamples;
    private readonly SdlGpuPipeline* mixNeighbors;
    private readonly SdlGpuPipeline* layOver;
    private AirUniforms uniforms;

    /// <summary>Takes samples of fog that somebody walked through. It exists only when it is needed.</summary>
    private SdlGpuPipeline* takeStirredSamples;

    /// <param name="device">The device to draw with.</param>
    /// <param name="format">The kind of pixels in the picture of the world and of what shines in it.</param>
    public AirRenderer(GraphicsDevice device, SdlGpuTextureFormat format)
    {
        this.device = device;
        samples = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
        mixed = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);

        PipelineSettings settings = new("WholePicture", "AirSamples")
        {
            SamplerCount = 2,
            FragmentUniformBufferCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        };
        takeSamples = PipelineFactory.CreateForWholePicture(device, settings);
        mixNeighbors = PipelineFactory.CreateForWholePicture(device, settings with { FragmentShader = "AirBlur" });
        layOver = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "AirResult", ColorFormat = format, IsSeeThrough = true });
    }

    /// <summary>Works out the air of a frame. Do this after the world is drawn, and before <see cref="LayOver"/>.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="frame">The frame, which must have fog or beams.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="distances">How far away solid things are.</param>
    /// <param name="light">The light with its shadows, or null when there is none.</param>
    /// <param name="memory">What remembers who walked through the fog, or null when nothing does.</param>
    /// <param name="nothing">A picture for the shader when there is no shadow map.</param>
    public void Prepare(
        SdlGpuCommandBuffer* commandBuffer,
        Frame frame,
        ScreenSize size,
        SdlGpuTexture* distances,
        LightRenderer? light,
        GroundMemoryRenderer? memory,
        SdlGpuTexture* nothing)
    {
        ScreenSize smallSize = size.ShrinkBy(2);
        samples.Resize(smallSize);
        mixed.Resize(smallSize);
        uniforms = AirUniforms.From(frame, size, light);
        Push(commandBuffer);

        SdlGpuTextureSamplerBinding shadows = light?.Shadows
            ?? new SdlGpuTextureSamplerBinding { Texture = nothing, Sampler = device.GetPictureSampler() };

        if (memory is { HasStirredAir: true } && uniforms.FogStrength > 0f)
        {
            TakeStirredSamples(commandBuffer, distances, shadows, memory);
        }
        else
        {
            Draw(PicturePass.Begin(commandBuffer, samples.Handle), takeSamples, distances, shadows);
        }

        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, mixed.Handle);
        Draw(renderPass, mixNeighbors, distances, ReadExactly(samples.Handle));
    }

    /// <summary>Lays the air over a picture.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="picture">The world, or what shines in it.</param>
    /// <param name="distances">How far away solid things are.</param>
    /// <param name="isOwnColors">True for what shines by itself. The fog hides it, but adds nothing there.</param>
    public void LayOver(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* picture, SdlGpuTexture* distances, bool isOwnColors)
    {
        uniforms.IsOwnColors = isOwnColors ? 1f : 0f;
        Push(commandBuffer);
        Draw(PicturePass.Continue(commandBuffer, picture), layOver, distances, ReadExactly(mixed.Handle));
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, takeStirredSamples);
        SdlGpu.ReleasePipeline(device.Handle, layOver);
        SdlGpu.ReleasePipeline(device.Handle, mixNeighbors);
        SdlGpu.ReleasePipeline(device.Handle, takeSamples);
        mixed.Dispose();
        samples.Dispose();
    }

    /// <summary>
    /// Takes samples in which the lumps of the fog and what opens it are one number. All later passes then only have to use that in full.
    /// </summary>
    private void TakeStirredSamples(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* distances, SdlGpuTextureSamplerBinding shadows, GroundMemoryRenderer memory)
    {
        if (takeStirredSamples == null)
        {
            takeStirredSamples = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("WholePicture", "StirredAirSamples")
            {
                SamplerCount = StirredSlot + 1,
                FragmentUniformBufferCount = 1,
                ColorFormat = LampRenderer.LightFormat,
            });
        }

        StirredAirUniforms stirred = new() { Air = uniforms, Memory = memory.Uniforms };
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &stirred, (uint)sizeof(StirredAirUniforms));
        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, samples.Handle);
        SdlGpuTextureSamplerBinding air = memory.Air;
        SdlGpu.BindFragmentSamplers(renderPass, StirredSlot, in air, bindingCount: 1);
        Draw(renderPass, takeStirredSamples, distances, shadows);
        uniforms.FogLumps = 1f;
        Push(commandBuffer);
    }

    private SdlGpuTextureSamplerBinding ReadExactly(SdlGpuTexture* picture)
    {
        return new SdlGpuTextureSamplerBinding { Texture = picture, Sampler = device.GetSampler(TextureFilter.Pixelated) };
    }

    private void Push(SdlGpuCommandBuffer* commandBuffer)
    {
        AirUniforms pushed = uniforms;
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &pushed, (uint)sizeof(AirUniforms));
    }

    /// <summary>Draws a whole picture from the distances and one other picture, and ends the pass.</summary>
    private void Draw(SdlGpuRenderPass* renderPass, SdlGpuPipeline* pipeline, SdlGpuTexture* distances, SdlGpuTextureSamplerBinding other)
    {
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.BindPicture(renderPass, slot: 0, distances, device.GetSampler(TextureFilter.Pixelated));
        SdlGpu.BindFragmentSamplers(renderPass, firstSlot: 1, in other, bindingCount: 1);
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
    }
}
