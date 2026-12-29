// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One picture of a <see cref="Canvas"/>, and the samples of its pixels when edges are smooth.</summary>
internal sealed unsafe class CanvasPicture : IDisposable
{
    /// <summary>The samples of all pixels, or null when everything goes straight to the picture.</summary>
    private readonly ResizableTexture? samples;

    /// <summary>The picture for shaders that read what is behind them. It has no memory until one does.</summary>
    private ResizableTexture behind;

    /// <summary>
    /// Where the samples are mixed while a pass still reads <see cref="behind"/>, such as for the second of two panes of glass. A pass never
    /// reads what it writes. It has no memory until two things on one frame need it.
    /// </summary>
    private ResizableTexture nextBehind;

    private bool isBehindRead;
    private bool isNextBehindNewer;

    private SdlGpuTexture* target;
    private ScreenSize size;

    public CanvasPicture(GraphicsDevice device, SdlGpuTextureFormat format, SdlGpuSampleCount sampleCount)
    {
        samples = sampleCount == SdlGpuSampleCount.One
            ? null
            : new ResizableTexture(device, format, SdlGpuTextureUsages.ColorTarget, sampleCount);
        behind = ResizableTexture.CreatePicture(device, format);
        nextBehind = ResizableTexture.CreatePicture(device, format);
    }

    /// <summary>The picture at the end of the last pass that ended with <see cref="PassEnd.PictureBehind"/>.</summary>
    public SdlGpuTexture* Behind => behind.Handle;

    public void Prepare(SdlGpuTexture* newTarget, ScreenSize newSize)
    {
        target = newTarget;
        size = newSize;
        samples?.Resize(newSize);
    }

    /// <summary>Describes the first pass, which starts with nothing but the background.</summary>
    public SdlGpuColorTargetInfo StartWith(Color background, PassEnd end)
    {
        isBehindRead = false;
        SdlGpuColorTargetInfo colorTarget = Create(end);
        colorTarget.ClearColor = SdlFColor.FromPremultiplied(background);
        colorTarget.LoadOperation = SdlGpuLoadOperation.Clear;

        // Cycling gives other memory while the graphics card is still busy with an earlier frame. The picture itself is new.
        colorTarget.Cycle = (byte)(samples is null ? 0 : 1);
        return colorTarget;
    }

    /// <summary>Describes a pass that goes on where the last one ended.</summary>
    public SdlGpuColorTargetInfo Continue(PassEnd end)
    {
        SdlGpuColorTargetInfo colorTarget = Create(end);
        colorTarget.LoadOperation = SdlGpuLoadOperation.Load;
        return colorTarget;
    }

    /// <summary>
    /// Copies the picture, because no shader can read what it is just drawing on. With samples there is nothing to do, because mixing them
    /// has made such a copy already.
    /// </summary>
    public void KeepBehind(SdlGpuCommandBuffer* commandBuffer)
    {
        if (samples is not null)
        {
            if (isNextBehindNewer)
            {
                (behind, nextBehind) = (nextBehind, behind);
                isNextBehindNewer = false;
            }

            isBehindRead = true;
            return;
        }

        behind.Resize(size);
        SdlGpuTextureLocation from = new() { Texture = target };
        SdlGpuTextureLocation to = new() { Texture = behind.Handle };
        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        SdlGpu.CopyTexture(copyPass, in from, in to, (uint)size.Width, (uint)size.Height, depth: 1, cycle: true);
        SdlGpu.EndCopyPass(copyPass);
    }

    public void Dispose()
    {
        behind.Dispose();
        nextBehind.Dispose();
        samples?.Dispose();
    }

    private SdlGpuColorTargetInfo Create(PassEnd end)
    {
        if (samples is null)
        {
            return new SdlGpuColorTargetInfo { Texture = target, StoreOperation = SdlGpuStoreOperation.Store };
        }

        // Mixing the samples between two passes would lose them, and the edges in the next pass would not fit together.
        return end switch
        {
            PassEnd.Last => new SdlGpuColorTargetInfo
            {
                Texture = samples.Handle,
                StoreOperation = SdlGpuStoreOperation.Resolve,
                ResolveTexture = target,
            },
            PassEnd.PictureBehind => MixForReading(samples.Handle),
            _ => new SdlGpuColorTargetInfo { Texture = samples.Handle, StoreOperation = SdlGpuStoreOperation.Store },
        };
    }

    /// <summary>Describes a pass that keeps its samples and also mixes them. Things in the same pass may still read the old mix.</summary>
    private SdlGpuColorTargetInfo MixForReading(SdlGpuTexture* sampledTexture)
    {
        ResizableTexture mix = isBehindRead ? nextBehind : behind;
        isNextBehindNewer = isBehindRead;
        mix.Resize(size);

        return new SdlGpuColorTargetInfo
        {
            Texture = sampledTexture,
            StoreOperation = SdlGpuStoreOperation.ResolveAndStore,
            ResolveTexture = mix.Handle,
            CycleResolveTexture = 1,
        };
    }
}
