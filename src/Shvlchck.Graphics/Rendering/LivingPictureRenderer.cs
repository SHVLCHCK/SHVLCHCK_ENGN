// 270101_code
// 270101_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws painted pictures that move a little by themselves.</summary>
/// <remarks>It exists only from the first frame with such a picture, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
internal sealed unsafe class LivingPictureRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint PlacementSlot = 1;

    /// <summary>The first two belong to the light and the haze, which the next thing may need again.</summary>
    private const uint UniformSlot = 2;
    private const uint Corners = 4;
    private const int PassCount = 4;

    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount];
    private CameraPose camera;
    private float pictureHeight;

    /// <summary>Gets ready for a frame.</summary>
    public void Prepare(in CameraPose newCamera, int newPictureHeight)
    {
        camera = newCamera;
        pictureHeight = newPictureHeight;
    }

    /// <summary>Gives the way to draw a picture in a pass.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass);
        }

        return pipeline;
    }

    /// <summary>Draws one picture. Its pipeline is chosen already.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in LivingPicture picture)
    {
        float pixelsHigh = MathF.Abs(picture.Size.Y) * pictureHeight / camera.GetViewHeightAt(picture.Position);
        LivingPicturePlacement placement = LivingPicturePlacement.From(picture);
        LivingPictureUniforms uniforms = LivingPictureUniforms.From(picture, pixelsHigh);
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &placement, (uint)sizeof(LivingPicturePlacement));
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(LivingPictureUniforms));
        DrawCommands.BindTexture(renderPass, picture.Texture);
        SdlGpu.DrawPrimitives(renderPass, Corners, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass)
    {
        string look = pass switch
        {
            PaintingPass.Colors => "",
            PaintingPass.BrightLight => "Bright",
            PaintingPass.WhatShines => "Glowing",
            _ => "BrightGlowing",
        };

        return PipelineFactory.CreateForSpriteSilhouettes(device, new PipelineSettings("LivingPicture", look + "LivingPicture")
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            FragmentUniformBufferCount = UniformSlot + 1,
            SamplerCount = 1,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        });
    }
}
