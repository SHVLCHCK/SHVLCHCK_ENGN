// 270102_code
// 270102_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Copies things to the graphics card once, before they are drawn.</summary>
internal static unsafe class GpuUpload
{
    /// <summary>Copies a picture with its smaller copies, all at once, because each trip to the graphics card takes time of its own.</summary>
    public static void ToTexture(GraphicsDevice device, Texture texture, PreparedPicture picture)
    {
        int length = CountBytes(picture);
        SdlGpuTransferBuffer* transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, length);

        try
        {
            CopyLevels(picture, Map(device, transferBuffer, length));
            SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);

            SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
            SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
            AddLevels(copyPass, transferBuffer, texture, picture);
            SdlGpu.EndCopyPass(copyPass);
            Submit(commandBuffer);
        }
        finally
        {
            SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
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

    private static int CountBytes(PreparedPicture picture)
    {
        int length = 0;

        foreach (PackedColor[] level in picture.Levels)
        {
            length += level.Length * Image.BytesPerPixel;
        }

        return length;
    }

    /// <summary>Writes the picture and its smaller copies one after the other.</summary>
    private static void CopyLevels(PreparedPicture picture, Span<byte> memory)
    {
        foreach (PackedColor[] level in picture.Levels)
        {
            ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(level.AsSpan());
            bytes.CopyTo(memory);
            memory = memory[bytes.Length..];
        }
    }

    /// <summary>Adds the commands that take each copy from its place in the transfer buffer.</summary>
    private static void AddLevels(
        SdlGpuCopyPass* copyPass, SdlGpuTransferBuffer* transferBuffer, Texture texture, PreparedPicture picture)
    {
        int offset = 0;
        int width = picture.Width;
        int height = picture.Height;

        for (int level = 0; level < picture.Levels.Count; level++)
        {
            SdlGpuTextureTransferInfo source = new() { TransferBuffer = transferBuffer, Offset = (uint)offset };
            SdlGpuTextureRegion destination = new()
            {
                Texture = texture.Handle,
                MipLevel = (uint)level,
                Width = (uint)width,
                Height = (uint)height,
                Depth = 1,
            };

            SdlGpu.UploadToTexture(copyPass, in source, in destination, cycle: false);
            offset += picture.Levels[level].Length * Image.BytesPerPixel;
            width = SmallerCopy.Halve(width);
            height = SmallerCopy.Halve(height);
        }
    }

    private static void Submit(SdlGpuCommandBuffer* commandBuffer)
    {
        if (!SdlGpu.SubmitCommandBuffer(commandBuffer))
        {
            throw SdlGpuError.Create("Could not copy data to the graphics card.");
        }
    }
}
