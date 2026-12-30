// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The picture of what is around a place, as the six sides of a cube on the graphics card, and how far taking it has come.</summary>
internal sealed unsafe class SurroundingsMemory : IDisposable
{
    public const uint SideCount = 6;

    /// <summary>The softest copy still needs a few pixels, so that its sides fit together.</summary>
    private const int SmallestCopy = 8;

    private SdlGpuTexture* raw;
    private SdlGpuTexture* finished;

    public SurroundingsMemory(GraphicsDevice device)
    {
        Device = device;
    }

    public GraphicsDevice Device { get; }

    /// <summary>What was seen, with sharp smaller copies. Only the next step reads it.</summary>
    public SdlGpuTexture* Raw => raw;

    /// <summary>What things mirror. Each smaller copy is softer, for rougher things.</summary>
    public SdlGpuTexture* Finished => finished;

    /// <summary>How wide and high each side is, in pixels.</summary>
    public int Size { get; private set; }

    /// <summary>How many copies <see cref="Finished"/> has, with the largest one.</summary>
    public int CopyCount { get; private set; }

    /// <summary>Whether <see cref="Finished"/> has something to mirror.</summary>
    public bool IsReady { get; private set; }

    /// <summary>The next side to draw, or <see cref="SideCount"/> when all are there and only the soft copies are missing.</summary>
    public uint NextSide { get; private set; }

    /// <summary>Whether it is being taken.</summary>
    public bool IsBeingTaken { get; private set; }

    /// <summary>Where <see cref="Finished"/> was taken.</summary>
    public SurroundingsPose Pose { get; private set; }

    /// <summary>Where the one is taken that is not finished yet.</summary>
    public SurroundingsPose NextPose { get; private set; }

    /// <summary>Starts with the first side.</summary>
    public void Begin(in SurroundingsPose pose, int size)
    {
        if (size != Size)
        {
            Resize(size);
        }

        NextPose = pose;
        NextSide = 0;
        IsBeingTaken = true;
    }

    /// <summary>Goes on to the next side.</summary>
    public void FinishSide()
    {
        NextSide++;
    }

    /// <summary>Shows the new picture from here on.</summary>
    public void Finish()
    {
        Pose = NextPose;
        IsBeingTaken = false;
        IsReady = true;
    }

    public void Dispose()
    {
        SdlGpu.ReleaseTexture(Device.Handle, raw);
        SdlGpu.ReleaseTexture(Device.Handle, finished);
        raw = null;
        finished = null;
        IsReady = false;
    }

    private void Resize(int size)
    {
        Dispose();
        Size = size;
        CopyCount = BitOperations.Log2((uint)(size / SmallestCopy)) + 1;
        raw = CreateCube(Device, size, BitOperations.Log2((uint)size) + 1);
        finished = CreateCube(Device, size, CopyCount);
    }

    /// <summary>Makes a texture with six sides that can be drawn on and read.</summary>
    public static SdlGpuTexture* CreateCube(GraphicsDevice device, int size, int copyCount)
    {
        SdlGpuTextureCreateInfo createInfo = new()
        {
            Type = SdlGpuTextureType.Cube,
            Format = LampRenderer.LightFormat,
            Usage = SdlGpuTextureUsages.ColorTarget | SdlGpuTextureUsages.Sampler,
            Width = (uint)size,
            Height = (uint)size,
            LayerCountOrDepth = SideCount,
            LevelCount = (uint)copyCount,
        };
        SdlGpuTexture* cube = SdlGpu.CreateTexture(device.Handle, in createInfo);
        SdlGpuError.ThrowIfNull(cube, $"Could not make a picture of the surroundings with {size} by {size} pixels on each side.");
        return cube;
    }
}
