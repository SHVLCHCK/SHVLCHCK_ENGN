// 270102_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws only what things give off by themselves. The others leave a hole, because they cover what is behind them.</summary>
/// <param name="Pipelines">The ways to draw this, with or without a haze.</param>
/// <param name="Glows">How each sprite shines, in the order in which they are drawn.</param>
/// <param name="Bends">What bends the picture, or null for a frame without that.</param>
/// <param name="PaintingPass">How to draw paintings, which depends on whether light can be brighter than white.</param>
internal readonly unsafe record struct GlowPainter(GlowPipelines Pipelines, GlowBuffer Glows, BendRenderer? Bends, PaintingPass PaintingPass) : IBatchPainter
{
    public bool HasShadowMap => false;

    public bool ShowsPictureBehind => false;

    /// <summary>Without bright light, no mesh shines on these pictures.</summary>
    public bool ShowsMaterials => PaintingPass == PaintingPass.WhatShinesBrightly;

    public LightRenderer? Light => null;

    public bool IsBright => ShowsMaterials;

    public bool ShowsWeather => false;

    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        Glows.Bind(renderPass);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, in Scene scene)
    {
        if (batch.Kind is DrawKind.SolidMesh or DrawKind.SeeThroughMesh && ShowsMaterials
            && scene.List.Meshes[batch.First].Material is not null)
        {
            MaterialLook look = batch.Kind == DrawKind.SolidMesh ? MaterialLook.Glow : MaterialLook.FaintGlow;
            return scene.Materials!.GetPipeline(look, isBright: true, isWeathered: false, isMarked: false);
        }

        return batch.Kind switch
        {
            DrawKind.Glass or DrawKind.Falling => null,
            DrawKind.Sprite => Pipelines.Sprites,
            DrawKind.Water when scene.List.Waters[batch.First].Kind == WaterKind.Sea
                => scene.Water!.GetPipelineThatHides(PaintingPass == PaintingPass.WhatShinesBrightly),
            DrawKind.SolidMesh or DrawKind.Water => Pipelines.SolidMeshes,
            DrawKind.Painting => scene.Paintings!.GetPipeline(PaintingPass, isLit: false, batch.IsOnSurface),
            DrawKind.Pattern => scene.Patterns!.GetPipeline(PaintingPass, isBall: batch.IsOnSurface),
            DrawKind.Silhouette => scene.Silhouettes!.GetPipeline(PaintingPass, scene.List.Silhouettes[batch.First]),
            DrawKind.Guise or DrawKind.Shimmer => scene.Guises!.GetPipeline(PaintingPass, scene.List.Guises[batch.First]),
            DrawKind.LivingPicture => scene.LivingPictures!.GetPipeline(PaintingPass),
            DrawKind.DeepPicture => scene.DeepPictures!.GetPipeline(PaintingPass),
            DrawKind.FreeSprite => scene.FreeSprites!.GetPipeline(PaintingPass),
            DrawKind.Relief => scene.Reliefs!.GetPipeline(PaintingPass),
            DrawKind.SideWater or DrawKind.FlatThing => scene.Flat!.GetPipeline(PaintingPass, scene.List.Flat!.Things[batch.First].Kind),
            DrawKind.Foliage => scene.Foliage!.GetPipeline(
                scene.List.Foliage!.Items[batch.First].Kind,
                PaintingPass == PaintingPass.WhatShinesBrightly ? FoliagePass.HidingBrightGlow : FoliagePass.HidingGlow),
            _ => Pipelines.SeeThroughMeshes,
        };
    }
}
