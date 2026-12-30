// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the picture that is there already a little to the side, so that it looks bent.</summary>
/// <remarks>It exists only from the first frame on which something bends the picture, so that other games do not pay for it.</remarks>
internal sealed unsafe class BendRenderer : IDisposable
{
    private const uint CornersPerBend = 4;
    private const uint PlacementSlot = 1;

    /// <summary>The first two belong to the light and the haze, which the next thing may need again.</summary>
    private const uint UniformSlot = 2;

    private readonly GraphicsDevice device;
    private readonly SdlGpuPipeline* pipeline;
    private BendSurroundings surroundings;

    /// <param name="device">The device to draw with.</param>
    /// <param name="format">The kind of pixels in the picture.</param>
    /// <param name="sampleCount">How many samples it keeps for each pixel.</param>
    /// <param name="hasSecondPicture">Whether every pass draws on two pictures.</param>
    public BendRenderer(GraphicsDevice device, SdlGpuTextureFormat format, SdlGpuSampleCount sampleCount, bool hasSecondPicture)
    {
        this.device = device;
        pipeline = PipelineFactory.CreateForBends(device, new PipelineSettings("Bend", hasSecondPicture ? "BendTwice" : "Bend")
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            FragmentUniformBufferCount = UniformSlot + 1,
            SamplerCount = 3,
            ColorFormat = format,
            HasSecondPicture = hasSecondPicture,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
        });
    }

    /// <summary>Gets ready for a frame.</summary>
    public void Prepare(in BendSurroundings newSurroundings)
    {
        surroundings = newSurroundings;
    }

    /// <summary>Bends the picture at one place. The canvas must have the picture behind.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Canvas canvas, in Bend bend)
    {
        BendPlacement placement = BendPlacement.From(bend);
        BendUniforms uniforms = BendUniforms.From(bend, surroundings);
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &placement, (uint)sizeof(BendPlacement));
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(BendUniforms));
        SdlGpu.BindPipeline(renderPass, pipeline);

        SdlGpuSampler* sampler = device.GetPictureSampler();
        PicturePass.BindPicture(renderPass, slot: 0, canvas.PictureBehind, sampler);
        PicturePass.BindPicture(renderPass, slot: 1, canvas.SecondPictureBehind, sampler);
        PicturePass.BindPicture(renderPass, slot: 2, surroundings.Distances, sampler);
        SdlGpu.DrawPrimitives(renderPass, CornersPerBend, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
    }
}
