// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the world a second time, to find what shines by itself and is not covered.</summary>
/// <remarks>It exists only from the first frame on which something shines, so that other games do not pay for it.</remarks>
internal sealed unsafe class GlowRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly SdlGpuTextureFormat format;
    private readonly bool isBright;
    private readonly ResizableTexture ownColors;
    private readonly ResizableTexture halos;
    private readonly Canvas canvas;
    private readonly GlowPipelines plainPipelines;
    private readonly GlowBuffer glows;
    private readonly BlurredHalo blurredHalo;
    private GlowPipelines? hazyPipelines;
    private BendRenderer? bendRenderer;

    /// <param name="device">The device to draw with.</param>
    /// <param name="sampleCount">As many as the world has, so that the edges fit together.</param>
    /// <param name="glows">How each sprite shines. The caller fills it before drawing.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public GlowRenderer(GraphicsDevice device, SdlGpuSampleCount sampleCount, GlowBuffer glows, bool isBright)
    {
        this.device = device;
        this.sampleCount = sampleCount;
        this.glows = glows;
        this.isBright = isBright;
        format = isBright ? LampRenderer.LightFormat : SdlGpuTextureFormat.Rgba8;
        ownColors = ResizableTexture.CreatePicture(device, format);
        halos = ResizableTexture.CreatePicture(device, format);
        canvas = new Canvas(device, format, sampleCount, hasSecondPicture: true);
        plainPipelines = new GlowPipelines(device, format, sampleCount, isBright, isBright);
        blurredHalo = new BlurredHalo(device);
    }

    /// <summary>The colors of what shines, without what covers them.</summary>
    public SdlGpuTexture* OwnColors => ownColors.Handle;

    /// <summary>Draws what shines. Give the camera and the haze to the shaders first.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="world">The world, whose sprites are on the graphics card already.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="hasHaze">Whether there is a haze.</param>
    /// <param name="surroundings">What places that bend the picture need to know.</param>
    public void DrawOwnColors(
        SdlGpuCommandBuffer* commandBuffer, in Scene world, ScreenSize size, bool hasHaze, in BendSurroundings surroundings)
    {
        ownColors.Resize(size);
        halos.Resize(size);
        canvas.Prepare(ownColors.Handle, halos.Handle, size);

        DrawPart part = world.Plan.PartWithGlow;
        GlowPipelines pipelines = hasHaze && !isBright
            ? hazyPipelines ??= new GlowPipelines(device, format, sampleCount, hasHaze: true, isBright)
            : plainPipelines;
        GlowPainter painter = new(
            pipelines, glows, PrepareBends(world, surroundings), isBright ? PaintingPass.WhatShinesBrightly : PaintingPass.WhatShines);
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, Color.Black with { Alpha = 0f }, BatchDrawer.FindFirstPassEnd(world.Plan, part, painter));
        BatchDrawer.Draw(commandBuffer, renderPass, canvas, world, part, painter);
    }

    /// <summary>Draws the soft halos around what <see cref="DrawOwnColors"/> found.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="reach">How far they reach, in pixels.</param>
    public SdlGpuTexture* DrawHalos(SdlGpuCommandBuffer* commandBuffer, ScreenSize size, float reach)
    {
        return blurredHalo.Draw(commandBuffer, halos.Handle, size, reach);
    }

    public void Dispose()
    {
        bendRenderer?.Dispose();
        hazyPipelines?.Dispose();
        blurredHalo.Dispose();
        plainPipelines.Dispose();
        canvas.Dispose();
        halos.Dispose();
        ownColors.Dispose();
    }

    private BendRenderer? PrepareBends(in Scene world, in BendSurroundings surroundings)
    {
        if (world.List.Bends.IsEmpty)
        {
            return null;
        }

        bendRenderer ??= new BendRenderer(device, format, sampleCount, hasSecondPicture: true);
        bendRenderer.Prepare(surroundings);
        return bendRenderer;
    }
}
