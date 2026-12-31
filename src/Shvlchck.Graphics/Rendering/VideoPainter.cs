// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the pictures of a video over a whole window, with black bars where the window has another shape.</summary>
/// <remarks>Dispose it before the graphics device.</remarks>
internal sealed unsafe class VideoPainter : IDisposable
{
    private const int PlaneCount = 3;

    /// <summary>Direct3D 12 copies rows only from places that this divides. SDL would otherwise copy each picture once more.</summary>
    private const int RowAlignment = 256;

    /// <summary>The same for the beginning of each plane.</summary>
    private const int PlaneAlignment = 512;

    private readonly GraphicsDevice device;
    private readonly ScreenSize videoSize;
    private readonly SdlGpuPipeline* pipeline;
    private readonly SdlGpuTexture*[] textures = new SdlGpuTexture*[PlaneCount];
    private readonly SdlGpuTransferBuffer* transferBuffer;
    private bool hasPicture;
    private bool isDisposed;

    /// <param name="device">The graphics card.</param>
    /// <param name="videoSize">The size of the video's pictures. Both numbers are even.</param>
    /// <param name="format">The kind of pixels of the window.</param>
    public VideoPainter(GraphicsDevice device, ScreenSize videoSize, SdlGpuTextureFormat format)
    {
        this.device = device;
        this.videoSize = videoSize;
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("WholePicture", "Video")
        {
            SamplerCount = PlaneCount,
            FragmentUniformBufferCount = 1,
            ColorFormat = format,
        });

        for (int plane = 0; plane < PlaneCount; plane++)
        {
            textures[plane] = CreateTexture(GetPlaneSize(plane));
        }

        transferBuffer = device.CreateTransferBuffer(SdlGpuTransferBufferUsage.Upload, GetPlaneOffset(PlaneCount));
    }

    /// <summary>Adds the commands that copy the next picture to the graphics card. Draw it afterwards.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, in VideoPlanes picture)
    {
        if (picture.Size != videoSize)
        {
            throw new ArgumentException("All pictures of a video must have the same size.", nameof(picture));
        }

        Span<byte> memory = GpuUpload.Map(device, transferBuffer, GetPlaneOffset(PlaneCount), cycle: true);
        CopyRows(picture.Brightness, memory, plane: 0);
        CopyRows(picture.Blue, memory, plane: 1);
        CopyRows(picture.Red, memory, plane: 2);
        SdlGpu.UnmapTransferBuffer(device.Handle, transferBuffer);

        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);

        for (int plane = 0; plane < PlaneCount; plane++)
        {
            AddCopy(copyPass, plane);
        }

        SdlGpu.EndCopyPass(copyPass);
        hasPicture = true;
    }

    /// <summary>Draws the last picture, or only black before the first one.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize)
    {
        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, target);

        if (hasPicture)
        {
            VideoUniforms uniforms = VideoUniforms.Fit(videoSize, targetSize);
            SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(VideoUniforms));
            SdlGpu.BindPipeline(renderPass, pipeline);

            for (int plane = 0; plane < PlaneCount; plane++)
            {
                PicturePass.BindPicture(renderPass, (uint)plane, textures[plane], device.GetPictureSampler());
            }

            PicturePass.DrawWholePicture(renderPass);
        }

        SdlGpu.EndRenderPass(renderPass);
    }

    /// <summary>Forgets the last picture, so that only black is drawn.</summary>
    public void Clear()
    {
        hasPicture = false;
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        SdlGpu.ReleaseTransferBuffer(device.Handle, transferBuffer);

        for (int plane = 0; plane < PlaneCount; plane++)
        {
            SdlGpu.ReleaseTexture(device.Handle, textures[plane]);
        }

        SdlGpu.ReleasePipeline(device.Handle, pipeline);
    }

    private static int RoundUp(int length, int alignment)
    {
        return (length + alignment - 1) / alignment * alignment;
    }

    /// <summary>The first plane has the brightness of every pixel, and the other two are half as wide and high.</summary>
    private ScreenSize GetPlaneSize(int plane)
    {
        return plane == 0 ? videoSize : new ScreenSize(videoSize.Width / 2, videoSize.Height / 2);
    }

    /// <summary>Gives where a plane begins in the memory for all of them. The number after the last one gives the whole length.</summary>
    private int GetPlaneOffset(int plane)
    {
        int offset = 0;

        for (int before = 0; before < plane; before++)
        {
            ScreenSize size = GetPlaneSize(before);
            offset += RoundUp(RoundUp(size.Width, RowAlignment) * size.Height, PlaneAlignment);
        }

        return offset;
    }

    private void CopyRows(ReadOnlySpan<byte> rows, Span<byte> memory, int plane)
    {
        ScreenSize size = GetPlaneSize(plane);
        int rowLength = RoundUp(size.Width, RowAlignment);
        memory = memory[GetPlaneOffset(plane)..];

        for (int row = 0; row < size.Height; row++)
        {
            rows.Slice(row * size.Width, size.Width).CopyTo(memory[(row * rowLength)..]);
        }
    }

    private void AddCopy(SdlGpuCopyPass* copyPass, int plane)
    {
        ScreenSize size = GetPlaneSize(plane);
        SdlGpuTextureTransferInfo source = new()
        {
            TransferBuffer = transferBuffer,
            Offset = (uint)GetPlaneOffset(plane),
            PixelsPerRow = (uint)RoundUp(size.Width, RowAlignment),
            RowsPerLayer = (uint)size.Height,
        };
        SdlGpuTextureRegion destination = new()
        {
            Texture = textures[plane],
            Width = (uint)size.Width,
            Height = (uint)size.Height,
            Depth = 1,
        };
        SdlGpu.UploadToTexture(copyPass, in source, in destination, cycle: true);
    }

    private SdlGpuTexture* CreateTexture(ScreenSize size)
    {
        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = SdlGpuTextureFormat.Red8,
            Usage = SdlGpuTextureUsages.Sampler,
            Width = (uint)size.Width,
            Height = (uint)size.Height,
            LayerCountOrDepth = 1,
            LevelCount = 1,
        };
        SdlGpuTexture* texture = SdlGpu.CreateTexture(device.Handle, in createInfo);
        SdlGpuError.ThrowIfNull(texture, $"Could not make a {size.Width} by {size.Height} texture for a video.");
        return texture;
    }
}
