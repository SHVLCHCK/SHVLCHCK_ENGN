// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Decides how the things of a plan are drawn. The world is drawn once in color, and once more to find what shines.</summary>
internal unsafe interface IBatchPainter
{
    /// <summary>Gives the graphics card what all things of a pass share. Each new pass needs this again.</summary>
    void StartPass(SdlGpuRenderPass* renderPass);

    SdlGpuPipeline* GetPipeline(in DrawBatch batch, DrawList list);
}
