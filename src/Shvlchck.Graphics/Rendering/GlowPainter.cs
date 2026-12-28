// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws only what things give off by themselves. The others leave a hole, because they cover what is behind them.</summary>
/// <param name="Pipelines">The ways to draw this, with or without a haze.</param>
/// <param name="Glows">How each sprite shines, in the order in which they are drawn.</param>
/// <param name="Bends">What bends the picture, or null for a frame without that.</param>
internal readonly unsafe record struct GlowPainter(GlowPipelines Pipelines, GlowBuffer Glows, BendRenderer? Bends) : IBatchPainter
{
    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        Glows.Bind(renderPass);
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
