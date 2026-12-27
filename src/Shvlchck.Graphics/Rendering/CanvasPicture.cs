// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One picture of a <see cref="Canvas"/>, and the samples of its pixels when edges are smooth.</summary>
internal sealed unsafe class CanvasPicture : IDisposable
{
    /// <summary>The samples of all pixels, or null when everything goes straight to the picture.</summary>
    private readonly ResizableTexture? samples;

    private SdlGpuTexture* target;

    public CanvasPicture(GraphicsDevice device, SdlGpuTextureFormat format, SdlGpuSampleCount sampleCount)
    {
        samples = sampleCount == SdlGpuSampleCount.One
            ? null
            : new ResizableTexture(device, format, SdlGpuTextureUsages.ColorTarget, sampleCount);
    }

    public void Prepare(SdlGpuTexture* newTarget, ScreenSize size)
    {
        target = newTarget;
        samples?.Resize(size);
    }

    /// <summary>Describes the first pass, which starts with nothing but the background.</summary>
    public SdlGpuColorTargetInfo StartWith(Color background, bool isLast)
    {
        SdlGpuColorTargetInfo colorTarget = Create(isLast);
        colorTarget.ClearColor = SdlFColor.FromPremultiplied(background);
        colorTarget.LoadOperation = SdlGpuLoadOperation.Clear;

        // Cycling gives other memory while the graphics card is still busy with an earlier frame. The picture itself is new.
        colorTarget.Cycle = (byte)(samples is null ? 0 : 1);
        return colorTarget;
    }

    /// <summary>Describes a pass that goes on where the last one ended.</summary>
    public SdlGpuColorTargetInfo Continue(bool isLast)
    {
        SdlGpuColorTargetInfo colorTarget = Create(isLast);
        colorTarget.LoadOperation = SdlGpuLoadOperation.Load;
        return colorTarget;
    }

    public void Dispose()
    {
        samples?.Dispose();
    }

    private SdlGpuColorTargetInfo Create(bool isLast)
    {
        if (samples is null)
        {
            return new SdlGpuColorTargetInfo { Texture = target, StoreOperation = SdlGpuStoreOperation.Store };
        }

        // Mixing the samples between two passes would lose them, and the edges in the next pass would not fit together.
        return isLast
            ? new SdlGpuColorTargetInfo
            {
                Texture = samples.Handle,
                StoreOperation = SdlGpuStoreOperation.Resolve,
                ResolveTexture = target,
            }
            : new SdlGpuColorTargetInfo { Texture = samples.Handle, StoreOperation = SdlGpuStoreOperation.Store };
    }
}
