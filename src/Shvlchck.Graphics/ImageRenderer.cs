// 270101_code
// 270101_documentation
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics;

/// <summary>Draws frames without a window and gives back the pictures.</summary>
/// <remarks>Dispose it before the graphics device.</remarks>
internal sealed unsafe class ImageRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly ScreenSize size;
    private readonly SceneRenderer scene;
    private readonly ReadablePicture target;
    private bool isDisposed;

    public ImageRenderer(GraphicsDevice device, ScreenSize size, EdgeSmoothing? smoothing = null)
    {
        this.device = device;
        this.size = size;

        const SdlGpuTextureFormat Format = SdlGpuTextureFormat.Rgba8;
        target = new ReadablePicture(device, size, Format);
        smoothing ??= EdgeSmoothing.Off;
        scene = new SceneRenderer(device, Format, smoothing.ChooseSampleCount(device, Format));
    }

    /// <summary>Draws the frame and waits until the picture is ready.</summary>
    public Image Draw(Frame frame)
    {
        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();

        try
        {
            scene.Draw(commandBuffer, target.Texture, size, frame);
        }
        catch
        {
            SdlGpu.CancelCommandBuffer(commandBuffer);
            throw;
        }

        return Finish(commandBuffer);
    }

    /// <summary>Draws one picture of a video as a window of this size would show it.</summary>
    public Image Draw(in VideoPlanes picture)
    {
        using VideoPainter painter = new(device, picture.Size, SdlGpuTextureFormat.Rgba8);
        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
        painter.Upload(commandBuffer, picture);
        painter.Draw(commandBuffer, target.Texture, size);
        return Finish(commandBuffer);
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        scene.Dispose();
        target.Dispose();
    }

    private Image Finish(SdlGpuCommandBuffer* commandBuffer)
    {
        ReadOnlySpan<PackedColor> drawnPixels = MemoryMarshal.Cast<byte, PackedColor>(target.SubmitAndRead(commandBuffer));
        Image image = new(size.Width, size.Height);
        Span<PackedColor> pixels = MemoryMarshal.Cast<byte, PackedColor>(image.Pixels);

        for (int index = 0; index < pixels.Length; index++)
        {
            pixels[index] = drawnPixels[index].Unpremultiply();
        }

        target.EndReading();
        return image;
    }
}
