// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Blurs what is far away on a finished picture of the world, and leaves alone what is near.</summary>
/// <remarks>
/// The blur is made on a picture with half as many pixels in each direction. A point is spread over a disk in two passes: the first one
/// looks at places all over the disk, and the second one at the gaps between them.<br/>
/// It exists only from the first frame with such a blur on, so that other games do not pay for it.
/// </remarks>
internal sealed unsafe class BlurredBackground : IDisposable
{
    /// <summary>How much of the disk the second pass covers, which is about as much as is between two places of the first one.</summary>
    private const float SecondShare = 0.22f;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture source;
    private readonly ResizableTexture spread;
    private readonly ResizableTexture blurredWorld;
    private readonly ResizableTexture blurredOwnColors;
    private readonly SdlGpuPipeline* findSource;
    private readonly SdlGpuPipeline* spreadPoints;
    private readonly SdlGpuPipeline* combine;
    private readonly bool isBright;

    /// <param name="device">The device to draw with.</param>
    /// <param name="format">The kind of pixels in the picture of the world and of what shines in it.</param>
    /// <param name="isBright">Whether the world is on the linear scale already.</param>
    public BlurredBackground(GraphicsDevice device, SdlGpuTextureFormat format, bool isBright)
    {
        this.device = device;
        this.isBright = isBright;
        source = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
        spread = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
        blurredWorld = ResizableTexture.CreatePicture(device, format);
        blurredOwnColors = ResizableTexture.CreatePicture(device, format);

        PipelineSettings settings = new("WholePicture", "BlurSource")
        {
            SamplerCount = 2,
            FragmentUniformBufferCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        };
        findSource = PipelineFactory.CreateForWholePicture(device, settings);
        spreadPoints = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "BlurSpread", SamplerCount = 1 });
        combine = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "BlurResult", SamplerCount = 3, ColorFormat = format });
    }

    /// <summary>Blurs the world.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="blur">The blur.</param>
    /// <param name="world">The world, or what shines in it.</param>
    /// <param name="distances">How far away solid things are.</param>
    /// <param name="size">The size of both.</param>
    /// <param name="isOwnColors">True for what shines by itself, which has a result of its own.</param>
    /// <returns>The picture with the blur.</returns>
    public SdlGpuTexture* Draw(
        SdlGpuCommandBuffer* commandBuffer,
        in BackgroundBlurPose blur,
        SdlGpuTexture* world,
        SdlGpuTexture* distances,
        ScreenSize size,
        bool isOwnColors)
    {
        ResizableTexture result = isOwnColors ? blurredOwnColors : blurredWorld;
        ScreenSize smallSize = size.ShrinkBy(2);
        source.Resize(smallSize);
        spread.Resize(smallSize);
        result.Resize(size);

        BlurredBackgroundUniforms uniforms = BlurredBackgroundUniforms.From(blur, size.Height, isBright);
        Push(commandBuffer, uniforms);
        DrawPicture(commandBuffer, findSource, world, distances, null, source.Handle);
        DrawPicture(commandBuffer, spreadPoints, source.Handle, null, null, spread.Handle);
        Push(commandBuffer, uniforms with { RadiusShare = SecondShare });
        DrawPicture(commandBuffer, spreadPoints, spread.Handle, null, null, source.Handle);
        DrawPicture(commandBuffer, combine, world, distances, source.Handle, result.Handle);
        return result.Handle;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, combine);
        SdlGpu.ReleasePipeline(device.Handle, spreadPoints);
        SdlGpu.ReleasePipeline(device.Handle, findSource);
        blurredOwnColors.Dispose();
        blurredWorld.Dispose();
        spread.Dispose();
        source.Dispose();
    }

    private static void Push(SdlGpuCommandBuffer* commandBuffer, BlurredBackgroundUniforms uniforms)
    {
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(BlurredBackgroundUniforms));
    }

    /// <summary>Draws one picture from up to three others. A picture that is null is left out, and none comes after it.</summary>
    private void DrawPicture(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuPipeline* pipeline,
        SdlGpuTexture* first,
        SdlGpuTexture* second,
        SdlGpuTexture* third,
        SdlGpuTexture* target)
    {
        // Mixing the colors of neighbors would carry something sharp into the blur.
        SdlGpuSampler* exact = device.GetSampler(TextureFilter.Pixelated);
        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, target);
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.BindPicture(renderPass, slot: 0, first, exact);

        if (second != null)
        {
            PicturePass.BindPicture(renderPass, slot: 1, second, exact);
        }

        if (third != null)
        {
            PicturePass.BindPicture(renderPass, slot: 2, third, exact);
        }

        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
    }
}
