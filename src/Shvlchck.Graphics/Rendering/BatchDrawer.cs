// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws a part of a plan, in its order.</summary>
internal static unsafe class BatchDrawer
{
    /// <summary>Draws the part. It ends the pass, and all others that it needs.</summary>
    /// <typeparam name="TPainter">A struct, so that nothing has to be made for each picture.</typeparam>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The first pass on the canvas.</param>
    /// <param name="canvas">What starts the other passes.</param>
    /// <param name="scene">The things to draw.</param>
    /// <param name="part">Which of them to draw.</param>
    /// <param name="painter">What decides how they are drawn.</param>
    public static void Draw<TPainter>(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        in Scene scene,
        in DrawPart part,
        in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        SdlGpuPipeline* boundPipeline = null;
        int depthClearsLeft = part.DepthClearCount;
        painter.StartPass(renderPass);

        foreach (DrawBatch batch in scene.Plan.Batches.Slice(part.FirstBatch, part.BatchCount))
        {
            if (batch.ClearsDepth)
            {
                SdlGpu.EndRenderPass(renderPass);
                depthClearsLeft--;
                renderPass = canvas.BeginNextPass(commandBuffer, isLast: depthClearsLeft == 0);
                boundPipeline = null;
                painter.StartPass(renderPass);
            }

            SdlGpuPipeline* pipeline = painter.GetPipeline(batch, scene.List);

            if (pipeline != boundPipeline)
            {
                SdlGpu.BindPipeline(renderPass, pipeline);
                boundPipeline = pipeline;
            }

            if (batch.Kind == DrawKind.Sprite)
            {
                DrawCommands.DrawSprites(renderPass, batch, scene);
            }
            else
            {
                MeshInstance mesh = scene.List.Meshes[batch.First];
                DrawCommands.BindTexture(renderPass, mesh.Texture);
                DrawCommands.DrawMesh(commandBuffer, renderPass, mesh);
            }
        }

        SdlGpu.EndRenderPass(renderPass);
    }
}
