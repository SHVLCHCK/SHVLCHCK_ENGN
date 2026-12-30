// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Holds how each sprite of the current frame shines, on the graphics card and in the order in which they are drawn.</summary>
/// <param name="device">The device to draw with.</param>
/// <param name="mostBrightness">What is brighter counts as this bright. Only bright light can show more than 1.</param>
internal sealed unsafe class GlowBuffer(GraphicsDevice device, float mostBrightness) : IDisposable
{
    private readonly InstanceBuffer<Glow> buffer = new(device);
    private SdlGpuBuffer* sprites;

    /// <summary>Adds the command that copies them to the graphics card. Do this before drawing starts.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, in Scene scene)
    {
        ReadOnlySpan<int> order = scene.Plan.SpriteOrder;
        ReadOnlySpan<Glow> listed = scene.List.Glows;

        sprites = scene.Sprites.Handle;

        if (order.IsEmpty)
        {
            return;
        }

        Span<Glow> memory = buffer.Map(order.Length);

        if (listed.IsEmpty)
        {
            memory.Clear();
        }
        else
        {
            Copy(listed, order, memory);
        }

        buffer.Upload(commandBuffer, order.Length);
    }

    /// <summary>Lets the pipelines for glowing sprites read them. Each new pass needs this again.</summary>
    public void Bind(SdlGpuRenderPass* renderPass)
    {
        // There is no memory before the first sprite, and nothing reads it then.
        if (buffer.Handle == null)
        {
            return;
        }

        // Direct3D 12 stops when there is nothing in the place before, even when something is drawn that reads neither of them.
        SdlGpuBufferBinding spriteBinding = new() { Buffer = sprites };
        SdlGpuBufferBinding glows = new() { Buffer = buffer.Handle };
        SdlGpu.BindVertexBuffers(renderPass, firstSlot: 0, in spriteBinding, bindingCount: 1);
        SdlGpu.BindVertexBuffers(renderPass, PipelineFactory.GlowBufferSlot, in glows, bindingCount: 1);
    }

    public void Dispose()
    {
        buffer.Dispose();
    }

    private void Copy(ReadOnlySpan<Glow> listed, ReadOnlySpan<int> order, Span<Glow> memory)
    {
        for (int index = 0; index < order.Length; index++)
        {
            Glow glow = listed[order[index]];
            memory[index] = glow with { Brightness = MathF.Min(glow.Brightness, mostBrightness) };
        }
    }
}
