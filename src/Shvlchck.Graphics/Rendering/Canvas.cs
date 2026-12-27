// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Starts the passes that draw on a picture, and keeps the depth of what is drawn. It can smooth the edges of shapes.</summary>
/// <remarks>
/// With one sample for each pixel, everything goes straight to the picture. With four, it goes to a texture of its own, where
/// each pixel keeps four samples. The last pass mixes them and puts the result on the picture.<br/>
/// A canvas can also draw on two pictures at once, which then share the depth.
/// </remarks>
internal sealed unsafe class Canvas : IDisposable
{
    /// <summary>The kind of depth that every canvas keeps.</summary>
    public const SdlGpuTextureFormat DepthFormat = SdlGpuTextureFormat.DepthFloat32;

    private readonly ResizableTexture depths;
    private readonly CanvasPicture picture;
    private readonly CanvasPicture? secondPicture;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel.</param>
    /// <param name="hasSecondPicture">Whether every pass draws on two pictures.</param>
    public Canvas(
        GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool hasSecondPicture = false)
    {
        SampleCount = sampleCount;
        depths = new ResizableTexture(device, DepthFormat, SdlGpuTextureUsages.DepthStencilTarget, sampleCount);
        picture = new CanvasPicture(device, targetFormat, sampleCount);
        secondPicture = hasSecondPicture ? new CanvasPicture(device, targetFormat, sampleCount) : null;
    }

    /// <summary>How many samples it keeps for each pixel.</summary>
    public SdlGpuSampleCount SampleCount { get; }

    /// <summary>Gets ready to draw on another picture. Do this before the first pass.</summary>
    public void Prepare(SdlGpuTexture* target, ScreenSize size)
    {
        depths.Resize(size);
        picture.Prepare(target, size);
    }

    /// <summary>Gets ready to draw on two other pictures of the same size.</summary>
    public void Prepare(SdlGpuTexture* target, SdlGpuTexture* secondTarget, ScreenSize size)
    {
        Prepare(target, size);
        secondPicture?.Prepare(secondTarget, size);
    }

    /// <summary>Starts with nothing but the background.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="background">The color of the background.</param>
    /// <param name="isLast">Whether the picture must be finished when this pass ends.</param>
    public SdlGpuRenderPass* BeginFirstPass(SdlGpuCommandBuffer* commandBuffer, Color background, bool isLast)
    {
        SdlGpuColorTargetInfo first = picture.StartWith(background, isLast);
        SdlGpuColorTargetInfo second = secondPicture?.StartWith(background, isLast) ?? default;
        return BeginPass(commandBuffer, first, second, cycleDepth: true);
    }

    /// <summary>Continues on the same picture, but forgets how near everything is.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="isLast">Whether the picture must be finished when this pass ends.</param>
    public SdlGpuRenderPass* BeginNextPass(SdlGpuCommandBuffer* commandBuffer, bool isLast)
    {
        SdlGpuColorTargetInfo first = picture.Continue(isLast);
        SdlGpuColorTargetInfo second = secondPicture?.Continue(isLast) ?? default;
        return BeginPass(commandBuffer, first, second, cycleDepth: false);
    }

    public void Dispose()
    {
        secondPicture?.Dispose();
        picture.Dispose();
        depths.Dispose();
    }

    private SdlGpuRenderPass* BeginPass(
        SdlGpuCommandBuffer* commandBuffer, in SdlGpuColorTargetInfo first, in SdlGpuColorTargetInfo second, bool cycleDepth)
    {
        SdlGpuDepthStencilTargetInfo depthTarget = new()
        {
            Texture = depths.Handle,

            // The farthest possible depth. CameraPose explains why it is 0.
            ClearDepth = 0f,
            LoadOperation = SdlGpuLoadOperation.Clear,
            StoreOperation = SdlGpuStoreOperation.DoNotCare,
            StencilLoadOperation = SdlGpuLoadOperation.DoNotCare,
            StencilStoreOperation = SdlGpuStoreOperation.DoNotCare,
            Cycle = (byte)(cycleDepth ? 1 : 0),
        };

        ReadOnlySpan<SdlGpuColorTargetInfo> colorTargets = [first, second];
        uint pictureCount = secondPicture is null ? 1u : 2u;
        SdlGpuRenderPass* renderPass =
            SdlGpu.BeginRenderPass(commandBuffer, in colorTargets[0], pictureCount, in depthTarget);
        SdlGpuError.ThrowIfNull(renderPass, "Could not start drawing a frame.");
        return renderPass;
    }
}
