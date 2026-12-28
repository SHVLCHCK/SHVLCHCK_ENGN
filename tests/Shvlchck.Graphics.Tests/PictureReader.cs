// 261228_code
// 261228_documentation
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Tests;

/// <summary>Reads the numbers of a picture that is only on the graphics card.</summary>
internal static unsafe class PictureReader
{
    /// <summary>Adds the command that copies the picture, sends all commands and waits for the numbers.</summary>
    /// <typeparam name="TPixel">What one pixel is made of.</typeparam>
    /// <param name="device">The device.</param>
    /// <param name="commandBuffer">The commands that draw the picture. This sends them.</param>
    /// <param name="picture">The picture.</param>
    /// <param name="size">Its size.</param>
    public static TPixel[] Read<TPixel>(
        GraphicsDevice device, SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* picture, ScreenSize size)
        where TPixel : unmanaged
    {
        int length = size.Width * size.Height * sizeof(TPixel);
        SdlGpuTransferBuffer* download = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Download, length);
        AddDownload(commandBuffer, picture, size, download);

        SdlGpuFence* fence = SdlGpu.SubmitCommandBufferAndAcquireFence(commandBuffer);
        SdlGpu.WaitForFences(device.Handle, waitForAll: true, &fence, fenceCount: 1);
        SdlGpu.ReleaseFence(device.Handle, fence);

        ReadOnlySpan<byte> bytes = new(SdlGpu.MapTransferBuffer(device.Handle, download, cycle: false), length);
        TPixel[] pixels = MemoryMarshal.Cast<byte, TPixel>(bytes).ToArray();
        SdlGpu.UnmapTransferBuffer(device.Handle, download);
        SdlGpu.ReleaseTransferBuffer(device.Handle, download);
        return pixels;
    }

    private static void AddDownload(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* picture, ScreenSize size, SdlGpuTransferBuffer* download)
    {
        SdlGpuTextureRegion source = new()
        {
            Texture = picture,
            Width = (uint)size.Width,
            Height = (uint)size.Height,
            Depth = 1,
        };
        SdlGpuTextureTransferInfo destination = new() { TransferBuffer = download };
        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        SdlGpu.DownloadFromTexture(copyPass, in source, in destination);
        SdlGpu.EndCopyPass(copyPass);
    }
}
