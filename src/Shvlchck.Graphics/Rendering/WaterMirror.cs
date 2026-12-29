// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Has the picture of the world in the mirror of water.</summary>
/// <remarks>It exists only from the first frame on which water mirrors the world, so that other games do not pay for it.</remarks>
internal sealed unsafe class WaterMirror : IDisposable
{
    /// <summary>Where there is nothing. It is far more than any world has.</summary>
    private const float Nothing = 1e30f;

    private readonly ResizableTexture picture;
    private readonly ResizableTexture emptyDistances;

    /// <param name="device">The device to draw with.</param>
    /// <param name="format">The kind of pixels in the picture of the world.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel, as many as the world has.</param>
    public WaterMirror(GraphicsDevice device, SdlGpuTextureFormat format, SdlGpuSampleCount sampleCount)
    {
        picture = ResizableTexture.CreatePicture(device, format);
        emptyDistances = ResizableTexture.CreatePicture(device, DistanceRenderer.Format);
        Canvas = new Canvas(device, format, sampleCount);
    }

    /// <summary>Where the mirrored world is drawn.</summary>
    public Canvas Canvas { get; }

    /// <summary>The finished picture.</summary>
    public SdlGpuTexture* Picture => picture.Handle;

    /// <summary>The size of the picture.</summary>
    public ScreenSize Size { get; private set; }

    /// <summary>
    /// Distances without anything solid. Nobody works them out for the mirror, so smoke has no soft edge there where it meets a wall.
    /// </summary>
    public SdlGpuTexture* EmptyDistances => emptyDistances.Handle;

    /// <summary>Gets ready for a frame.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="pictureSize">The size of the whole picture.</param>
    /// <param name="share">How wide and high the mirror is, as a part of that.</param>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, ScreenSize pictureSize, float share)
    {
        Size = new ScreenSize(FindLength(pictureSize.Width, share), FindLength(pictureSize.Height, share));
        picture.Resize(Size);
        Canvas.Prepare(picture.Handle, Size);
        emptyDistances.Resize(Size);

        SdlGpuColorTargetInfo target = new()
        {
            Texture = emptyDistances.Handle,
            ClearColor = SdlFColor.FromPremultiplied(new Color(Nothing, 0f, 0f)),
            LoadOperation = SdlGpuLoadOperation.Clear,
            StoreOperation = SdlGpuStoreOperation.Store,
        };
        SdlGpuRenderPass* renderPass = SdlGpu.BeginRenderPass(commandBuffer, in target, colorTargetCount: 1, null);
        SdlGpuError.ThrowIfNull(renderPass, "Could not start drawing the mirror of water.");
        SdlGpu.EndRenderPass(renderPass);
    }

    public void Dispose()
    {
        Canvas.Dispose();
        emptyDistances.Dispose();
        picture.Dispose();
    }

    private static int FindLength(int length, float share)
    {
        return Math.Max(1, (int)MathF.Round(length * share));
    }
}
