// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws sprites and meshes in a guise, such as one that is burning away, and the pieces of broken sprites.</summary>
/// <remarks>It exists only from the first frame with such a thing, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
internal sealed unsafe class GuiseRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint PlacementSlot = 1;
    private const uint UniformSlot = 2;
    private const uint CornersPerSprite = 4;

    /// <summary>A shimmer reads the picture behind it from the place of the shadow map, which it does not need.</summary>
    private const uint ShadowMapSlot = 1;
    private const uint LumpsSlot = 2;
    private const uint SecondPictureSlot = 3;
    private const int PassCount = 4;

    /// <summary>One for each pass, first for sprites, then for solid meshes and for others, and at last both kinds of shimmers.</summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount * 5];
    private SdlGpuPipeline* spriteShadows;
    private SdlGpuPipeline* meshShadows;
    private GuiseSurroundings surroundings;
    private Texture? lumps;

    /// <summary>Gets ready for a frame.</summary>
    public void Prepare(in GuiseSurroundings newSurroundings)
    {
        surroundings = newSurroundings;
    }

    /// <summary>Gives the way to draw a thing in a pass.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass, in GuiseInstance guise)
    {
        int kind = guise.IsShimmer ? (guise.IsMesh ? 4 : 3) : !guise.IsMesh ? 0 : guise.IsSolid ? 1 : 2;
        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass + (PassCount * kind)];

        if (pipeline == null)
        {
            pipeline = guise.IsShimmer ? CreateShimmerPipeline(pass, guise.IsMesh) : CreatePipeline(pass, guise);
        }

        return pipeline;
    }

    /// <summary>Draws one thing. Its pipeline is chosen already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="canvas">What has the picture behind a shimmer.</param>
    /// <param name="guise">The thing.</param>
    /// <param name="hasShadowMap">Whether the shadow map is in its place already.</param>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Canvas canvas, in GuiseInstance guise, bool hasShadowMap)
    {
        SdlGpuSampler* smooth = device.GetSampler(TextureFilter.Smooth);

        if (guise.IsShimmer)
        {
            SdlGpuSampler* sampler = device.GetPictureSampler();
            PicturePass.BindPicture(renderPass, ShadowMapSlot, canvas.PictureBehind, sampler);
            PicturePass.BindPicture(renderPass, SecondPictureSlot, canvas.SecondPictureBehind, sampler);
        }
        else if (!hasShadowMap)
        {
            // Direct3D 12 wants something in every slot, also when the shader does not read it.
            PicturePass.BindPicture(renderPass, ShadowMapSlot, GetLumps().Handle, smooth);
        }

        DrawThing(commandBuffer, renderPass, guise);
    }

    /// <summary>Draws the shadows of the things that throw one into the shadow map.</summary>
    public void DrawShadows(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, ReadOnlySpan<GuiseInstance> guises)
    {
        foreach (ref readonly GuiseInstance guise in guises)
        {
            bool throwsShadow = guise.IsMesh ? guise.IsLit && guise.IsSolid : guise.Sprite.Facing == SpriteFacing.Upright;

            if (throwsShadow && guise.ThrowsShadow)
            {
                SdlGpu.BindPipeline(renderPass, GetShadowPipeline(guise.IsMesh));
                PicturePass.BindPicture(renderPass, ShadowMapSlot, GetLumps().Handle, device.GetSampler(TextureFilter.Smooth));
                DrawThing(commandBuffer, renderPass, guise);
            }
        }
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        SdlGpu.ReleasePipeline(device.Handle, spriteShadows);
        SdlGpu.ReleasePipeline(device.Handle, meshShadows);
        lumps?.Dispose();
    }

    private Texture GetLumps()
    {
        return lumps ??= device.CreateTexture(LumpsPicture.Create(), smallerCopies: 0);
    }

    private void DrawThing(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in GuiseInstance guise)
    {
        GuiseUniforms uniforms = GuiseUniforms.From(guise, surroundings);
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(GuiseUniforms));
        PicturePass.BindPicture(renderPass, LumpsSlot, GetLumps().Handle, device.GetSampler(TextureFilter.Smooth));
        DrawCommands.BindTexture(renderPass, guise.Texture);

        if (guise.IsMesh)
        {
            DrawCommands.DrawMesh(commandBuffer, renderPass, guise.Mesh);
            return;
        }

        SilhouetteUniforms placement = SilhouetteUniforms.From(guise, surroundings.Camera);
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &placement, (uint)sizeof(SilhouetteUniforms));
        SdlGpu.DrawPrimitives(renderPass, CornersPerSprite, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass, in GuiseInstance guise)
    {
        string look = pass switch
        {
            PaintingPass.Colors => "",
            PaintingPass.BrightLight => "Bright",
            PaintingPass.WhatShines => "Glowing",
            _ => "BrightGlowing",
        };

        PipelineSettings settings = CreateSettings(pass, guise.IsMesh, look + (guise.IsMesh ? "Mesh" : "") + "Guise") with
        {
            SamplerCount = LumpsSlot + 1,
            IsSeeThrough = !guise.IsSolid,

            // Through the holes of something solid, one can see its other side from within.
            HidesBacks = guise.IsMesh && !guise.IsSolid,
        };

        return Create(settings, guise.IsMesh);
    }

    private SdlGpuPipeline* CreateShimmerPipeline(PaintingPass pass, bool isMesh)
    {
        bool isTwice = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly;

        PipelineSettings settings = CreateSettings(pass, isMesh, (isMesh ? "Mesh" : "") + "Shimmer" + (isTwice ? "Twice" : "")) with
        {
            SamplerCount = SecondPictureSlot + 1,
            HidesNothing = true,
            HidesBacks = isMesh,
        };

        return Create(settings, isMesh);
    }

    private PipelineSettings CreateSettings(PaintingPass pass, bool isMesh, string fragmentShader)
    {
        return new PipelineSettings(isMesh ? "MeshGuise" : "SpriteGuise", fragmentShader)
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            FragmentUniformBufferCount = UniformSlot + 1,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
        };
    }

    private SdlGpuPipeline* GetShadowPipeline(bool isMesh)
    {
        ref SdlGpuPipeline* pipeline = ref isMesh ? ref meshShadows : ref spriteShadows;

        if (pipeline == null)
        {
            pipeline = Create(
                new PipelineSettings(isMesh ? "MeshGuise" : "SpriteGuise", isMesh ? "MeshGuiseShadow" : "GuiseShadow")
                {
                    VertexUniformBufferCount = PlacementSlot + 1,
                    FragmentUniformBufferCount = UniformSlot + 1,
                    SamplerCount = LumpsSlot + 1,
                    DepthFormat = ShadowMap.Format,
                    KeepsWhatIsOutOfReach = true,
                },
                isMesh);
        }

        return pipeline;
    }

    private SdlGpuPipeline* Create(in PipelineSettings settings, bool isMesh)
    {
        return isMesh
            ? PipelineFactory.CreateForMeshes(device, settings)
            : PipelineFactory.CreateForSpriteSilhouettes(device, settings);
    }
}
