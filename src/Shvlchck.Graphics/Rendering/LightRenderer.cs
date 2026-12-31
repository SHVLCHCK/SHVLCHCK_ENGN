// 261230_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the shadow map of a frame, chooses its lamps, and has what is needed to draw things with its light.</summary>
/// <remarks>It exists only from the first frame with a light on, so that other games do not pay for it.</remarks>
internal sealed unsafe class LightRenderer : IDisposable
{
    private const uint LightUniformSlot = 0;
    private const uint ShadowMapSlot = 1;

    /// <summary>Where the shaders that add up the lamps for each corner look for them. Meshes keep their place in the slot before.</summary>
    public const uint LampsForCornersSlot = 2;

    private readonly GraphicsDevice device;
    private readonly ShadowMap shadowMap;
    private readonly SdlGpuPipeline* meshShadows;
    private readonly SdlGpuPipeline* spriteShadows;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly LampChooser lampChooser = new();

    /// <summary>The ways to draw lit meshes and sprites. Each exists only from the first frame that needs it.</summary>
    private readonly LitPipelines?[] meshPipelines = new LitPipelines?[4];
    private SdlGpuPipeline* spritePipeline;
    private SdlGpuPipeline* hazySpritePipeline;

    /// <summary>How each lit sprite shines by itself, or null before the first one.</summary>
    private GlowBuffer? glows;
    private LampLightUniforms uniforms;
    private bool hasLitSprites;
    private bool hasLitPaintings;
    private bool hasGuises;
    private bool hasWater;
    private bool hasMaterials;
    private bool hasFoliage;
    private bool hasWeather;
    private float aspectRatio = 1f;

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

    /// <summary>The light with a direction and the light from everywhere, as the last <see cref="Prepare"/> worked them out.</summary>
    public LightUniforms Light => uniforms.Light;

    /// <summary>What a shader needs to read the shadows of the last <see cref="Prepare"/>.</summary>
    public SdlGpuTextureSamplerBinding Shadows => shadowMap.Binding;

    /// <summary>Whether lamps in space shine on this frame.</summary>
    public bool HasLamps { get; private set; }

    /// <summary>Gives the ways to draw lit meshes. A game that always uses bright light never needs them.</summary>
    public LitPipelines GetMeshPipelines(bool hasHaze)
    {
        ref LitPipelines? pipelines = ref meshPipelines[(hasHaze ? 1 : 0) + (HasLamps ? 2 : 0)];
        return pipelines ??= new LitPipelines(device, targetFormat, sampleCount, hasHaze, HasLamps);
    }

    /// <summary>Gives the way to draw lit sprites. It is only for plain colors too.</summary>
    public SdlGpuPipeline* GetSpritePipeline(bool hasHaze)
    {
        ref SdlGpuPipeline* pipeline = ref hasHaze ? ref hazySpritePipeline : ref spritePipeline;

        if (pipeline == null)
        {
            pipeline = CreateSpritePipeline(hasHaze);
        }

        return pipeline;
    }

    /// <summary>Draws the shadow map and chooses the lamps. Do this before drawing the picture starts.</summary>
    public void Prepare(
        SdlGpuCommandBuffer* commandBuffer, in LightPose light, in CameraPose camera, ScreenSize size, in Scene scene)
    {
        PrepareLitSprites(commandBuffer, scene);
        hasLitPaintings = scene.List.HasLitPaintings;
        hasGuises = !scene.List.Guises.IsEmpty;
        hasWater = !scene.List.Waters.IsEmpty;
        hasMaterials = !scene.List.Materials.IsEmpty;
        hasFoliage = scene.List.HasFoliage;
        hasWeather = scene.Weather is not null;
        aspectRatio = size.AspectRatio;
        ShadowPose shadow = new(light, camera, ShadowMap.Size);
        DrawCommands.PushScene(commandBuffer, SceneUniforms.ForShadows(shadow, camera));
        SdlGpuRenderPass* renderPass = shadowMap.BeginPass(commandBuffer);

        if (light.HasShadows)
        {
            DrawMeshShadows(commandBuffer, renderPass, scene);
            DrawSpriteShadows(renderPass, scene);
            scene.Guises?.DrawShadows(commandBuffer, renderPass, scene.List.Guises);
            scene.Foliage?.DrawShadows(commandBuffer, renderPass, scene.List.Foliage!, shadow.WorldToShadow, camera, size);
        }

        SdlGpu.EndRenderPass(renderPass);
        uniforms.Light = LightUniforms.From(light, shadow);
        ChooseLamps(scene.List.Lamps, camera);
    }

    /// <summary>Chooses the lamps that matter most around a place, for a view to all sides. <see cref="ChooseLamps"/> undoes it.</summary>
    public void ChooseLampsAround(Vector3 place, ReadOnlySpan<Lamp> lamps)
    {
        UseLamps(lampChooser.ChooseAround(lamps, place, uniforms.Lamps));
    }

    /// <summary>Chooses the lamps for what the camera shows. The lamps of a flat view shine on the finished picture and not on the things in it.</summary>
    public void ChooseLamps(ReadOnlySpan<Lamp> lamps, in CameraPose camera)
    {
        UseLamps(camera.Eye is null ? 0 : lampChooser.Choose(lamps, camera, aspectRatio, uniforms.Lamps));
    }

    /// <summary>Gives the light of the last <see cref="Prepare"/> to the shaders.</summary>
    public void Push(SdlGpuCommandBuffer* commandBuffer)
    {
        LampLightUniforms pushed = uniforms;

        // The shaders for meshes without lamps read only the start. Lit sprites, paintings, guises, water, materials, foliage and
        // wet meshes have only one shader, which always reads all of it.
        bool readsLamps = HasLamps || hasLitSprites || hasLitPaintings || hasGuises || hasWater || hasMaterials || hasFoliage
            || hasWeather;
        int length = readsLamps ? sizeof(LampLightUniforms) : sizeof(LightUniforms);
        SdlGpu.PushFragmentUniformData(commandBuffer, LightUniformSlot, &pushed, (uint)length);

        if (hasLitPaintings)
        {
            SdlGpu.PushVertexUniformData(commandBuffer, LampsForCornersSlot, &pushed, (uint)length);
        }
    }

    /// <summary>Gives the light to a vertex shader that works it out for what falls from the sky.</summary>
    public void PushForCorners(SdlGpuCommandBuffer* commandBuffer)
    {
        LampLightUniforms pushed = uniforms;
        SdlGpu.PushVertexUniformData(commandBuffer, LampsForCornersSlot, &pushed, (uint)sizeof(LampLightUniforms));
    }

    /// <summary>Does the same as <see cref="PushNothing"/> for a vertex shader.</summary>
    public static void PushNothingForCorners(SdlGpuCommandBuffer* commandBuffer)
    {
        LampLightUniforms nothing = default;
        SdlGpu.PushVertexUniformData(commandBuffer, LampsForCornersSlot, &nothing, (uint)sizeof(LampLightUniforms));
    }

    /// <summary>Fills the place of the light for shaders that expect one on a frame without it.</summary>
    public static void PushNothing(SdlGpuCommandBuffer* commandBuffer)
    {
        LampLightUniforms nothing = default;
        SdlGpu.PushFragmentUniformData(commandBuffer, LightUniformSlot, &nothing, (uint)sizeof(LampLightUniforms));
    }

    /// <summary>Lets the lit pipelines read the shadow map and how sprites shine. Each new pass needs this again.</summary>
    public void Bind(SdlGpuRenderPass* renderPass)
    {
        if (hasLitSprites)
        {
            glows?.Bind(renderPass);
        }

        SdlGpuTextureSamplerBinding binding = shadowMap.Binding;
        SdlGpu.BindFragmentSamplers(renderPass, ShadowMapSlot, in binding, bindingCount: 1);
    }

    public void Dispose()
    {
        foreach (LitPipelines? pipelines in meshPipelines)
        {
            pipelines?.Dispose();
        }

        glows?.Dispose();
        SdlGpu.ReleasePipeline(device.Handle, spritePipeline);
        SdlGpu.ReleasePipeline(device.Handle, hazySpritePipeline);
        SdlGpu.ReleasePipeline(device.Handle, meshShadows);
        SdlGpu.ReleasePipeline(device.Handle, spriteShadows);
        shadowMap.Dispose();
    }

    private SdlGpuPipeline* CreateSpritePipeline(bool hasHaze)
    {
        return PipelineFactory.CreateForGlowingSprites(device, new PipelineSettings("LitSprite", hasHaze ? "HazyLitSprite" : "LitSprite")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = hasHaze ? HazeRenderer.UniformBufferCount : 1,
            SamplerCount = 2,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        });
    }

    private void PrepareLitSprites(SdlGpuCommandBuffer* commandBuffer, in Scene scene)
    {
        hasLitSprites = scene.List.HasLitSprites;

        if (hasLitSprites)
        {
            glows ??= new GlowBuffer(device, mostBrightness: 1f);
            glows.Upload(commandBuffer, scene);
        }
    }

    private void UseLamps(int count)
    {
        uniforms.LampCount = count;
        HasLamps = count > 0;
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
