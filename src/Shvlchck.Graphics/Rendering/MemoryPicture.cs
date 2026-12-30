// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One layer of a <see cref="GroundMemory"/> as a square picture on the graphics card.</summary>
/// <param name="device">The graphics card.</param>
/// <param name="format">What a cell looks like there.</param>
/// <param name="cellLength">How many bytes a cell has.</param>
/// <param name="copyCount">How many copies there are, each half as large as the one before. 1 is only the picture itself.</param>
internal sealed unsafe class MemoryPicture(GraphicsDevice device, SdlGpuTextureFormat format, int cellLength, int copyCount) : IDisposable
{
    /// <summary>Older than any change, so that everything is copied.</summary>
    private const long Never = -1;

    private SdlGpuTransferBuffer* transferBuffer;

    public SdlGpuTexture* Handle { get; private set; }

    /// <summary>How many cells it has along one side.</summary>
    public int Size { get; private set; }

    /// <summary>The last change of the layer that is on the picture.</summary>
    public long LastCopied { get; private set; } = Never;

    /// <summary>Whether something has changed since the last copy. It also gives the picture its size.</summary>
    public bool NeedsCopy(int size, long lastChange)
    {
        if (Handle == null || size != Size)
        {
            Resize(size);
        }

        return lastChange > LastCopied;
    }

    /// <summary>Lets the next copy bring everything, because it is for another memory.</summary>
    public void Forget()
    {
        LastCopied = Never;
    }

    /// <summary>Gives the room for the cells. Cycling gives other memory while the graphics card is still busy with an earlier frame.</summary>
    public Span<byte> Map()
    {
        return GpuUpload.Map(device, transferBuffer, FindLength(), cycle: true);
    }

    public void Unmap()
    {
        SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);
    }

    /// <summary>Adds the command that copies a square part. The rest of the picture stays.</summary>
    public void CopyPart(SdlGpuCopyPass* copyPass, int firstCell, int x, int y, int size)
    {
        SdlGpuTextureTransferInfo source = new() { TransferBuffer = transferBuffer, Offset = (uint)(firstCell * cellLength) };
        SdlGpuTextureRegion destination = new()
        {
            Texture = Handle,
            X = (uint)x,
            Y = (uint)y,
            Width = (uint)size,
            Height = (uint)size,
            Depth = 1,
        };
        SdlGpu.UploadToTexture(copyPass, in source, in destination, cycle: false);
    }

    /// <summary>Makes the smaller copies after everything was copied.</summary>
    public void FinishCopy(SdlGpuCommandBuffer* commandBuffer, long change)
    {
        if (copyCount > 1)
        {
            SdlGpu.GenerateMipmaps(commandBuffer, Handle);
        }

        LastCopied = change;
    }

    public void Dispose()
    {
        SdlGpu.ReleaseTexture(device.Handle, Handle);
        SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
        Handle = null;
        transferBuffer = null;
    }

    private void Resize(int size)
    {
        Dispose();
        Size = size;
        LastCopied = Never;

        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = format,

            // The graphics card draws the smaller copies.
            Usage = copyCount > 1 ? SdlGpuTextureUsages.Sampler | SdlGpuTextureUsages.ColorTarget : SdlGpuTextureUsages.Sampler,
            Width = (uint)size,
            Height = (uint)size,
            LayerCountOrDepth = 1,
            LevelCount = (uint)copyCount,
        };

        Handle = SdlGpu.CreateTexture(device.Handle, in createInfo);
        SdlGpuError.ThrowIfNull(Handle, $"Could not make a {size} by {size} picture for the memory of the ground.");
        transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, FindLength());
    }

    private int FindLength()
    {
        return Size * Size * cellLength;
    }
}
