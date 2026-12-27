// 261227_code
// 261227_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Holds a list of the current frame on the graphics card, one entry for each thing to draw. It grows when it is too small.</summary>
/// <typeparam name="TInstance">What a shader reads for one thing, in the same order.</typeparam>
internal sealed unsafe class InstanceBuffer<TInstance>(GraphicsDevice device) : IDisposable
    where TInstance : unmanaged
{
    private const int SmallestCapacity = 1024;

    private int capacity;
    private SdlGpuTransferBuffer* transferBuffer;

    /// <summary>The entries, or null before the first upload.</summary>
    public SdlGpuBuffer* Handle { get; private set; }

    /// <summary>Gives memory for the entries. Fill all of it, and then call <see cref="Upload"/>.</summary>
    /// <param name="count">How many entries there will be, at least 1.</param>
    public Span<TInstance> Map(int count)
    {
        EnsureCapacity(count);

        // Cycling gives other memory while the graphics card is still busy with the entries of an earlier frame.
        return MemoryMarshal.Cast<byte, TInstance>(
            GpuUpload.Map(device, transferBuffer, count * sizeof(TInstance), cycle: true));
    }

    /// <summary>Adds the command that copies the entries to the graphics card. Do this before drawing starts.</summary>
    /// <param name="commandBuffer">The commands of the current frame.</param>
    /// <param name="count">The same number as for <see cref="Map"/>.</param>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, int count)
    {
        SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);
        GpuUpload.AddToBuffer(commandBuffer, transferBuffer, Handle, count * sizeof(TInstance), cycle: true);
    }

    public void Dispose()
    {
        SdlGpu.ReleaseBuffer(device.Handle, Handle);
        SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);
        Handle = null;
        transferBuffer = null;
        capacity = 0;
    }

    private void EnsureCapacity(int count)
    {
        if (count <= capacity)
        {
            return;
        }

        int newCapacity = Math.Max(count, Math.Max(SmallestCapacity, capacity * 2));
        int length = checked(newCapacity * sizeof(TInstance));

        Dispose();
        Handle = device.CreateBuffer(SdlGpuBufferUsages.Vertex, length);
        transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, length);
        capacity = newCapacity;
    }
}
