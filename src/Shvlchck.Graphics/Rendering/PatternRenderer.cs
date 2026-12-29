// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws mixed patterns on flat things, balls and bands.</summary>
/// <remarks>It exists only from the first frame with such a pattern, so that other games do not pay for it.</remarks>
internal sealed unsafe class PatternRenderer : IDisposable
{
    /// <summary>The shaders share these slots with lit things: a picture of lumps, the shadow map, and the distances.</summary>
    private const uint LumpsSlot = 0;
    private const uint ShadowMapSlot = 1;
    private const uint DistancesSlot = 2;
    private const uint CornersPerPattern = 4;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly Texture lumps;
    private readonly InstanceBuffer<PatternInstance> buffer;

    /// <summary>One for each <see cref="PaintingPass"/>, and then the same for balls. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[8];
    private SdlGpuTexture* distances;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public PatternRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        buffer = new InstanceBuffer<PatternInstance>(device);
        lumps = device.CreateTexture(LumpsPicture.Create(), smallerCopies: 0);
    }

    /// <summary>Adds the command that copies the patterns to the graphics card. Do this before drawing starts.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, DrawList list, DrawPlan plan)
    {
        ReadOnlySpan<int> order = plan.PatternOrder;
        ReadOnlySpan<PatternInstance> patterns = list.Patterns;
        Span<PatternInstance> memory = buffer.Map(order.Length);

        for (int index = 0; index < order.Length; index++)
        {
            memory[index] = patterns[order[index]];
        }

        buffer.Upload(commandBuffer, order.Length);
        distances = null;
    }

    /// <summary>Says how far away solid things are on this frame. The list of the frame knows when a pattern needs it.</summary>
    public void UseDistances(SdlGpuTexture* picture)
    {
        distances = picture;
    }

    /// <summary>Gives the way to draw in a pass.</summary>
    /// <param name="pass">What the pass draws.</param>
    /// <param name="isBall">Whether the patterns cover balls. Their shader finds out what hides them, because a ball is not flat.</param>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass, bool isBall)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass + (isBall ? 4 : 0)];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass, isBall);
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
        SdlGpu.DrawPrimitives(renderPass, CornersPerPattern, (uint)batch.Count, firstVertex: 0, firstInstance: (uint)batch.First);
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

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass, bool isBall)
    {
        string fragmentShader = pass switch
        {
            PaintingPass.Colors => "PatternPainting",
            PaintingPass.BrightLight => "BrightPatternPainting",
            PaintingPass.WhatShines => "GlowingPatternPainting",
            _ => "BrightGlowingPatternPainting",
        };

        return PipelineFactory.CreateForPatterns(device, new PipelineSettings("PatternPainting", fragmentShader)
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = HazeRenderer.UniformBufferCount,
            SamplerCount = DistancesSlot + 1,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
            IgnoresDepth = isBall,
        });
    }
}
