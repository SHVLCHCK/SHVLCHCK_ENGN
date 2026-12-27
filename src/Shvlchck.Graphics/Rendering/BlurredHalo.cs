// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Turns a picture of what has a halo into the soft halos.</summary>
/// <remarks>
/// It halves the picture until the halo reaches only a few pixels, and blurs that small one. So a large halo takes no longer than a
/// small one.
/// </remarks>
internal sealed unsafe class BlurredHalo : IDisposable
{
    /// <summary>As many pixels as Blur.frag.hlsl looks at to each side.</summary>
    private const float MostReach = 12f;

    /// <summary>After this many times, one pixel stands for 64 by 64, and halving again would lose the shape of the halo.</summary>
    private const int MostHalvings = 6;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture[] smallerPictures = new ResizableTexture[MostHalvings];
    private readonly ResizableTexture blurredAcross;
    private readonly SdlGpuPipeline* shrink;
    private readonly SdlGpuPipeline* blur;

    public BlurredHalo(GraphicsDevice device)
    {
        this.device = device;

        for (int index = 0; index < smallerPictures.Length; index++)
        {
            smallerPictures[index] = CreatePicture();
        }

        blurredAcross = CreatePicture();
        PipelineSettings settings = new("WholePicture", "Shrink")
        {
            SamplerCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        };
        shrink = PipelineFactory.CreateForWholePicture(device, settings);
        blur = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "Blur", FragmentUniformBufferCount = 1 });
    }

    /// <summary>Draws the halos.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="shining">What has a halo.</param>
    /// <param name="size">The size of that picture.</param>
    /// <param name="reach">How far the halo reaches, in pixels of that picture.</param>
    /// <returns>The halos, where the whole picture is 1.</returns>
    public SdlGpuTexture* Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* shining, ScreenSize size, float reach)
    {
        int halvings = CountHalvings(reach);
        ScreenSize smallSize = size;
        SdlGpuTexture* source = shining;

        for (int index = 0; index < halvings; index++)
        {
            smallSize = smallSize.ShrinkBy(2);
            smallerPictures[index].Resize(smallSize);
            DrawPicture(commandBuffer, shrink, source, smallerPictures[index].Handle);
            source = smallerPictures[index].Handle;
        }

        float smallReach = MathF.Min(reach / (1 << halvings), MostReach);
        blurredAcross.Resize(smallSize);
        PushBlur(commandBuffer, new Vector2(1f / smallSize.Width, 0f), smallReach);
        DrawPicture(commandBuffer, blur, source, blurredAcross.Handle);
        PushBlur(commandBuffer, new Vector2(0f, 1f / smallSize.Height), smallReach);
        DrawPicture(commandBuffer, blur, blurredAcross.Handle, source);
        return source;
    }

    /// <summary>Always at least one, because the last step draws on a picture of its own.</summary>
    internal static int CountHalvings(float reach)
    {
        int count = 1;

        while (count < MostHalvings && reach / (1 << count) > MostReach)
        {
            count++;
        }

        return count;
    }

    public void Dispose()
    {
        foreach (ResizableTexture picture in smallerPictures)
        {
            picture.Dispose();
        }

        blurredAcross.Dispose();
        SdlGpu.ReleasePipeline(device.Handle, shrink);
        SdlGpu.ReleasePipeline(device.Handle, blur);
    }

    private static void PushBlur(SdlGpuCommandBuffer* commandBuffer, Vector2 step, float reach)
    {
        BlurUniforms uniforms = new(step, reach);
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(BlurUniforms));
    }

    private void DrawPicture(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuPipeline* pipeline, SdlGpuTexture* source, SdlGpuTexture* target)
    {
        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, target);
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.BindPicture(renderPass, slot: 0, source, device.GetPictureSampler());
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
    }

    private ResizableTexture CreatePicture()
    {
        return new ResizableTexture(
            device,
            LampRenderer.LightFormat,
            SdlGpuTextureUsages.ColorTarget | SdlGpuTextureUsages.Sampler,
            SdlGpuSampleCount.One);
    }
}
