// 261228_code
// 261228_documentation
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
    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        Light?.Bind(renderPass);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, DrawList list)
    {
        if (batch.Kind == DrawKind.Sprite)
        {
            return batch.HasLitSprites && Light is not null
                ? Light.GetSpritePipeline(hasHaze: Haze is not null)
                : (Haze?.Pipelines ?? PlainPipelines).Sprites;
        }

        MeshInstance mesh = list.Meshes[batch.First];
        bool isSolid = batch.Kind == DrawKind.SolidMesh;
        HazeRenderer? meshHaze = mesh.HasHaze ? Haze : null;

        if (Light is not null && mesh.IsLit)
        {
            LitPipelines litPipelines = Light.GetMeshPipelines(hasHaze: meshHaze is not null);
            return isSolid ? litPipelines.SolidMeshes : litPipelines.SeeThroughMeshes;
        }

        ScenePipelines pipelines = meshHaze?.Pipelines ?? PlainPipelines;
        return isSolid ? pipelines.SolidMeshes : pipelines.SeeThroughMeshes;
    }
}
