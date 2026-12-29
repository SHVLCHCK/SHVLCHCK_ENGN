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

    /// <summary>The pattern has a buffer and a picture that nothing else on the frame needs again, so that what is drawn next finds its own.</summary>
    private const uint PatternSlot = 2;
    private const uint ShadowMapSlot = 1;
    private const uint LumpsSlot = 2;
    private const uint CornersPerSprite = 4;

    /// <summary>The edge of a mesh is made of so many copies. Silhouette.hlsli has the same number.</summary>
    private const uint CopiesForEdge = 16;

    private const int PartCount = 4;
    private const int PassCount = 4;

    /// <summary>
    /// One for each pass and part, first for sprites and then for meshes, and the same again with a pattern. Each exists only when it is needed.
    /// </summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount * PartCount * 4];
    private CameraPose camera;
    private LightPose? light;
    private Texture? lumps;

    /// <summary>Gets ready for a frame.</summary>
    /// <param name="newCamera">The camera.</param>
    /// <param name="newLight">The light of a world with depth, or null for none.</param>
    public void Prepare(in CameraPose newCamera, LightPose? newLight)
    {
        camera = newCamera;
        light = newLight;
    }

    /// <summary>Gives the way to draw a shape in a pass.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass, in SilhouetteInstance silhouette)
    {
        int kind = (silhouette.IsMesh ? 1 : 0) + (silhouette.HasPattern ? 2 : 0);
        int index = (int)pass + (PassCount * ((int)silhouette.Look.Part + (PartCount * kind)));
        ref SdlGpuPipeline* pipeline = ref pipelines[index];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass, silhouette);
        }

        return pipeline;
    }

    /// <summary>Draws one shape. Its pipeline is chosen already.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in SilhouetteInstance silhouette, bool hasShadowMap)
    {
        if (silhouette.HasPattern)
        {
            BindPattern(commandBuffer, renderPass, silhouette, hasShadowMap);
        }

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

        lumps?.Dispose();
    }

    private void BindPattern(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in SilhouetteInstance silhouette, bool hasShadowMap)
    {
        SilhouettePatternUniforms uniforms = SilhouettePatternUniforms.From(silhouette, camera, light);
        SdlGpu.PushFragmentUniformData(commandBuffer, PatternSlot, &uniforms, (uint)sizeof(SilhouettePatternUniforms));
        lumps ??= device.CreateTexture(LumpsPicture.Create(), smallerCopies: 0);
        SdlGpuSampler* sampler = device.GetSampler(TextureFilter.Smooth);
        PicturePass.BindPicture(renderPass, LumpsSlot, lumps.Handle, sampler);

        // Direct3D 12 wants something in every slot, also when the shader does not read it.
        if (!hasShadowMap)
        {
            PicturePass.BindPicture(renderPass, ShadowMapSlot, lumps.Handle, sampler);
        }
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass, in SilhouetteInstance silhouette)
    {
        string look = pass switch
        {
            PaintingPass.Colors => "",
            PaintingPass.BrightLight => "Bright",
            PaintingPass.WhatShines => "Glowing",
            _ => "BrightGlowing",
        };
        string kind = silhouette.IsMesh ? "Mesh" : "Sprite";

        // Only a mesh with a pattern tells its pixels more than others do.
        PipelineSettings settings = silhouette.HasPattern
            ? new(silhouette.IsMesh ? "MeshPatternSilhouette" : "SpriteSilhouette", $"{look}{kind}PatternSilhouette")
            : new(kind + "Silhouette", look + "Silhouette");

        settings = settings with
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            FragmentUniformBufferCount = silhouette.HasPattern ? PatternSlot + 1 : 0,
            SamplerCount = silhouette.HasPattern ? LumpsSlot + 1 : 1,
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
