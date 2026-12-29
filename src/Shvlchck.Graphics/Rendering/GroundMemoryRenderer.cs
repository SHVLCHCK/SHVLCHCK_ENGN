// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Keeps what a <see cref="GroundMemory"/> knows on the graphics card, where the ground, the grass and the fog read it.</summary>
/// <remarks>It exists only from the first frame with a memory, so that other games do not pay for it.</remarks>
internal sealed unsafe class GroundMemoryRenderer(GraphicsDevice device) : IDisposable
{
    /// <summary>The marks have a copy for each halving of a tile. In a still smaller one, tiles that lie far apart would mix.</summary>
    private const int CopiesOfDents = 7;

    private readonly MemoryPicture dents = new(device, SdlGpuTextureFormat.RgFloat16, sizeof(HalfVector2), CopiesOfDents);
    private readonly MemoryPicture grass = new(device, SdlGpuTextureFormat.RgFloat16, sizeof(HalfVector2), copyCount: 1);
    private readonly MemoryPicture air = new(device, SdlGpuTextureFormat.RgbaFloat16, sizeof(StirredCell), copyCount: 1);
    private GroundMemory? shown;

    /// <summary>Where the pictures lie in the world.</summary>
    public GroundMemoryUniforms Uniforms { get; private set; }

    /// <summary>Whether fog has to be drawn as something that opens.</summary>
    public bool HasStirredAir { get; private set; }

    /// <summary>What lets a shader read the grass.</summary>
    public SdlGpuTextureSamplerBinding Grass => new() { Texture = grass.Handle, Sampler = device.GetSampler(TextureFilter.Smooth) };

    /// <summary>What lets a shader read the air.</summary>
    public SdlGpuTextureSamplerBinding Air => new() { Texture = air.Handle, Sampler = device.GetSampler(TextureFilter.Smooth) };

    /// <summary>Copies what has changed to the graphics card. Do this before drawing starts.</summary>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, GroundMemory memory)
    {
        if (shown != memory)
        {
            shown = memory;
            dents.Forget();
            grass.Forget();
            air.Forget();
        }

        Uniforms = GroundMemoryUniforms.From(memory);
        HasStirredAir = !memory.Air.IsEmpty;
        CopyDents(commandBuffer, memory.Dents);
        CopyGrass(commandBuffer, memory.Grass);

        if (HasStirredAir)
        {
            CopyAir(commandBuffer, memory.Air);
        }
    }

    /// <summary>Lets a fragment shader read the marks.</summary>
    public void BindDents(SdlGpuRenderPass* renderPass, uint slot)
    {
        PicturePass.BindPicture(renderPass, slot, dents.Handle, device.GetSampler(TextureFilter.Smooth, hasSmallerCopies: true));
    }

    public void Dispose()
    {
        dents.Dispose();
        grass.Dispose();
        air.Dispose();
    }

    private void CopyDents(SdlGpuCommandBuffer* commandBuffer, DentLayer layer)
    {
        if (!dents.NeedsCopy(layer.Grid.CellsPerSide, layer.LastChange))
        {
            return;
        }

        const int CellsPerTile = DentLayer.CellsPerTile;
        int length = CellsPerTile * CellsPerTile;
        Span<HalfVector2> cells = MemoryMarshal.Cast<byte, HalfVector2>(dents.Map());
        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        int count = 0;

        for (int tile = 0; tile < layer.Grid.Area.TileCount; tile++)
        {
            if (layer.GetChange(tile) <= dents.LastCopied)
            {
                continue;
            }

            int side = layer.Grid.Area.TilesPerSide;
            layer.WriteTile(tile, cells.Slice(count * length, length));
            dents.CopyPart(copyPass, count * length, tile % side * CellsPerTile, tile / side * CellsPerTile, CellsPerTile);
            count++;
        }

        dents.Unmap();
        SdlGpu.EndCopyPass(copyPass);
        dents.FinishCopy(commandBuffer, layer.LastChange);
    }

    private void CopyGrass(SdlGpuCommandBuffer* commandBuffer, TroddenLayer layer)
    {
        if (grass.NeedsCopy(layer.Grid.CellsPerSide, layer.LastChange))
        {
            layer.Write(MemoryMarshal.Cast<byte, HalfVector2>(grass.Map()));
            CopyWhole(commandBuffer, grass, layer.LastChange);
        }
    }

    private void CopyAir(SdlGpuCommandBuffer* commandBuffer, StirredLayer layer)
    {
        if (air.NeedsCopy(layer.Grid.CellsPerSide, layer.LastChange))
        {
            layer.Write(MemoryMarshal.Cast<byte, StirredCell>(air.Map()));
            CopyWhole(commandBuffer, air, layer.LastChange);
        }
    }

    private static void CopyWhole(SdlGpuCommandBuffer* commandBuffer, MemoryPicture picture, long change)
    {
        picture.Unmap();
        SdlGpuCopyPass* copyPass = SdlGpu.BeginCopyPass(commandBuffer);
        picture.CopyPart(copyPass, firstCell: 0, x: 0, y: 0, picture.Size);
        SdlGpu.EndCopyPass(copyPass);
        picture.FinishCopy(commandBuffer, change);
    }
}
