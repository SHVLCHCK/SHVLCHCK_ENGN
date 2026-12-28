// 261228_code
// 261228_documentation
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
    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        Glows.Bind(renderPass);
        Light?.Bind(renderPass);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, DrawList list)
    {
        if (batch.Kind == DrawKind.Sprite)
        {
            return batch.HasLitSprites && Light is not null ? Pipelines.LitSprites : Pipelines.Sprites;
        }

        bool isSolid = batch.Kind == DrawKind.SolidMesh;

        if (Light is not null && list.Meshes[batch.First].IsLit)
        {
            BrightLitMeshes meshes = Light.HasLamps ? Pipelines.MeshesWithLamps : Pipelines.MeshesWithoutLamps;
            return isSolid ? meshes.Solid : meshes.SeeThrough;
        }

        return isSolid ? Pipelines.SolidMeshes : Pipelines.SeeThroughMeshes;
    }
}
