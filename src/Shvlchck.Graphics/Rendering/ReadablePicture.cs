// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>A picture on the graphics card that can be drawn on and then read back.</summary>
/// <remarks>Dispose it before the graphics device.</remarks>
internal sealed unsafe class ReadablePicture : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly ScreenSize size;
    private readonly SdlGpuTransferBuffer* transferBuffer;
    private bool isDisposed;

    /// <param name="device">The graphics device.</param>
    /// <param name="size">The size in pixels.</param>
    /// <param name="format">The kind of pixels, with four bytes for each.</param>
    /// <param name="usages">What it is for besides drawing on it.</param>
    public ReadablePicture(GraphicsDevice device, ScreenSize size, SdlGpuTextureFormat format, SdlGpuTextureUsages usages = default)
    {
        this.device = device;
        this.size = size;

        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = format,
            Usage = SdlGpuTextureUsages.ColorTarget | usages,
            Width = (uint)size.Width,
            Height = (uint)size.Height,
            LayerCountOrDepth = 1,
            LevelCount = 1,
        };

        Texture = SdlGpu.CreateTexture(device.Handle, in createInfo);
        SdlGpuError.ThrowIfNull(Texture, $"Could not make a {size.Width} by {size.Height} picture to draw on.");
        transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Download, PixelsLength);
    }

    /// <summary>What to draw on.</summary>
    public SdlGpuTexture* Texture { get; }

    private int PixelsLength => size.Width * size.Height * Image.BytesPerPixel;

    /// <summary>Sends the commands that draw the picture to the graphics card, and waits until they are done.</summary>
    /// <returns>The four bytes of each pixel, in the order of the format. They are there until <see cref="EndReading"/>.</returns>
    public ReadOnlySpan<byte> SubmitAndRead(SdlGpuCommandBuffer* commandBuffer)
    {
        AddDownload(commandBuffer);
        SubmitAndWait(commandBuffer);
        return GpuUpload.Map(device, transferBuffer, PixelsLength);
    }

    public void EndReading()
    {
        SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
        SdlGpu.ReleaseTexture(device.Handle, Texture);
    }

    private void AddDownload(SdlGpuCommandBuffer* commandBuffer)
    {
        SdlGpuTextureRegion source = new()
        {
            Texture = Texture,
            Width = (uint)size.Width,
            Height = (uint)size.Height,
            Depth = 1,
        };
        SdlGpuTextureTransferInfo destination = new() { TransferBuffer = transferBuffer };

        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        SdlGpu.DownloadFromTexture(copyPass, in source, in destination);
        SdlGpu.EndCopyPass(copyPass);
    }

    private void SubmitAndWait(SdlGpuCommandBuffer* commandBuffer)
    {
        SdlGpuFence* fence = SdlGpu.SubmitCommandBufferAndAcquireFence(commandBuffer);
        SdlGpuError.ThrowIfNull(fence, "Could not draw a picture.");
        bool isDone = SdlGpu.WaitForFences(device.Handle, waitForAll: true, &fence, fenceCount: 1);

        if (!isDone)
        {
            // Read SDL's error before cleaning up, because cleaning up can replace it.
            Exception error = SdlGpuError.Create("The graphics card did not finish a picture.");
            SdlGpu.ReleaseFence(device.Handle, fence);
            throw error;
        }

        SdlGpu.ReleaseFence(device.Handle, fence);
    }
}
