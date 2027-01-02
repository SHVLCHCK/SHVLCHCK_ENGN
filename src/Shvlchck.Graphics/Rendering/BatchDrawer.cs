// 270102_code
// 261229_documentation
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
        return FindPassEnd(GetBatches(plan, part), painter);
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
            bool needsPictureBehind = ReadsPictureBehind(batch, painter);

            if (batch.ClearsDepth || needsPictureBehind)
            {
                SdlGpu.EndRenderPass(renderPass);
                PassEnd end = FindPassEnd(batches[(index + 1)..], painter);
                renderPass = BeginPass(commandBuffer, canvas, batch.ClearsDepth, needsPictureBehind, end);
                boundPipeline = null;
                painter.StartPass(renderPass);
            }

            if (batch.Kind == DrawKind.Bend)
            {
                bends?.Draw(commandBuffer, renderPass, canvas, scene.List.Bends[batch.First]);
                boundPipeline = null;
                RestorePlaces(renderPass, batches[(index + 1)..], painter);
                continue;
            }

            // Without the picture behind it, nobody would see it.
            if (batch.Kind is DrawKind.Shimmer or DrawKind.SideWater && bends is null)
            {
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

            if (batch.Kind == DrawKind.Water)
            {
                DrawWater(commandBuffer, renderPass, canvas, scene, batch, painter);
                continue;
            }

            if (painter.ShowsMaterials && IsMeshWithMaterial(batch, scene))
            {
                scene.Materials!.Draw(
                    commandBuffer, renderPass, canvas, scene.List, batch.First, painter.HasShadowMap, FindWeatherOf(scene, painter),
                    FindMemoryOf(batch, scene, painter));
                continue;
            }

            if (batch.Kind == DrawKind.Falling)
            {
                scene.Weather!.DrawFalling(commandBuffer, renderPass, painter.Light, painter.IsBright);
                continue;
            }

            if (IsWeatheredMesh(batch, scene, painter))
            {
                scene.Weather!.DrawMesh(commandBuffer, renderPass, scene.List.Meshes[batch.First], FindMemoryOf(batch, scene, painter));
                continue;
            }

            DrawBatchOf(commandBuffer, renderPass, canvas, scene, batch, painter.HasShadowMap, FindWeatherOf(scene, painter));

            if (batch.Kind is DrawKind.Shimmer or DrawKind.Foliage or DrawKind.SideWater or DrawKind.FlatThing)
            {
                RestorePlaces(renderPass, batches[(index + 1)..], painter);
            }
        }

        SdlGpu.EndRenderPass(renderPass);
    }

    /// <summary>What bends the picture and copies of meshes use the same places as what the painter gave to the graphics card, such as how sprites shine.</summary>
    private static void RestorePlaces<TPainter>(SdlGpuRenderPass* renderPass, ReadOnlySpan<DrawBatch> nextBatches, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        if (!nextBatches.IsEmpty && nextBatches[0].Kind is not (DrawKind.Bend or DrawKind.Shimmer))
        {
            painter.StartPass(renderPass);
        }
    }

    private static ReadOnlySpan<DrawBatch> GetBatches(DrawPlan plan, in DrawPart part)
    {
        return plan.Batches.Slice(part.FirstBatch, part.BatchCount);
    }

    /// <summary>Whether a new pass must begin here, because the next thing reads the picture so far.</summary>
    private static bool ReadsPictureBehind<TPainter>(in DrawBatch batch, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        return batch.NeedsPictureBehind
            && (batch.Kind is DrawKind.Water or DrawKind.Glass ? painter.ShowsPictureBehind : painter.Bends is not null);
    }

    private static bool IsMeshWithMaterial(in DrawBatch batch, in Scene scene)
    {
        return batch.Kind is DrawKind.SolidMesh or DrawKind.SeeThroughMesh or DrawKind.Glass
            && scene.List.Meshes[batch.First].Material is not null;
    }

    /// <summary>Gives the weather when it changes how things look on this picture, or null.</summary>
    private static WeatherRenderer? FindWeatherOf<TPainter>(in Scene scene, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        return painter.ShowsWeather && scene.Weather is { ChangesSurfaces: true } weather ? weather : null;
    }

    /// <summary>Gives what remembers the marks of a mesh, or null when it shows none on this picture.</summary>
    private static GroundMemoryRenderer? FindMemoryOf<TPainter>(in DrawBatch batch, in Scene scene, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        return painter.ShowsWeather && scene.ShowsMarks(scene.List.Meshes[batch.First]) ? scene.Memory : null;
    }

    /// <summary>Whether something is a mesh without a material that is wet or white or shows marks. Only one that takes the light can be.</summary>
    private static bool IsWeatheredMesh<TPainter>(in DrawBatch batch, in Scene scene, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        return batch.Kind is DrawKind.SolidMesh or DrawKind.SeeThroughMesh && painter.Light is not null
            && scene.List.Meshes[batch.First].IsLit
            && (FindWeatherOf(scene, painter) is not null || FindMemoryOf(batch, scene, painter) is not null);
    }

    /// <summary>Looks for the next thing that needs a new pass.</summary>
    private static PassEnd FindPassEnd<TPainter>(ReadOnlySpan<DrawBatch> batches, in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        foreach (ref readonly DrawBatch batch in batches)
        {
            if (ReadsPictureBehind(batch, painter))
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

    private static void DrawWater<TPainter>(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        in Scene scene,
        in DrawBatch batch,
        in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        WaterRenderer water = scene.Water!;

        if (painter.ShowsPictureBehind)
        {
            water.Draw(commandBuffer, renderPass, canvas, scene.List, batch.First, painter.HasShadowMap);
            return;
        }

        DrawCommands.BindTexture(renderPass, water.White);
        water.DrawShape(commandBuffer, renderPass, scene.List.Waters[batch.First]);
    }

    private static void DrawBatchOf(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        in Scene scene,
        in DrawBatch batch,
        bool hasShadowMap,
        WeatherRenderer? weather)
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

        if (batch.Kind is DrawKind.Guise or DrawKind.Shimmer)
        {
            scene.Guises!.Draw(commandBuffer, renderPass, canvas, scene.List.Guises[batch.First], hasShadowMap);
            return;
        }

        if (batch.Kind == DrawKind.LivingPicture)
        {
            scene.LivingPictures!.Draw(commandBuffer, renderPass, scene.List.LivingPictures[batch.First]);
            return;
        }

        if (batch.Kind == DrawKind.DeepPicture)
        {
            scene.DeepPictures!.Draw(commandBuffer, renderPass, scene.List.DeepPictures[batch.First]);
            return;
        }

        if (batch.Kind == DrawKind.FreeSprite)
        {
            scene.FreeSprites!.Draw(renderPass, batch, scene.List, scene.Plan);
            return;
        }

        if (batch.Kind == DrawKind.Relief)
        {
            scene.Reliefs!.Draw(commandBuffer, renderPass, batch, scene.List, scene.Plan);
            return;
        }

        if (batch.Kind is DrawKind.SideWater or DrawKind.FlatThing)
        {
            scene.Flat!.Draw(commandBuffer, renderPass, canvas, scene.List.Flat!, batch.First);
            return;
        }

        if (batch.Kind == DrawKind.Foliage)
        {
            scene.Foliage!.Draw(commandBuffer, renderPass, scene.List.Foliage!, batch.First, hasShadowMap, weather);
            return;
        }

        MeshInstance mesh = scene.List.Meshes[batch.First];
        DrawCommands.BindTexture(renderPass, mesh.Texture);
        DrawCommands.DrawMesh(commandBuffer, renderPass, mesh);
    }
}
