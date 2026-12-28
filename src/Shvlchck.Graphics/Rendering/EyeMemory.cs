// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the eyes of the player are used to, as a single pixel on the graphics card.</summary>
/// <remarks>The graphics card cannot read what it draws on, so there are two of them that take turns.</remarks>
internal sealed unsafe class EyeMemory : IDisposable
{
    public const SdlGpuTextureFormat Format = SdlGpuTextureFormat.Float32;

    private static readonly ScreenSize OnePixel = new(1, 1);

    private readonly ResizableTexture now;
    private readonly ResizableTexture before;
    private bool isSwapped;

    public EyeMemory(GraphicsDevice device)
    {
        Device = device;
        now = ResizableTexture.CreatePicture(device, Format);
        before = ResizableTexture.CreatePicture(device, Format);
        now.Resize(OnePixel);
        before.Resize(OnePixel);
    }

    public GraphicsDevice Device { get; }

    /// <summary>What counts for the picture that is being drawn.</summary>
    public SdlGpuTexture* Now => (isSwapped ? before : now).Handle;

    public SdlGpuTexture* Before => (isSwapped ? now : before).Handle;

    /// <summary>Makes the last state the one before, so that a new one can be drawn.</summary>
    public void Swap()
    {
        isSwapped = !isSwapped;
    }

    public void Dispose()
    {
        now.Dispose();
        before.Dispose();
    }
}
