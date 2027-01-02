// 270102_code
// 270102_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws clouds, glows, marks, bands and more, which the graphics card paints with formulas.</summary>
/// <remarks>It exists only from the first frame with something painted, so that other games do not pay for it.</remarks>
internal sealed unsafe class PaintingRenderer : IDisposable
{
    /// <summary>The shaders share these slots with lit things: a picture of lumps, the shadow map, and the distances.</summary>
    private const uint LumpsSlot = 0;
    private const uint ShadowMapSlot = 1;
    private const uint DistancesSlot = 2;
    private const uint CornersPerPainting = 4;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly Texture lumps;
    private readonly InstanceBuffer<PaintingInstance> buffer;

    /// <summary>
    /// One for each <see cref="PaintingPass"/>, first without light and then with it, and then the same for marks on surfaces. Each exists only
    /// when it is needed.
    /// </summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[16];
    private SdlGpuTexture* distances;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public PaintingRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        buffer = new InstanceBuffer<PaintingInstance>(device);
        lumps = device.CreateTexture(LumpsPicture.Create(), smallerCopies: 0);
    }

    /// <summary>Adds the command that copies what will be painted to the graphics card. Do this before drawing starts.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, DrawList list, DrawPlan plan)
    {
        ReadOnlySpan<int> order = plan.PaintingOrder;
        ReadOnlySpan<PaintingInstance> paintings = list.Paintings;
        Span<PaintingInstance> memory = buffer.Map(order.Length);

        for (int index = 0; index < order.Length; index++)
        {
            memory[index] = paintings[order[index]];
        }

        buffer.Upload(commandBuffer, order.Length);
        distances = null;
    }

    /// <summary>Says how far away solid things are on this frame. Without it, nothing fades where it meets them.</summary>
    public void UseDistances(SdlGpuTexture* picture)
    {
        distances = picture;
    }

    /// <summary>Gives the way to draw in a pass.</summary>
    /// <param name="pass">What the pass draws.</param>
    /// <param name="isLit">Whether the things take the light of the world.</param>
    /// <param name="isOnSurface">Whether they are marks that lie on what is solid there.</param>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass, bool isLit, bool isOnSurface)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass + (isLit ? 4 : 0) + (isOnSurface ? 8 : 0)];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass, isLit, isOnSurface);
        }

        return pipeline;
    }

    /// <summary>Draws neighbors in the drawing order. Their pipeline is chosen already.</summary>
    public void Draw(SdlGpuRenderPass* renderPass, in DrawBatch batch, bool hasShadowMap)
    {
        SdlGpuSampler* sampler = device.GetSampler(TextureFilter.Smooth);
        PicturePass.BindPicture(renderPass, LumpsSlot, lumps.Handle, sampler);

        // Direct3D 12 wants something in every slot, also when the shader does not read it.
        if (!hasShadowMap)
        {
            PicturePass.BindPicture(renderPass, ShadowMapSlot, lumps.Handle, sampler);
        }

        // A distance between two pixels means nothing, so this one is read pixel by pixel.
        SdlGpuSampler* pixelSampler = device.GetSampler(TextureFilter.Pixelated);
        PicturePass.BindPicture(renderPass, DistancesSlot, distances == null ? lumps.Handle : distances, pixelSampler);

        SdlGpuBufferBinding binding = new() { Buffer = buffer.Handle };
        SdlGpu.BindVertexBuffers(renderPass, firstSlot: 0, in binding, bindingCount: 1);
        SdlGpu.DrawPrimitives(
            renderPass, CornersPerPainting, (uint)batch.Count, firstVertex: 0, firstInstance: (uint)batch.First);
    }

    /// <summary>Gives how the name of a shader begins that draws for a pass.</summary>
    public static string FindLook(PaintingPass pass)
    {
        return pass switch
        {
            PaintingPass.Colors => "",
            PaintingPass.BrightLight => "Bright",
            PaintingPass.WhatShines => "Glowing",
            _ => "BrightGlowing",
        };
    }

    /// <summary>Gives the kind of pixels in the picture of a pass.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    public static SdlGpuTextureFormat FindFormat(PaintingPass pass, SdlGpuTextureFormat targetFormat)
    {
        return pass switch
        {
            PaintingPass.Colors => targetFormat,
            PaintingPass.WhatShines => SdlGpuTextureFormat.Rgba8,
            _ => LampRenderer.LightFormat,
        };
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        buffer.Dispose();
        lumps.Dispose();
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass, bool isLit, bool isOnSurface)
    {
        string name = isOnSurface ? "SurfacePainting" : "Painting";
        string light = isLit ? "Lit" : string.Empty;
        string fragmentShader = pass switch
        {
            PaintingPass.Colors => light + name,
            PaintingPass.BrightLight => "Bright" + light + name,
            PaintingPass.WhatShines => "Glowing" + name,
            _ => "BrightGlowing" + name,
        };

        return PipelineFactory.CreateForPaintings(device, new PipelineSettings(isOnSurface ? name : light + name, fragmentShader)
        {
            VertexUniformBufferCount = isLit ? LightRenderer.LampsForCornersSlot + 1 : 1,
            FragmentUniformBufferCount = HazeRenderer.UniformBufferCount,
            SamplerCount = DistancesSlot + 1,
            ColorFormat = FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,

            // The shader looks up what is solid behind a mark, wherever the corners are.
            IgnoresDepth = isOnSurface,
        });
    }
}

/// <summary>What a pass draws, for <see cref="PaintingRenderer.GetPipeline"/> and <see cref="SilhouetteRenderer.GetPipeline"/>.</summary>
internal enum PaintingPass
{
    /// <summary>The world in its colors.</summary>
    Colors = 0,

    /// <summary>The world in light that can be brighter than white.</summary>
    BrightLight = 1,

    /// <summary>Only what shines by itself.</summary>
    WhatShines = 2,

    /// <summary>Only what shines by itself, in light that can be brighter than white.</summary>
    WhatShinesBrightly = 3,
}
