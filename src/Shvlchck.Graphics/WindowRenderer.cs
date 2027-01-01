// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;
using Shvlchck.Platform;

namespace Shvlchck.Graphics;

/// <summary>Shows frames in one window.</summary>
/// <remarks>Dispose it before the graphics device and the window, on the thread that created the window.</remarks>
internal sealed unsafe class WindowRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly PlatformWindow window;
    private readonly SceneRenderer scene;
    private readonly SdlGpuTextureFormat format;
    private bool isDisposed;

    public WindowRenderer(GraphicsDevice device, PlatformWindow window, EdgeSmoothing smoothing)
    {
        this.device = device;
        this.window = window;

        if (!SdlGpu.ClaimWindow(device.Handle, window.Handle))
        {
            throw SdlGpuError.Create("Could not connect the window to the graphics card.");
        }

        format = SdlGpu.GetSwapchainTextureFormat(device.Handle, window.Handle);
        scene = new SceneRenderer(device, format, smoothing.ChooseSampleCount(device, format));
    }

    /// <summary>Draws the frame and shows it, waiting for the display when it is not ready for another picture.</summary>
    /// <remarks>Does nothing when the window has no visible area.</remarks>
    public void Present(Frame frame)
    {
        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
        SdlGpuTexture* texture = WaitForDisplay(commandBuffer, out ScreenSize size);

        if (texture != null)
        {
            DrawScene(commandBuffer, texture, size, frame);
        }

        Submit(commandBuffer);
    }

    /// <summary>Draws the frame, shows it in the window and gives back the same picture. This is slow, and only for tests.</summary>
    /// <remarks>
    /// Nobody can read the picture of a window itself. So this draws on another one with the same pixels, and copies that into the window.
    /// </remarks>
    /// <exception cref="ShvlchckException">Thrown when the window has no visible area, or the graphics card fails.</exception>
    public Image PresentAndRead(Frame frame)
    {
        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
        SdlGpuTexture* texture = WaitForDisplay(commandBuffer, out ScreenSize size);

        if (texture == null)
        {
            Submit(commandBuffer);
            throw new ShvlchckException(GraphicsErrorCodes.DrawingFailed, "The window has no visible area, so there is no picture of it.");
        }

        using ReadablePicture picture = new(device, size, format, SdlGpuTextureUsages.Sampler);
        DrawScene(commandBuffer, picture.Texture, size, frame);
        SdlGpuBlitInfo copy = SdlGpuBlitInfo.ForWhole(picture.Texture, texture, size);
        SdlGpu.BlitTexture(commandBuffer, in copy);
        Image image = WindowPixels.ToImage(picture.SubmitAndRead(commandBuffer), size, format);
        picture.EndReading();
        return image;
    }

    /// <summary>Creates what <see cref="Present(VideoPainter, in VideoPlanes)"/> needs for one video.</summary>
    public VideoPainter CreateVideoPainter(ScreenSize videoSize)
    {
        return new VideoPainter(device, videoSize, format);
    }

    /// <summary>Shows the next picture of a video, waiting for the display when it is not ready for another picture.</summary>
    /// <param name="painter">What <see cref="CreateVideoPainter"/> gave for this video.</param>
    /// <param name="picture">The picture.</param>
    public void Present(VideoPainter painter, in VideoPlanes picture)
    {
        SdlGpuCommandBuffer* commandBuffer = device.StartCommands();
        painter.Upload(commandBuffer, picture);
        PresentLastPicture(commandBuffer, painter);
    }

    /// <summary>Shows the last picture of a video once more, or black when there is none.</summary>
    public void Present(VideoPainter painter)
    {
        PresentLastPicture(device.StartCommands(), painter);
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        scene.Dispose();
        SdlGpu.ReleaseWindow(device.Handle, window.Handle);
    }

    /// <summary>Gives the next picture of the window, or null when the window has no visible area.</summary>
    private SdlGpuTexture* WaitForDisplay(SdlGpuCommandBuffer* commandBuffer, out ScreenSize size)
    {
        if (!SdlGpu.WaitAndAcquireSwapchainTexture(
            commandBuffer, window.Handle, out SdlGpuTexture* texture, out uint width, out uint height))
        {
            // Read SDL's error before cleaning up, because cleaning up can replace it.
            Exception error = SdlGpuError.Create("Could not get the window's next picture.");
            SdlGpu.CancelCommandBuffer(commandBuffer);
            throw error;
        }

        size = new ScreenSize((int)width, (int)height);
        return texture;
    }

    private void PresentLastPicture(SdlGpuCommandBuffer* commandBuffer, VideoPainter painter)
    {
        SdlGpuTexture* texture = WaitForDisplay(commandBuffer, out ScreenSize size);

        if (texture != null)
        {
            painter.Draw(commandBuffer, texture, size);
        }

        Submit(commandBuffer);
    }

    private static void Submit(SdlGpuCommandBuffer* commandBuffer)
    {
        if (!SdlGpu.SubmitCommandBuffer(commandBuffer))
        {
            throw SdlGpuError.Create("Could not show a frame.");
        }
    }

    private void DrawScene(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* texture, ScreenSize size, Frame frame)
    {
        try
        {
            scene.Draw(commandBuffer, texture, size, frame);
        }
        catch
        {
            // SDL does not allow a command buffer to be canceled once it holds a window picture.
            SdlGpu.SubmitCommandBuffer(commandBuffer);
            throw;
        }
    }
}
