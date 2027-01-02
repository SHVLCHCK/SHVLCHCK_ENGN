// 270102_code
// 270102_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws sprites that are turned in any direction or have sharp edges.</summary>
/// <remarks>It exists only from the first frame with such a sprite, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel.</param>
internal sealed unsafe class FreeSpriteRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint Corners = 4;
    private const int PassCount = 4;

    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount];
    private readonly InstanceBuffer<FreeSpriteInstance> buffer = new(device);

    /// <summary>Copies the sprites to the graphics card in the order in which they are drawn.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, DrawList list, DrawPlan plan)
    {
        ReadOnlySpan<int> order = plan.FreeSpriteOrder;
        ReadOnlySpan<FreeSpriteInstance> sprites = list.FreeSprites;
        Span<FreeSpriteInstance> memory = buffer.Map(order.Length);

        for (int index = 0; index < order.Length; index++)
        {
            memory[index] = sprites[order[index]];
        }

        buffer.Upload(commandBuffer, order.Length);
    }

    /// <summary>Gives the way to draw them in a pass.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass);
        }

        return pipeline;
    }

    /// <summary>Draws neighbors with the same texture. Their pipeline is chosen already.</summary>
    public void Draw(SdlGpuRenderPass* renderPass, in DrawBatch batch, DrawList list, DrawPlan plan)
    {
        DrawCommands.BindTexture(renderPass, list.FreeSpriteTextures[plan.FreeSpriteOrder[batch.First]]);
        SdlGpuBufferBinding binding = new() { Buffer = buffer.Handle };
        SdlGpu.BindVertexBuffers(renderPass, firstSlot: 0, in binding, bindingCount: 1);
        SdlGpu.DrawPrimitives(renderPass, Corners, (uint)batch.Count, firstVertex: 0, firstInstance: (uint)batch.First);
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        buffer.Dispose();
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass)
    {
        return PipelineFactory.CreateForFreeSprites(device, new PipelineSettings("FreeSprite", PaintingRenderer.FindLook(pass) + "FreeSprite")
        {
            VertexUniformBufferCount = 1,
            SamplerCount = 1,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        });
    }
}
