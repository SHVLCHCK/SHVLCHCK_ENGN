// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws a part of a plan, in its order.</summary>
internal static unsafe class BatchDrawer
{
    /// <summary>Says how the first pass of a part must end, which has to be known when it starts.</summary>
    /// <typeparam name="TPainter">A struct, so that nothing has to be made for each picture.</typeparam>
    /// <param name="plan">The plan.</param>
    /// <param name="part">Which part of it to draw.</param>
    /// <param name="painter">What will draw it.</param>
    public static PassEnd FindFirstPassEnd<TPainter>(DrawPlan plan, in DrawPart part, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        return FindPassEnd(GetBatches(plan, part), painter.Bends is not null);
    }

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
        ReadOnlySpan<DrawBatch> batches = GetBatches(scene.Plan, part);
        BendRenderer? bends = painter.Bends;
        SdlGpuPipeline* boundPipeline = null;
        painter.StartPass(renderPass);

        for (int index = 0; index < batches.Length; index++)
        {
            DrawBatch batch = batches[index];
            bool needsPictureBehind = batch.NeedsPictureBehind && bends is not null;

            if (batch.ClearsDepth || needsPictureBehind)
            {
                SdlGpu.EndRenderPass(renderPass);
                PassEnd end = FindPassEnd(batches[(index + 1)..], bends is not null);
                renderPass = BeginPass(commandBuffer, canvas, batch.ClearsDepth, needsPictureBehind, end);
                boundPipeline = null;
                painter.StartPass(renderPass);
            }

            if (batch.Kind == DrawKind.Bend)
            {
                bends?.Draw(commandBuffer, renderPass, canvas, scene.List.Bends[batch.First]);
                boundPipeline = null;

                // A bend uses the same places for its pictures as what the painter gave to the graphics card.
                if (index + 1 < batches.Length && batches[index + 1].Kind != DrawKind.Bend)
                {
                    painter.StartPass(renderPass);
                }

                continue;
            }

            SdlGpuPipeline* pipeline = painter.GetPipeline(batch, scene);

            // The painter leaves this out.
            if (pipeline == null)
            {
                continue;
            }

            if (pipeline != boundPipeline)
            {
                SdlGpu.BindPipeline(renderPass, pipeline);
                boundPipeline = pipeline;
            }

            DrawBatchOf(commandBuffer, renderPass, scene, batch, painter.HasShadowMap);
        }

        SdlGpu.EndRenderPass(renderPass);
    }

    private static ReadOnlySpan<DrawBatch> GetBatches(DrawPlan plan, in DrawPart part)
    {
        return plan.Batches.Slice(part.FirstBatch, part.BatchCount);
    }

    /// <summary>Looks for the next thing that needs a new pass.</summary>
    private static PassEnd FindPassEnd(ReadOnlySpan<DrawBatch> batches, bool drawsBends)
    {
        foreach (ref readonly DrawBatch batch in batches)
        {
            if (batch.NeedsPictureBehind && drawsBends)
            {
                return PassEnd.PictureBehind;
            }

            if (batch.ClearsDepth)
            {
                return PassEnd.More;
            }
        }

        return PassEnd.Last;
    }

    private static SdlGpuRenderPass* BeginPass(
        SdlGpuCommandBuffer* commandBuffer, Canvas canvas, bool clearsDepth, bool needsPictureBehind, PassEnd end)
    {
        if (needsPictureBehind)
        {
            canvas.KeepPictureBehind(commandBuffer);
        }

        return clearsDepth ? canvas.BeginNextPass(commandBuffer, end) : canvas.ContinuePass(commandBuffer, end);
    }

    private static void DrawBatchOf(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in Scene scene, in DrawBatch batch, bool hasShadowMap)
    {
        if (batch.Kind == DrawKind.Sprite)
        {
            DrawCommands.DrawSprites(renderPass, batch, scene);
            return;
        }

        if (batch.Kind == DrawKind.Painting)
        {
            scene.Paintings!.Draw(renderPass, batch, hasShadowMap);
            return;
        }

        if (batch.Kind == DrawKind.Pattern)
        {
            scene.Patterns!.Draw(renderPass, batch, hasShadowMap);
            return;
        }

        if (batch.Kind == DrawKind.Silhouette)
        {
            scene.Silhouettes!.Draw(commandBuffer, renderPass, scene.List.Silhouettes[batch.First], hasShadowMap);
            return;
        }

        MeshInstance mesh = scene.List.Meshes[batch.First];
        DrawCommands.BindTexture(renderPass, mesh.Texture);
        DrawCommands.DrawMesh(commandBuffer, renderPass, mesh);
    }
}
