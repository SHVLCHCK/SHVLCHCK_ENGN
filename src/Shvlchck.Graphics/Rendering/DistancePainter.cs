// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws how far away solid things are. What is see-through has no distance of its own, so it is left out.</summary>
/// <param name="sprites">The way to draw the solid parts of sprites.</param>
/// <param name="solidMeshes">The way to draw meshes.</param>
internal readonly unsafe struct DistancePainter(SdlGpuPipeline* sprites, SdlGpuPipeline* solidMeshes) : IBatchPainter
{
    public BendRenderer? Bends => null;

    public bool HasShadowMap => false;

    public bool ShowsPictureBehind => false;

    public bool ShowsMaterials => false;

    public LightRenderer? Light => null;

    public bool IsBright => false;

    public bool ShowsWeather => false;

    public void StartPass(SdlGpuRenderPass* renderPass)
    {
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, in Scene scene)
    {
        return batch.Kind switch
        {
            DrawKind.Sprite => sprites,
            DrawKind.SolidMesh => solidMeshes,
            DrawKind.Foliage => scene.Foliage!.GetPipeline(scene.List.Foliage!.Items[batch.First].Kind, FoliagePass.Distances),
            _ => null,
        };
    }
}
