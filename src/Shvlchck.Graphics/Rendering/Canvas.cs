// 261228_code
// 261228_documentation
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
    private ScreenSize size;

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

    /// <summary>The picture as it was at the end of the last pass that ended with <see cref="PassEnd.PictureBehind"/>.</summary>
    public SdlGpuTexture* PictureBehind => picture.Behind;

    /// <summary>The same for the second picture, or the first one again when there is only one.</summary>
    public SdlGpuTexture* SecondPictureBehind => (secondPicture ?? picture).Behind;

    /// <summary>Gets ready to draw on another picture. Do this before the first pass.</summary>
    public void Prepare(SdlGpuTexture* target, ScreenSize newSize)
    {
        size = newSize;
        depths.Resize(size);
        picture.Prepare(target, size);
    }

    /// <summary>Gets ready to draw on two other pictures of the same size.</summary>
    public void Prepare(SdlGpuTexture* target, SdlGpuTexture* secondTarget, ScreenSize newSize)
    {
        Prepare(target, newSize);
        secondPicture?.Prepare(secondTarget, newSize);
    }

    /// <summary>Starts with nothing but the background.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="background">The color of the background.</param>
    /// <param name="end">What must be left when this pass ends.</param>
    public SdlGpuRenderPass* BeginFirstPass(SdlGpuCommandBuffer* commandBuffer, Color background, PassEnd end)
    {
        SdlGpuColorTargetInfo first = picture.StartWith(background, end);
        SdlGpuColorTargetInfo second = secondPicture?.StartWith(background, end) ?? default;
        return BeginPass(commandBuffer, first, second, end, SdlGpuLoadOperation.Clear, cycleDepth: true);
    }

    /// <summary>Continues on the same picture, but forgets how near everything is.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="end">What must be left when this pass ends.</param>
    public SdlGpuRenderPass* BeginNextPass(SdlGpuCommandBuffer* commandBuffer, PassEnd end)
    {
        SdlGpuColorTargetInfo first = picture.Continue(end);
        SdlGpuColorTargetInfo second = secondPicture?.Continue(end) ?? default;
        return BeginPass(commandBuffer, first, second, end, SdlGpuLoadOperation.Clear, cycleDepth: false);
    }

    /// <summary>Continues on the same picture after a pass that ended with <see cref="PassEnd.PictureBehind"/>. Everything keeps its depth.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="end">What must be left when this pass ends.</param>
    public SdlGpuRenderPass* ContinuePass(SdlGpuCommandBuffer* commandBuffer, PassEnd end)
    {
        SdlGpuColorTargetInfo first = picture.Continue(end);
        SdlGpuColorTargetInfo second = secondPicture?.Continue(end) ?? default;
        return BeginPass(commandBuffer, first, second, end, SdlGpuLoadOperation.Load, cycleDepth: false);
    }

    /// <summary>Gets <see cref="PictureBehind"/> ready to read, after a pass that ended with it.</summary>
    public void KeepPictureBehind(SdlGpuCommandBuffer* commandBuffer)
    {
        picture.KeepBehind(commandBuffer);
        secondPicture?.KeepBehind(commandBuffer);
    }

    public void Dispose()
    {
        secondPicture?.Dispose();
        picture.Dispose();
        depths.Dispose();
    }

    private SdlGpuRenderPass* BeginPass(
        SdlGpuCommandBuffer* commandBuffer,
        in SdlGpuColorTargetInfo first,
        in SdlGpuColorTargetInfo second,
        PassEnd end,
        SdlGpuLoadOperation depthStart,
        bool cycleDepth)
    {
        SdlGpuDepthStencilTargetInfo depthTarget = new()
        {
            Texture = depths.Handle,

            // The farthest possible depth. CameraPose explains why it is 0.
            ClearDepth = 0f,
            LoadOperation = depthStart,
            StoreOperation = end == PassEnd.PictureBehind ? SdlGpuStoreOperation.Store : SdlGpuStoreOperation.DoNotCare,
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
