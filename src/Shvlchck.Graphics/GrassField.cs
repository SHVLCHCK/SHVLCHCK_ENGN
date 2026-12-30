// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics;

/// <summary>The places of all blades of a meadow. Create it with <see cref="GraphicsDevice.CreateGrassField"/>, and draw it with a <see cref="Grass"/>.</summary>
/// <remarks>It stays on the graphics card until the game ends or <see cref="Dispose"/> frees it. Each blade takes 20 bytes there.</remarks>
public sealed unsafe class GrassField : IDisposable, ICardMemory
{
    /// <summary>The most blades that one field can have.</summary>
    public const int MostBlades = 2_000_000;

    private readonly CopyGroup[] groups;

    internal GrassField(GraphicsDevice device, GrassBlade[] blades, CopyGroup[] groups, bool hasCard)
    {
        Device = device;
        this.groups = groups;
        BladeCount = blades.Length;

        if (hasCard && blades.Length > 0)
        {
            Handle = device.CreateBuffer(SdlGpuBufferUsages.Vertex, blades.Length * sizeof(GrassBlade));
        }
    }

    /// <summary>Gets how many blades there are.</summary>
    public int BladeCount { get; }

    /// <summary>The graphics device that made it.</summary>
    internal GraphicsDevice Device { get; }

    internal bool IsFreed { get; private set; }

    /// <summary>Neighbors that are drawn or left out together. The first blades of each group are spread over all of it.</summary>
    internal ReadOnlySpan<CopyGroup> Groups => groups;

    internal SdlGpuBuffer* Handle { get; private set; }

    /// <summary>Frees the memory that the field takes on the graphics card. It cannot be drawn after this.</summary>
    public void Dispose()
    {
        if (!IsFreed)
        {
            IsFreed = true;
            Device.Free(this);
        }
    }

    internal void Fill(GrassBlade[] blades)
    {
        if (Handle != null)
        {
            GpuUpload.ToBuffer(Device, Handle, MemoryMarshal.AsBytes<GrassBlade>(blades));
        }
    }

    void ICardMemory.Release()
    {
        SdlGpu.ReleaseBuffer(Device.Handle, Handle);
        Handle = null;
    }
}
