// 270102_code
// 270102_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws paintings with depth.</summary>
/// <remarks>It exists only from the first frame with such a painting, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
internal sealed unsafe class DeepPictureRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint PlacementSlot = 1;

    /// <summary>The first two belong to the light and the haze, which the next thing may need again.</summary>
    private const uint UniformSlot = 2;
    private const uint Corners = 4;
    private const uint Textures = 2;
    private const int PassCount = 4;

    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount];

    /// <summary>Gives the way to draw a painting in a pass.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass);
        }

        return pipeline;
    }

    /// <summary>Draws one painting. Its pipeline is chosen already.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in DeepPicture picture)
    {
        LivingPicturePlacement placement = DeepPicturePlacement.From(picture);
        DeepPictureUniforms uniforms = DeepPictureUniforms.From(picture);
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &placement, (uint)sizeof(LivingPicturePlacement));
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(DeepPictureUniforms));
        SdlGpuTextureSamplerBinding* bindings = stackalloc[] { Bind(picture.Texture), Bind(picture.Guide) };
        SdlGpu.BindFragmentSamplers(renderPass, firstSlot: 0, in *bindings, Textures);
        SdlGpu.DrawPrimitives(renderPass, Corners, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }
    }

    private static SdlGpuTextureSamplerBinding Bind(Texture texture)
    {
        return new SdlGpuTextureSamplerBinding
        {
            Texture = texture.Handle,
            Sampler = texture.Device.GetSampler(texture.Filter, texture.SmallerCopies > 0),
        };
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass)
    {
        return PipelineFactory.CreateForSpriteSilhouettes(device, new PipelineSettings("LivingPicture", PaintingRenderer.FindLook(pass) + "DeepPicture")
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            FragmentUniformBufferCount = UniformSlot + 1,
            SamplerCount = Textures,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        });
    }
}
