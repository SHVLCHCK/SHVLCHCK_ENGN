// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the world a second time, to find what shines by itself and is not covered.</summary>
/// <remarks>It exists only from the first frame on which something shines, so that other games do not pay for it.</remarks>
internal sealed unsafe class GlowRenderer : IDisposable
{
    private const SdlGpuTextureFormat Format = SdlGpuTextureFormat.Rgba8;

    private readonly GraphicsDevice device;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly ResizableTexture ownColors;
    private readonly ResizableTexture halos;
    private readonly Canvas canvas;
    private readonly GlowPipelines plainPipelines;
    private readonly InstanceBuffer<Glow> glows;
    private readonly BlurredHalo blurredHalo;
    private GlowPipelines? hazyPipelines;

    /// <param name="device">The device to draw with.</param>
    /// <param name="sampleCount">As many as the world has, so that the edges fit together.</param>
    public GlowRenderer(GraphicsDevice device, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.sampleCount = sampleCount;
        ownColors = CreatePicture();
        halos = CreatePicture();
        canvas = new Canvas(device, Format, sampleCount, hasSecondPicture: true);
        plainPipelines = new GlowPipelines(device, Format, sampleCount, hasHaze: false);
        glows = new InstanceBuffer<Glow>(device);
        blurredHalo = new BlurredHalo(device);
    }

    /// <summary>The colors of what shines, without what covers them.</summary>
    public SdlGpuTexture* OwnColors => ownColors.Handle;

    /// <summary>Draws what shines. Give the camera and the haze to the shaders first.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="world">The world, whose sprites are on the graphics card already.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="hasHaze">Whether there is a haze.</param>
    public void DrawOwnColors(SdlGpuCommandBuffer* commandBuffer, in Scene world, ScreenSize size, bool hasHaze)
    {
        UploadGlows(commandBuffer, world);
        ownColors.Resize(size);
        halos.Resize(size);
        canvas.Prepare(ownColors.Handle, halos.Handle, size);

        DrawPart part = world.Plan.PartWithGlow;
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, Color.Black with { Alpha = 0f }, isLast: part.DepthClearCount == 0);
        GlowPipelines pipelines = hasHaze
            ? hazyPipelines ??= new GlowPipelines(device, Format, sampleCount, hasHaze: true)
            : plainPipelines;
        BatchDrawer.Draw(commandBuffer, renderPass, canvas, world, part, new GlowPainter(pipelines, glows));
    }

    /// <summary>Draws the soft halos around what <see cref="DrawOwnColors"/> found.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="reach">How far they reach, in pixels.</param>
    public SdlGpuTexture* DrawHalos(SdlGpuCommandBuffer* commandBuffer, ScreenSize size, float reach)
    {
        return blurredHalo.Draw(commandBuffer, halos.Handle, size, reach);
    }

    public void Dispose()
    {
        hazyPipelines?.Dispose();
        blurredHalo.Dispose();
        glows.Dispose();
        plainPipelines.Dispose();
        canvas.Dispose();
        halos.Dispose();
        ownColors.Dispose();
    }

    private void UploadGlows(SdlGpuCommandBuffer* commandBuffer, in Scene world)
    {
        ReadOnlySpan<int> order = world.Plan.SpriteOrder;
        ReadOnlySpan<Glow> listed = world.List.Glows;
        Span<Glow> memory = glows.Map(order.Length);

        for (int index = 0; index < order.Length; index++)
        {
            memory[index] = listed[order[index]];
        }

        glows.Upload(commandBuffer, order.Length);
    }

    private ResizableTexture CreatePicture()
    {
        return new ResizableTexture(
            device, Format, SdlGpuTextureUsages.ColorTarget | SdlGpuTextureUsages.Sampler, SdlGpuSampleCount.One);
    }
}
