// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws only what things give off by themselves. The others leave a hole, because they cover what is behind them.</summary>
/// <param name="Pipelines">The ways to draw this, with or without a haze.</param>
/// <param name="Glows">How each sprite shines, in the order in which they are drawn.</param>
internal readonly unsafe record struct GlowPainter(GlowPipelines Pipelines, InstanceBuffer<Glow> Glows) : IBatchPainter
{
    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        SdlGpuBufferBinding glows = new() { Buffer = Glows.Handle };
        SdlGpu.BindVertexBuffers(renderPass, PipelineFactory.GlowBufferSlot, in glows, bindingCount: 1);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, DrawList list)
    {
        return batch.Kind switch
        {
            DrawKind.Sprite => Pipelines.Sprites,
            DrawKind.SolidMesh => Pipelines.SolidMeshes,
            _ => Pipelines.SeeThroughMeshes,
        };
    }
}
