// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How steep the rings of one water are, on the graphics card. Its size changes only when it has to show other rings.</summary>
internal sealed unsafe class RingPicture(GraphicsDevice device) : IDisposable
{
    private int columns;
    private int rows;
    private SdlGpuTransferBuffer* transferBuffer;

    public SdlGpuTexture* Handle { get; private set; }

    /// <summary>Adds the command that copies the rings to the graphics card. Do this before drawing starts.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="rings">The rings.</param>
    /// <param name="blend">How far the picture is between their last two steps.</param>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, WaterRings rings, float blend)
    {
        Resize(rings.Columns, rings.Rows);

        // Cycling gives other memory while the graphics card is still busy with the rings of an earlier frame.
        Span<byte> memory = GpuUpload.Map(device, transferBuffer, FindLength(), cycle: true);
        rings.WriteSlopes(MemoryMarshal.Cast<byte, HalfVector2>(memory), blend);
        SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);

        SdlGpuTextureTransferInfo source = new() { TransferBuffer = transferBuffer };
        SdlGpuTextureRegion destination = new() { Texture = Handle, Width = (uint)columns, Height = (uint)rows, Depth = 1 };
        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        SdlGpu.UploadToTexture(copyPass, in source, in destination, cycle: true);
        SdlGpu.EndCopyPass(copyPass);
    }

    public void Dispose()
    {
        SdlGpu.ReleaseTexture(device.Handle, Handle);
        SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
        Handle = null;
        transferBuffer = null;
    }

    private void Resize(int newColumns, int newRows)
    {
        if (Handle != null && newColumns == columns && newRows == rows)
        {
            return;
        }

        Dispose();
        columns = newColumns;
        rows = newRows;

        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = SdlGpuTextureFormat.RgFloat16,
            Usage = SdlGpuTextureUsages.Sampler,
            Width = (uint)columns,
            Height = (uint)rows,
            LayerCountOrDepth = 1,
            LevelCount = 1,
        };

        Handle = SdlGpu.CreateTexture(device.Handle, in createInfo);
        SdlGpuError.ThrowIfNull(Handle, $"Could not make a {columns} by {rows} texture for rings on water.");
        transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, FindLength());
    }

    private int FindLength()
    {
        return columns * rows * sizeof(HalfVector2);
    }
}
