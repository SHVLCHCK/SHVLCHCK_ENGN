// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Spreads the light of very bright things far over the picture.</summary>
/// <remarks>
/// It halves the picture many times, and adds up all of these pictures from the smallest to the largest. So the glare is strongest near
/// what is bright, and gets weaker the farther away it is, without an end that somebody could see.
/// </remarks>
internal sealed unsafe class GlareRenderer : IDisposable
{
    private const int MostPictures = 9;

    /// <summary>The smallest picture has about this many pixels from bottom to top, so that the glare is as wide on every screen.</summary>
    private const int SmallestHeight = 6;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture[] pictures = new ResizableTexture[MostPictures];
    private readonly SdlGpuPipeline* findSource;
    private readonly SdlGpuPipeline* shrink;
    private readonly SdlGpuPipeline* grow;

    public GlareRenderer(GraphicsDevice device)
    {
        this.device = device;

        for (int index = 0; index < pictures.Length; index++)
        {
            pictures[index] = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
        }

        PipelineSettings settings = new("WholePicture", "GlareSource")
        {
            SamplerCount = WorldLightBinder.PictureCount,
            FragmentUniformBufferCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        };
        findSource = PipelineFactory.CreateForWholePicture(device, settings);
        shrink = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "GlareShrink", SamplerCount = 1, FragmentUniformBufferCount = 0 });
        grow = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "GlareGrow", SamplerCount = 1, AddsUp = true });
    }

    /// <summary>Gives how many pictures a glare needs. All of them together have that many times the light of what glares.</summary>
    public static int CountPictures(ScreenSize size)
    {
        int count = 1;

        while (count < MostPictures && size.Height >> (count + 1) >= SmallestHeight)
        {
            count++;
        }

        return count;
    }

    /// <summary>Draws the glare. The effects must be in the first place for numbers already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="world">The world and its light.</param>
    /// <param name="size">The size of the picture.</param>
    /// <returns>The glare, where the whole picture is 1.</returns>
    public SdlGpuTexture* Draw(SdlGpuCommandBuffer* commandBuffer, in EffectsPictures world, ScreenSize size)
    {
        int count = CountPictures(size);
        ScreenSize smallSize = size;

        for (int index = 0; index < count; index++)
        {
            smallSize = smallSize.ShrinkBy(2);
            pictures[index].Resize(smallSize);
        }

        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, pictures[0].Handle);
        SdlGpu.BindPipeline(renderPass, findSource);
        WorldLightBinder.Bind(renderPass, device, world);
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);

        for (int index = 1; index < count; index++)
        {
            renderPass = PicturePass.Begin(commandBuffer, pictures[index].Handle);
            DrawPicture(renderPass, shrink, pictures[index - 1].Handle);
        }

        GrowingUniforms uniforms = new() { Share = 1f };
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(GrowingUniforms));

        for (int index = count - 1; index > 0; index--)
        {
            renderPass = PicturePass.Continue(commandBuffer, pictures[index - 1].Handle);
            DrawPicture(renderPass, grow, pictures[index].Handle);
        }

        return pictures[0].Handle;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, grow);
        SdlGpu.ReleasePipeline(device.Handle, shrink);
        SdlGpu.ReleasePipeline(device.Handle, findSource);

        foreach (ResizableTexture picture in pictures)
        {
            picture.Dispose();
        }
    }

    private void DrawPicture(SdlGpuRenderPass* renderPass, SdlGpuPipeline* pipeline, SdlGpuTexture* source)
    {
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.BindPicture(renderPass, slot: 0, source, device.GetPictureSampler());
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
    }

    /// <summary>The numbers for GlareGrow.frag.hlsl. The fields are in the same order there.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct GrowingUniforms
    {
        public float Share;

        /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
        public Vector3 Unused;
    }
}
