// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Measures how bright the world is, and lets the eyes of the player adapt to it.</summary>
/// <remarks>It exists only from the first frame with such eyes on.</remarks>
internal sealed unsafe class EyeRenderer : IDisposable
{
    /// <summary>The first picture has 64 by 64 pixels, and each other one half as many in each direction, down to a single one.</summary>
    private const int PictureCount = 7;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture[] pictures = new ResizableTexture[PictureCount];
    private readonly SdlGpuPipeline* measure;
    private readonly SdlGpuPipeline* shrink;
    private readonly SdlGpuPipeline* adapt;

    public EyeRenderer(GraphicsDevice device)
    {
        this.device = device;

        for (int index = 0; index < PictureCount; index++)
        {
            int length = 1 << (PictureCount - 1 - index);
            pictures[index] = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
            pictures[index].Resize(new ScreenSize(length, length));
        }

        PipelineSettings settings = new("WholePicture", "MeasureLight")
        {
            SamplerCount = WorldLightBinder.PictureCount,
            FragmentUniformBufferCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        };
        measure = PipelineFactory.CreateForWholePicture(device, settings);
        shrink = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "GlareShrink", SamplerCount = 1, FragmentUniformBufferCount = 0 });
        adapt = PipelineFactory.CreateForWholePicture(
            device, settings with { FragmentShader = "AdaptEyes", SamplerCount = 2, ColorFormat = EyeMemory.Format });
    }

    /// <summary>Adapts the eyes. The effects must be in the first place for numbers already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="eyes">The eyes.</param>
    /// <param name="pictures">The world and its light.</param>
    /// <returns>A single pixel with how much brighter they see the world, as a power of 2.</returns>
    public SdlGpuTexture* Draw(SdlGpuCommandBuffer* commandBuffer, EyeAdaptation eyes, in EffectsPictures pictures)
    {
        SdlGpuTexture* measured = Measure(commandBuffer, pictures);
        EyeMemory memory = device.GetEyeMemory(eyes);
        memory.Swap();

        EyeUniforms uniforms = EyeUniforms.From(eyes, eyes.TakeSeconds());
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(EyeUniforms));
        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, memory.Now);
        SdlGpu.BindPipeline(renderPass, adapt);
        PicturePass.BindPicture(renderPass, slot: 0, measured, device.GetPictureSampler());
        PicturePass.BindPicture(renderPass, slot: 1, memory.Before, device.GetPictureSampler());
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
        return memory.Now;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, adapt);
        SdlGpu.ReleasePipeline(device.Handle, shrink);
        SdlGpu.ReleasePipeline(device.Handle, measure);

        foreach (ResizableTexture picture in pictures)
        {
            picture.Dispose();
        }
    }

    private SdlGpuTexture* Measure(SdlGpuCommandBuffer* commandBuffer, in EffectsPictures world)
    {
        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, pictures[0].Handle);
        SdlGpu.BindPipeline(renderPass, measure);
        WorldLightBinder.Bind(renderPass, device, world);
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);

        for (int index = 1; index < PictureCount; index++)
        {
            renderPass = PicturePass.Begin(commandBuffer, pictures[index].Handle);
            SdlGpu.BindPipeline(renderPass, shrink);
            PicturePass.BindPicture(renderPass, slot: 0, pictures[index - 1].Handle, device.GetPictureSampler());
            PicturePass.DrawWholePicture(renderPass);
            SdlGpu.EndRenderPass(renderPass);
        }

        return pictures[^1].Handle;
    }
}
