// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the shadow map of a frame, and has what is needed to draw meshes with its light.</summary>
/// <remarks>It exists only from the first frame with a light on, so that other games do not pay for it.</remarks>
internal sealed unsafe class LightRenderer : IDisposable
{
    private const uint LightUniformSlot = 0;
    private const uint ShadowMapSlot = 1;

    private readonly GraphicsDevice device;
    private readonly ShadowMap shadowMap;
    private readonly SdlGpuPipeline* meshShadows;
    private readonly SdlGpuPipeline* spriteShadows;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private LitPipelines? pipelines;
    private LightUniforms uniforms;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples those pictures keep for each pixel.</param>
    public LightRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        shadowMap = new ShadowMap(device);

        // Things between the light and the map's ball still throw a shadow into it. Both sides of a triangle stop the light.
        meshShadows = PipelineFactory.CreateForMeshes(device, new PipelineSettings("Mesh", "MeshShadow")
        {
            VertexUniformBufferCount = 2,
            DepthFormat = ShadowMap.Format,
            KeepsWhatIsOutOfReach = true,
        });
        spriteShadows = PipelineFactory.CreateForSprites(device, new PipelineSettings("Sprite", "SpriteShadow")
        {
            VertexUniformBufferCount = 1,
            SamplerCount = 1,
            DepthFormat = ShadowMap.Format,
            KeepsWhatIsOutOfReach = true,
        });
    }

    /// <summary>The ways to draw lit meshes without a haze. A game that always uses bright light never needs them.</summary>
    public LitPipelines Pipelines => pipelines ??= new LitPipelines(device, targetFormat, sampleCount, hasHaze: false);

    /// <summary>Draws the shadow map. Do this before drawing the picture starts.</summary>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, in LightPose light, in CameraPose camera, in Scene scene)
    {
        ShadowPose shadow = new(light, camera, ShadowMap.Size);
        DrawCommands.PushScene(commandBuffer, SceneUniforms.ForShadows(shadow));
        SdlGpuRenderPass* renderPass = shadowMap.BeginPass(commandBuffer);

        if (light.HasShadows)
        {
            DrawMeshShadows(commandBuffer, renderPass, scene);
            DrawSpriteShadows(renderPass, scene);
        }

        SdlGpu.EndRenderPass(renderPass);
        uniforms = LightUniforms.From(light, shadow);
    }

    /// <summary>Gives the light of the last <see cref="Prepare"/> to the shaders.</summary>
    public void Push(SdlGpuCommandBuffer* commandBuffer)
    {
        LightUniforms pushed = uniforms;
        SdlGpu.PushFragmentUniformData(commandBuffer, LightUniformSlot, &pushed, (uint)sizeof(LightUniforms));
    }

    /// <summary>Lets the lit pipelines read the shadow map. Each new pass needs this again.</summary>
    public void BindShadowMap(SdlGpuRenderPass* renderPass)
    {
        SdlGpuTextureSamplerBinding binding = shadowMap.Binding;
        SdlGpu.BindFragmentSamplers(renderPass, ShadowMapSlot, in binding, bindingCount: 1);
    }

    public void Dispose()
    {
        pipelines?.Dispose();
        SdlGpu.ReleasePipeline(device.Handle, meshShadows);
        SdlGpu.ReleasePipeline(device.Handle, spriteShadows);
        shadowMap.Dispose();
    }

    /// <summary>Layers make no difference here. They say what covers what on the picture, not where things are.</summary>
    private void DrawMeshShadows(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in Scene scene)
    {
        SdlGpu.BindPipeline(renderPass, meshShadows);

        foreach (DrawBatch batch in scene.Plan.Batches)
        {
            if (batch.Kind == DrawKind.SolidMesh && scene.List.Meshes[batch.First].IsLit)
            {
                DrawCommands.DrawMesh(commandBuffer, renderPass, scene.List.Meshes[batch.First]);
            }
        }
    }

    private void DrawSpriteShadows(SdlGpuRenderPass* renderPass, in Scene scene)
    {
        SdlGpu.BindPipeline(renderPass, spriteShadows);

        foreach (DrawBatch batch in scene.Plan.Batches)
        {
            // The shader leaves out the sprites of a batch that are not upright.
            if (batch.HasUprightSprites)
            {
                DrawCommands.DrawSprites(renderPass, batch, scene);
            }
        }
    }
}
