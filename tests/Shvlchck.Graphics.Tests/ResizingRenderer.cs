// 261228_code
// 261226_documentation
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws pictures of different sizes with the same renderer, as a window does when the player resizes it.</summary>
internal sealed unsafe class ResizingRenderer(GraphicsDevice device, SdlGpuSampleCount sampleCount) : IDisposable
{
    private readonly SceneRenderer scene = new(device, SdlGpuTextureFormat.Rgba8, sampleCount);

    /// <summary>Draws the frame and gives back the bytes of the picture, which must not have see-through parts.</summary>
    public byte[] Draw(Frame frame, ScreenSize size)
    {
        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = SdlGpuTextureFormat.Rgba8,
            Usage = SdlGpuTextureUsages.ColorTarget,
            Width = (uint)size.Width,
            Height = (uint)size.Height,
            LayerCountOrDepth = 1,
            LevelCount = 1,
        };
        SdlGpuTexture* target = SdlGpu.CreateTexture(device.Handle, in createInfo);

        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
        scene.Draw(commandBuffer, target, size, frame);
        uint[] pixels = PictureReader.Read<uint>(device, commandBuffer, target, size);
        SdlGpu.ReleaseTexture(device.Handle, target);
        return MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray();
    }

    public void Dispose()
    {
        scene.Dispose();
    }
}
