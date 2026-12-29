// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the shapes of sprites and meshes in one color, and edges around them.</summary>
/// <remarks>It exists only from the first frame with such a shape, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
internal sealed unsafe class SilhouetteRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint PlacementSlot = 1;
    private const uint CornersPerSprite = 4;

    /// <summary>The edge of a mesh is made of so many copies. Silhouette.hlsli has the same number.</summary>
    private const uint CopiesForEdge = 16;

    private const int PartCount = 4;
    private const int PassCount = 4;

    /// <summary>One for each pass and part, first for sprites and then for meshes. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount * PartCount * 2];
    private CameraPose camera;

    /// <summary>Gets ready for a frame.</summary>
    public void Prepare(in CameraPose newCamera)
    {
        camera = newCamera;
    }

    /// <summary>Gives the way to draw a shape in a pass.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass, in SilhouetteInstance silhouette)
    {
        int index = (int)pass + (PassCount * ((int)silhouette.Look.Part + (silhouette.IsMesh ? PartCount : 0)));
        ref SdlGpuPipeline* pipeline = ref pipelines[index];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass, silhouette);
        }

        return pipeline;
    }

    /// <summary>Draws one shape. Its pipeline is chosen already.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in SilhouetteInstance silhouette)
    {
        SilhouetteUniforms uniforms = SilhouetteUniforms.From(silhouette, camera);
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &uniforms, (uint)sizeof(SilhouetteUniforms));
        DrawCommands.BindTexture(renderPass, silhouette.Texture);

        if (silhouette.IsMesh)
        {
            DrawCommands.DrawTriangles(renderPass, silhouette.Mesh.Mesh, silhouette.IsEdge ? CopiesForEdge : 1);
        }
        else
        {
            SdlGpu.DrawPrimitives(renderPass, CornersPerSprite, instanceCount: 1, firstVertex: 0, firstInstance: 0);
        }
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass, in SilhouetteInstance silhouette)
    {
        string fragmentShader = pass switch
        {
            PaintingPass.Colors => "Silhouette",
            PaintingPass.BrightLight => "BrightSilhouette",
            PaintingPass.WhatShines => "GlowingSilhouette",
            _ => "BrightGlowingSilhouette",
        };

        PipelineSettings settings = new(silhouette.IsMesh ? "MeshSilhouette" : "SpriteSilhouette", fragmentShader)
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            SamplerCount = 1,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
            ShowsOnlyWhatIsHidden = silhouette.ShowsOnlyWhatIsHidden,

            // The far sides of the copies are behind the mesh itself, so only the part around it can be seen.
            HidesFronts = silhouette.Look.Part == SilhouettePart.Edge,
            HidesBacks = silhouette.Look.Part != SilhouettePart.Edge,
        };

        return silhouette.IsMesh
            ? PipelineFactory.CreateForMeshes(device, settings)
            : PipelineFactory.CreateForSpriteSilhouettes(device, settings with { HidesFronts = false, HidesBacks = false });
    }
}
