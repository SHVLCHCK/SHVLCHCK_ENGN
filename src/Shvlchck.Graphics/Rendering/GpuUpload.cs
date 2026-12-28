// 261227_code
// 261227_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Copies things to the graphics card once, before they are drawn.</summary>
internal static unsafe class GpuUpload
{
    /// <summary>Copies a picture with its smaller copies, and scales its colors by their alpha on the way.</summary>
    public static void ToTexture(GraphicsDevice device, Texture texture, Image image)
    {
        PackedColor[] pixels = Premultiply(MemoryMarshal.Cast<byte, PackedColor>(image.Pixels));
        int width = image.Width;
        int height = image.Height;
        ToTexture(device, texture, level: 0, pixels, width, height);

        for (int level = 1; level <= texture.SmallerCopies; level++)
        {
            pixels = SmallerCopy.Create(pixels, width, height);
            width = SmallerCopy.Halve(width);
            height = SmallerCopy.Halve(height);
            ToTexture(device, texture, level, pixels, width, height);
        }
    }

    /// <summary>Copies bytes to the start of a buffer.</summary>
    public static void ToBuffer(GraphicsDevice device, SdlGpuBuffer* buffer, ReadOnlySpan<byte> bytes)
    {
        SdlGpuTransferBuffer* transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, bytes.Length);

        try
        {
            bytes.CopyTo(Map(device, transferBuffer, bytes.Length));
            SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);

            SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
            AddToBuffer(commandBuffer, transferBuffer, buffer, bytes.Length, cycle: false);
            Submit(commandBuffer);
        }
        finally
        {
            SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
        }
    }

    /// <summary>Adds the command that copies the start of a transfer buffer to the start of a buffer.</summary>
    public static void AddToBuffer(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuTransferBuffer* transferBuffer,
        SdlGpuBuffer* buffer,
        int length,
        bool cycle)
    {
        SdlGpuTransferBufferLocation source = new() { TransferBuffer = transferBuffer };
        SdlGpuBufferRegion destination = new() { Buffer = buffer, Size = (uint)length };

        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        SdlGpu.UploadToBuffer(copyPass, in source, in destination, cycle);
        SdlGpu.EndCopyPass(copyPass);
    }

    /// <summary>Gives the memory of a transfer buffer. Unmap the buffer when the memory has been filled or read.</summary>
    public static Span<byte> Map(
        GraphicsDevice device, SdlGpuTransferBuffer* transferBuffer, int length, bool cycle = false)
    {
        void* memory = SdlGpu.MapTransferBuffer(device.Handle, transferBuffer, cycle);
        SdlGpuError.ThrowIfNull(memory, "Could not open the memory that is shared with the graphics card.");
        return new Span<byte>(memory, length);
    }

    /// <param name="device">The graphics card.</param>
    /// <param name="texture">Where the pixels go.</param>
    /// <param name="level">The number of the copy. 0 is the whole picture, and each next one is half as wide and high.</param>
    /// <param name="pixels">The rows of this copy.</param>
    /// <param name="width">The width of this copy.</param>
    /// <param name="height">The height of this copy.</param>
    private static void ToTexture(
        GraphicsDevice device, Texture texture, int level, ReadOnlySpan<PackedColor> pixels, int width, int height)
    {
        ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(pixels);
        SdlGpuTransferBuffer* transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, bytes.Length);

        try
        {
            bytes.CopyTo(Map(device, transferBuffer, bytes.Length));
            SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);

            SdlGpuTextureTransferInfo source = new() { TransferBuffer = transferBuffer };
            SdlGpuTextureRegion destination = new()
            {
                Texture = texture.Handle,
                MipLevel = (uint)level,
                Width = (uint)width,
                Height = (uint)height,
                Depth = 1,
            };

            SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
            SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
            SdlGpu.UploadToTexture(copyPass, in source, in destination, cycle: false);
            SdlGpu.EndCopyPass(copyPass);
            Submit(commandBuffer);
        }
        finally
        {
            SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
        }
    }

    private static PackedColor[] Premultiply(ReadOnlySpan<PackedColor> source)
    {
        PackedColor[] pixels = new PackedColor[source.Length];

        for (int index = 0; index < source.Length; index++)
        {
            pixels[index] = source[index].Premultiply();
        }

        return pixels;
    }

    private static void Submit(SdlGpuCommandBuffer* commandBuffer)
    {
        if (!SdlGpu.SubmitCommandBuffer(commandBuffer))
        {
            throw SdlGpuError.Create("Could not copy data to the graphics card.");
        }
    }
}
