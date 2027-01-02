// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws things with a raised edge, such as the frame of a card.</summary>
/// <remarks>It exists only from the first frame with such a thing, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
internal sealed unsafe class ReliefRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint ViewerSlot = 1;
    private const uint Corners = 4;
    private const int PassCount = 4;

    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount];
    private readonly InstanceBuffer<ReliefInstance> buffer = new(device);

    /// <summary>Where the viewer is, with a last number of 1, or the direction to the viewer in a flat view, with 0.</summary>
    private Vector4 viewer;

    /// <summary>Copies the things to the graphics card in the order in which they are drawn.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, DrawList list, DrawPlan plan, in CameraPose camera)
    {
        viewer = camera.Eye is Vector3 eye ? new Vector4(eye, 1f) : new Vector4(-camera.Forward, 0f);
        ReadOnlySpan<int> order = plan.ReliefOrder;
        ReadOnlySpan<ReliefInstance> reliefs = list.Reliefs;
        Span<ReliefInstance> memory = buffer.Map(order.Length);

        for (int index = 0; index < order.Length; index++)
        {
            memory[index] = reliefs[order[index]];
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

    /// <summary>Draws neighbors whose signs are on the same texture. Their pipeline is chosen already.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in DrawBatch batch, DrawList list, DrawPlan plan)
    {
        Vector4 place = viewer;
        SdlGpu.PushVertexUniformData(commandBuffer, ViewerSlot, &place, (uint)sizeof(Vector4));
        DrawCommands.BindTexture(renderPass, FindTexture(batch, list, plan));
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

    /// <summary>Only signs need a texture. Direct3D 12 wants something in every slot, also when the shader does not read it.</summary>
    private Texture FindTexture(in DrawBatch batch, DrawList list, DrawPlan plan)
    {
        for (int index = batch.First; index < batch.First + batch.Count; index++)
        {
            if (list.ReliefTextures[plan.ReliefOrder[index]] is Texture texture)
            {
                return texture;
            }
        }

        return device.White;
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass)
    {
        return PipelineFactory.CreateForReliefs(device, new PipelineSettings("Relief", PaintingRenderer.FindLook(pass) + "Relief")
        {
            VertexUniformBufferCount = ViewerSlot + 1,
            SamplerCount = 1,
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        });
    }
}
