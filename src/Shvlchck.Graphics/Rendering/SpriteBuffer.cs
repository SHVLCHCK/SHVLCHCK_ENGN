// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Holds the sprites of the current frame on the graphics card, in the order in which they are drawn.</summary>
internal sealed unsafe class SpriteBuffer(GraphicsDevice device) : IDisposable
{
    private readonly InstanceBuffer<SpriteInstance> buffer = new(device);

    /// <summary>The sprites in drawing order, or null before the first upload.</summary>
    public SdlGpuBuffer* Handle => buffer.Handle;

    /// <summary>Adds the command that copies the sprites to the graphics card. Do this before drawing starts.</summary>
    /// <param name="commandBuffer">The commands of the current frame.</param>
    /// <param name="list">What has the sprites.</param>
    /// <param name="order">The place of each sprite in <paramref name="list"/>, in the order in which to draw them.</param>
    /// <param name="grid">What puts sprites on whole pixels, or null to leave them where they are.</param>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, DrawList list, ReadOnlySpan<int> order, PixelArtGrid? grid)
    {
        if (order.IsEmpty)
        {
            return;
        }

        Span<SpriteInstance> memory = buffer.Map(order.Length);

        if (grid is PixelArtGrid pixelArtGrid)
        {
            CopyToGrid(list, order, pixelArtGrid, memory);
        }
        else
        {
            Copy(list, order, memory);
        }

        buffer.Upload(commandBuffer, order.Length);
    }

    public void Dispose()
    {
        buffer.Dispose();
    }

    private static void Copy(DrawList list, ReadOnlySpan<int> order, Span<SpriteInstance> memory)
    {
        ReadOnlySpan<SpriteInstance> sprites = list.Sprites;

        for (int index = 0; index < order.Length; index++)
        {
            memory[index] = sprites[order[index]];
        }
    }

    private static void CopyToGrid(
        DrawList list, ReadOnlySpan<int> order, in PixelArtGrid grid, Span<SpriteInstance> memory)
    {
        ReadOnlySpan<SpriteInstance> sprites = list.Sprites;
        ReadOnlySpan<Texture> textures = list.SpriteTextures;

        for (int index = 0; index < order.Length; index++)
        {
            int place = order[index];
            memory[index] = grid.Place(sprites[place], textures[place]);
        }
    }
}
