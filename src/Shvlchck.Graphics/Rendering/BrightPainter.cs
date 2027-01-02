// 270102_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws everything as light that can be brighter than white.</summary>
/// <param name="Pipelines">The ways to draw this.</param>
/// <param name="Glows">How each sprite shines, in the order in which they are drawn.</param>
/// <param name="Light">The light on the world, or null for none.</param>
/// <param name="Bends">What bends the picture, or null for a frame without that.</param>
internal readonly unsafe record struct BrightPainter(
    BrightPipelines Pipelines, GlowBuffer Glows, LightRenderer? Light, BendRenderer? Bends) : IBatchPainter
{
    public bool HasShadowMap => Light is not null;

    public bool ShowsPictureBehind => true;

    public bool ShowsMaterials => true;

    public bool IsBright => true;

    public bool ShowsWeather => true;

    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        Glows.Bind(renderPass);
        Light?.Bind(renderPass);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, in Scene scene)
    {
        if (batch.Kind == DrawKind.Painting)
        {
            return scene.Paintings!.GetPipeline(PaintingPass.BrightLight, batch.IsLit && Light is not null, batch.IsOnSurface);
        }

        if (batch.Kind == DrawKind.Pattern)
        {
            return scene.Patterns!.GetPipeline(PaintingPass.BrightLight, isBall: batch.IsOnSurface);
        }

        if (batch.Kind == DrawKind.Silhouette)
        {
            return scene.Silhouettes!.GetPipeline(PaintingPass.BrightLight, scene.List.Silhouettes[batch.First]);
        }

        if (batch.Kind is DrawKind.Guise or DrawKind.Shimmer)
        {
            return scene.Guises!.GetPipeline(PaintingPass.BrightLight, scene.List.Guises[batch.First]);
        }

        if (batch.Kind == DrawKind.LivingPicture)
        {
            return scene.LivingPictures!.GetPipeline(PaintingPass.BrightLight);
        }

        if (batch.Kind == DrawKind.DeepPicture)
        {
            return scene.DeepPictures!.GetPipeline(PaintingPass.BrightLight);
        }

        if (batch.Kind == DrawKind.FreeSprite)
        {
            return scene.FreeSprites!.GetPipeline(PaintingPass.BrightLight);
        }

        if (batch.Kind == DrawKind.Relief)
        {
            return scene.Reliefs!.GetPipeline(PaintingPass.BrightLight);
        }

        if (batch.Kind is DrawKind.SideWater or DrawKind.FlatThing)
        {
            return scene.Flat!.GetPipeline(PaintingPass.BrightLight, scene.List.Flat!.Things[batch.First].Kind);
        }

        if (batch.Kind == DrawKind.Foliage)
        {
            FoliagePass pass = scene.Weather is { ChangesSurfaces: true } ? FoliagePass.WeatheredBrightLight : FoliagePass.BrightLight;
            return scene.Foliage!.GetPipeline(scene.List.Foliage!.Items[batch.First].Kind, pass);
        }

        if (batch.Kind == DrawKind.Water)
        {
            return scene.Water!.GetPipeline(scene.List.Waters[batch.First].Kind, isBright: true);
        }

        if (batch.Kind == DrawKind.Sprite)
        {
            return batch.IsLit && Light is not null ? Pipelines.LitSprites : Pipelines.Sprites;
        }

        if (batch.Kind == DrawKind.Falling)
        {
            return scene.Weather is null ? null : scene.Weather.GetFallingPipeline(isBright: true);
        }

        ref readonly MeshInstance mesh = ref scene.List.Meshes[batch.First];
        bool isWeathered = scene.Weather is { ChangesSurfaces: true };
        bool isMarked = scene.ShowsMarks(mesh);

        if (mesh.Material is not null)
        {
            return scene.Materials!.GetPipeline(MaterialRenderer.FindLook(batch.Kind), isBright: true, isWeathered, isMarked);
        }

        bool isSolid = batch.Kind == DrawKind.SolidMesh;

        if (Light is not null && mesh.IsLit)
        {
            if (isWeathered || isMarked)
            {
                return scene.Weather!.GetMeshPipeline(isSolid, isBright: true, isMarked);
            }

            BrightLitMeshes meshes = Light.HasLamps ? Pipelines.MeshesWithLamps : Pipelines.MeshesWithoutLamps;
            return isSolid ? meshes.Solid : meshes.SeeThrough;
        }

        return isSolid ? Pipelines.SolidMeshes : Pipelines.SeeThroughMeshes;
    }
}
