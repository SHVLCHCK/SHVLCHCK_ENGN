// 270102_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws everything in its colors.</summary>
/// <param name="PlainPipelines">The ways to draw without a light and without a haze.</param>
/// <param name="Light">The light on the world, or null for none.</param>
/// <param name="Haze">The haze in the distance, or null for none.</param>
/// <param name="Bends">What bends the picture, or null for a frame without that.</param>
internal readonly unsafe record struct ColorPainter(
    ScenePipelines PlainPipelines, LightRenderer? Light, HazeRenderer? Haze, BendRenderer? Bends) : IBatchPainter
{
    public bool HasShadowMap => Light is not null;

    public bool ShowsPictureBehind => true;

    public bool ShowsMaterials => true;

    public bool IsBright => false;

    public bool ShowsWeather => true;

    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        Light?.Bind(renderPass);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, in Scene scene)
    {
        if (batch.Kind == DrawKind.Painting)
        {
            return scene.Paintings!.GetPipeline(PaintingPass.Colors, batch.IsLit && Light is not null, batch.IsOnSurface);
        }

        if (batch.Kind == DrawKind.Pattern)
        {
            return scene.Patterns!.GetPipeline(PaintingPass.Colors, isBall: batch.IsOnSurface);
        }

        if (batch.Kind == DrawKind.Silhouette)
        {
            return scene.Silhouettes!.GetPipeline(PaintingPass.Colors, scene.List.Silhouettes[batch.First]);
        }

        if (batch.Kind is DrawKind.Guise or DrawKind.Shimmer)
        {
            return scene.Guises!.GetPipeline(PaintingPass.Colors, scene.List.Guises[batch.First]);
        }

        if (batch.Kind == DrawKind.LivingPicture)
        {
            return scene.LivingPictures!.GetPipeline(PaintingPass.Colors);
        }

        if (batch.Kind == DrawKind.DeepPicture)
        {
            return scene.DeepPictures!.GetPipeline(PaintingPass.Colors);
        }

        if (batch.Kind == DrawKind.FreeSprite)
        {
            return scene.FreeSprites!.GetPipeline(PaintingPass.Colors);
        }

        if (batch.Kind == DrawKind.Relief)
        {
            return scene.Reliefs!.GetPipeline(PaintingPass.Colors);
        }

        if (batch.Kind is DrawKind.SideWater or DrawKind.FlatThing)
        {
            return scene.Flat!.GetPipeline(PaintingPass.Colors, scene.List.Flat!.Things[batch.First].Kind);
        }

        if (batch.Kind == DrawKind.Foliage)
        {
            FoliagePass pass = scene.Weather is { ChangesSurfaces: true } ? FoliagePass.WeatheredColors : FoliagePass.Colors;
            return scene.Foliage!.GetPipeline(scene.List.Foliage!.Items[batch.First].Kind, pass);
        }

        if (batch.Kind == DrawKind.Water)
        {
            return scene.Water!.GetPipeline(scene.List.Waters[batch.First].Kind, isBright: false);
        }

        if (batch.Kind == DrawKind.Sprite)
        {
            return batch.IsLit && Light is not null
                ? Light.GetSpritePipeline(hasHaze: Haze is not null)
                : (Haze?.Pipelines ?? PlainPipelines).Sprites;
        }

        if (batch.Kind == DrawKind.Falling)
        {
            return scene.Weather is null ? null : scene.Weather.GetFallingPipeline(isBright: false);
        }

        MeshInstance mesh = scene.List.Meshes[batch.First];
        bool isWeathered = scene.Weather is { ChangesSurfaces: true };
        bool isMarked = scene.ShowsMarks(mesh);

        if (mesh.Material is not null)
        {
            return scene.Materials!.GetPipeline(MaterialRenderer.FindLook(batch.Kind), isBright: false, isWeathered, isMarked);
        }

        bool isSolid = batch.Kind == DrawKind.SolidMesh;
        HazeRenderer? meshHaze = mesh.HasHaze ? Haze : null;

        if (Light is not null && mesh.IsLit)
        {
            if (isWeathered || isMarked)
            {
                return scene.Weather!.GetMeshPipeline(isSolid, isBright: false, isMarked);
            }

            LitPipelines litPipelines = Light.GetMeshPipelines(hasHaze: meshHaze is not null);
            return isSolid ? litPipelines.SolidMeshes : litPipelines.SeeThroughMeshes;
        }

        ScenePipelines pipelines = meshHaze?.Pipelines ?? PlainPipelines;
        return isSolid ? pipelines.SolidMeshes : pipelines.SeeThroughMeshes;
    }
}
