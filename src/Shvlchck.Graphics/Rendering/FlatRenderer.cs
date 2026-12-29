// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws what only a flat view shows: water from the side, fog, slime, jelly, and what falls from the sky.</summary>
/// <remarks>It exists only from the first frame with such a thing, so that other games do not pay for it.</remarks>
/// <param name="device">The device to draw with.</param>
/// <param name="targetFormat">The kind of pixels in the player's picture.</param>
/// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
internal sealed unsafe class FlatRenderer(
    GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount) : IDisposable
{
    private const uint PlacementSlot = 1;

    /// <summary>The first two belong to the light and the haze, which the next thing may need again.</summary>
    private const uint UniformSlot = 2;
    private const uint Corners = 4;
    private const int PassCount = 4;
    private const int KindCount = 5;

    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[PassCount * KindCount];
    private readonly InstanceBuffer<FlatDrop> drops = new(device);
    private CameraPose camera;
    private ScreenSize size;

    /// <summary>Gets ready for a frame. Do this before drawing starts.</summary>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, FlatList list, in CameraPose newCamera, ScreenSize newSize)
    {
        camera = newCamera;
        size = newSize;

        if (!list.Drops.IsEmpty)
        {
            list.Drops.CopyTo(drops.Map(list.Drops.Length));
            drops.Upload(commandBuffer, list.Drops.Length);
        }
    }

    /// <summary>Gives the way to draw a thing in a pass, or null when it has nothing to show there.</summary>
    public SdlGpuPipeline* GetPipeline(PaintingPass pass, FlatKind kind)
    {
        bool isOwnLight = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly;

        // Light shines through fog and rain, so those pictures need nothing of them.
        if (isOwnLight && kind is (FlatKind.Bank or FlatKind.Drops))
        {
            return null;
        }

        ref SdlGpuPipeline* pipeline = ref pipelines[(int)pass + (PassCount * (int)kind)];

        if (pipeline == null)
        {
            pipeline = CreatePipeline(pass, kind);
        }

        return pipeline;
    }

    /// <summary>Draws one thing. Its pipeline is chosen already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="canvas">What has the picture behind water.</param>
    /// <param name="list">What there is to draw.</param>
    /// <param name="index">Which of it to draw.</param>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Canvas canvas, FlatList list, int index)
    {
        FlatThing thing = list.Things[index];

        switch (thing.Kind)
        {
            case FlatKind.SideWater:
                DrawWater(commandBuffer, renderPass, canvas, list, thing);
                break;
            case FlatKind.Bank:
                BankUniforms bank = list.Banks[thing.Index];
                DrawArea(commandBuffer, renderPass, bank.Area, thing.Depth, bank);
                break;
            case FlatKind.Slime:
                DrawArea(commandBuffer, renderPass, list.SlimeAreas[thing.Index], thing.Depth, list.Slimes[thing.Index]);
                break;
            case FlatKind.Jelly:
                DrawJelly(commandBuffer, renderPass, list.Jellies[thing.Index]);
                break;
            default:
                DrawDrops(commandBuffer, renderPass, thing);
                break;
        }
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        drops.Dispose();
    }

    private void DrawWater(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Canvas canvas, FlatList list, in FlatThing thing)
    {
        SdlGpuSampler* sampler = device.GetPictureSampler();
        PicturePass.BindPicture(renderPass, slot: 0, canvas.PictureBehind, sampler);

        if (canvas.SecondPictureBehind != canvas.PictureBehind)
        {
            PicturePass.BindPicture(renderPass, slot: 1, canvas.SecondPictureBehind, sampler);
        }

        SideWaterUniforms uniforms = list.Waters[thing.Index];
        uniforms.UsePicture(camera, size);
        DrawArea(commandBuffer, renderPass, list.WaterAreas[thing.Index], thing.Depth, uniforms);
    }

    private void DrawJelly(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in JellyInstance jelly)
    {
        // It is moved to whole pixels of the picture just like the sprite, so that nothing jumps when it comes to rest.
        SpriteInstance placed = camera.Grid is PixelArtGrid grid ? grid.Place(jelly.Sprite, jelly.Texture) : jelly.Sprite;
        DrawCommands.BindTexture(renderPass, jelly.Texture);
        DrawArea(commandBuffer, renderPass, JellyUniforms.FindArea(placed), placed.Center.Z, JellyUniforms.From(jelly, placed));
    }

    private void DrawDrops(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in FlatThing thing)
    {
        FlatDropUniforms uniforms = FlatDropUniforms.From(thing, camera.ViewHeight / size.Height);
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &uniforms, (uint)sizeof(FlatDropUniforms));
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(FlatDropUniforms));
        SdlGpuBufferBinding binding = new() { Buffer = drops.Handle };
        SdlGpu.BindVertexBuffers(renderPass, firstSlot: 0, in binding, bindingCount: 1);
        SdlGpu.DrawPrimitives(renderPass, Corners, (uint)thing.Count, firstVertex: 0, firstInstance: (uint)thing.Index);
    }

    private static void DrawArea<TUniforms>(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Vector4 area, float depth, TUniforms uniforms)
        where TUniforms : unmanaged
    {
        FlatPlacement placement = new(area, new Vector4(depth, 0f, 0f, 0f));
        SdlGpu.PushVertexUniformData(commandBuffer, PlacementSlot, &placement, (uint)sizeof(FlatPlacement));
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(TUniforms));
        SdlGpu.DrawPrimitives(renderPass, Corners, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    private SdlGpuPipeline* CreatePipeline(PaintingPass pass, FlatKind kind)
    {
        bool isOwnLight = pass is PaintingPass.WhatShines or PaintingPass.WhatShinesBrightly;
        string name = kind switch
        {
            FlatKind.SideWater => "SideWater",
            FlatKind.Bank => "FogBank",
            FlatKind.Slime => "Slime",
            FlatKind.Jelly => "Jelly",
            _ => "FlatFalling",
        };
        string before = pass switch
        {
            PaintingPass.Colors => string.Empty,
            PaintingPass.BrightLight => "Bright",
            PaintingPass.WhatShines => "Glowing",

            // Water only mirrors light that is there already, so it does not matter on which scale that is.
            _ => kind == FlatKind.SideWater ? "Glowing" : "BrightGlowing",
        };
        PipelineSettings settings = new(kind == FlatKind.Drops ? "FlatFalling" : "FlatArea", before + name)
        {
            VertexUniformBufferCount = PlacementSlot + 1,
            FragmentUniformBufferCount = UniformSlot + 1,
            SamplerCount = kind switch { FlatKind.SideWater => isOwnLight ? 2u : 1u, FlatKind.Jelly => 1, _ => 0 },
            ColorFormat = PaintingRenderer.FindFormat(pass, targetFormat),
            HasSecondPicture = isOwnLight,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = kind != FlatKind.SideWater,
        };

        return kind switch
        {
            FlatKind.SideWater => PipelineFactory.CreateForBends(device, settings),
            FlatKind.Drops => PipelineFactory.CreateForFlatDrops(device, settings),
            _ => PipelineFactory.CreateForFlatAreas(device, settings),
        };
    }
}
