// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the sky and the things of the world with their light and haze, in plain colors or in bright light.</summary>
internal sealed unsafe class WorldRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private LightRenderer? lightRenderer;
    private SkyRenderer? skyRenderer;
    private SkyRenderer? brightSkyRenderer;
    private HazeRenderer? hazeRenderer;
    private BrightPipelines? brightPipelines;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public WorldRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        PlainPipelines = new ScenePipelines(device, targetFormat, sampleCount, hasHaze: false);
    }

    /// <summary>The ways to draw without a light and without a haze.</summary>
    public ScenePipelines PlainPipelines { get; }

    /// <summary>Draws the shadows and chooses the lamps. Returns null when the frame has no light.</summary>
    public LightRenderer? PrepareLight(SdlGpuCommandBuffer* commandBuffer, Frame frame, ScreenSize size, in Scene world)
    {
        if (frame.LightPose is not LightPose light)
        {
            return null;
        }

        lightRenderer ??= new LightRenderer(device, targetFormat, sampleCount);
        lightRenderer.Prepare(commandBuffer, light, frame.CameraPose, size, world);
        return lightRenderer;
    }

    /// <summary>Draws the sky and the world without the layers above the effects, in plain colors.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="canvas">Where the world is drawn.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="world">The world.</param>
    /// <param name="light">What <see cref="PrepareLight"/> gave.</param>
    /// <param name="bends">What bends the picture, or null when nothing does.</param>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        ScreenSize size,
        Frame frame,
        in Scene world,
        LightRenderer? light,
        BendRenderer? bends)
    {
        ColorPainter painter = new(PlainPipelines, light, GetHaze(frame), bends);
        DrawView(commandBuffer, canvas, WorldView.Through(frame.CameraPose, size.AspectRatio), frame, world, light, painter);
    }

    /// <summary>Draws what is seen in the mirror of water, in plain colors or in bright light.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="canvas">Where the mirrored world is drawn.</param>
    /// <param name="view">What the mirror shows.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="world">The world.</param>
    /// <param name="glows">How each sprite shines, for bright light.</param>
    /// <param name="light">What <see cref="PrepareLight"/> gave.</param>
    public void DrawInMirror(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        in WorldView view,
        Frame frame,
        in Scene world,
        GlowBuffer glows,
        LightRenderer? light)
    {
        if (frame.BrightLightPose is null)
        {
            MirrorPainter<ColorPainter> painter = new(new ColorPainter(PlainPipelines, light, GetHaze(frame), Bends: null));
            DrawView(commandBuffer, canvas, view, frame, world, light, painter);
            return;
        }

        brightPipelines ??= new BrightPipelines(device, sampleCount);
        MirrorPainter<BrightPainter> brightPainter = new(new BrightPainter(brightPipelines, glows, light, Bends: null));
        DrawBrightView(commandBuffer, canvas, view, frame, world, light, brightPainter);
    }

    /// <summary>Draws what is seen from a place for things that mirror it, always in bright light.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="canvas">Where it is drawn. Its pixels must be able to be brighter than white.</param>
    /// <param name="view">What is seen.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="world">The world.</param>
    /// <param name="glows">How each sprite shines.</param>
    /// <param name="light">What <see cref="PrepareLight"/> gave.</param>
    public void DrawAround(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        in WorldView view,
        Frame frame,
        in Scene world,
        GlowBuffer glows,
        LightRenderer? light)
    {
        brightPipelines ??= new BrightPipelines(device, sampleCount);
        MirrorPainter<BrightPainter> painter = new(new BrightPainter(brightPipelines, glows, light, Bends: null));
        DrawBrightView(commandBuffer, canvas, view, frame, world, light, painter);
    }

    private void DrawView<TPainter>(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        in WorldView view,
        Frame frame,
        in Scene world,
        LightRenderer? light,
        in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        DrawPart part = world.Plan.MainPart;
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, frame.BackgroundColor, BatchDrawer.FindFirstPassEnd(world.Plan, part, painter));

        if (frame.SkyPose is SkyPose sky)
        {
            skyRenderer ??= new SkyRenderer(device, targetFormat, sampleCount, isBright: false);
            skyRenderer.Draw(commandBuffer, renderPass, sky, frame, view);
        }

        PushSurroundings(commandBuffer, frame, world, view, light);
        BatchDrawer.Draw(commandBuffer, renderPass, canvas, world, part, painter);
    }

    /// <summary>Does the same as <see cref="Draw"/> in light that can be brighter than white.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="canvas">Where the world is drawn.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="world">The world.</param>
    /// <param name="glows">How each sprite shines.</param>
    /// <param name="light">What <see cref="PrepareLight"/> gave.</param>
    /// <param name="bends">What bends the picture, or null when nothing does.</param>
    public void DrawBright(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        ScreenSize size,
        Frame frame,
        in Scene world,
        GlowBuffer glows,
        LightRenderer? light,
        BendRenderer? bends)
    {
        brightPipelines ??= new BrightPipelines(device, sampleCount);
        BrightPainter painter = new(brightPipelines, glows, light, bends);
        DrawBrightView(commandBuffer, canvas, WorldView.Through(frame.CameraPose, size.AspectRatio), frame, world, light, painter);
    }

    private void DrawBrightView<TPainter>(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        in WorldView view,
        Frame frame,
        in Scene world,
        LightRenderer? light,
        in TPainter painter)
        where TPainter : struct, IBatchPainter
    {
        DrawPart part = world.Plan.MainPart;
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, ColorScale.ToLight(frame.BackgroundColor), BatchDrawer.FindFirstPassEnd(world.Plan, part, painter));

        if (frame.SkyPose is SkyPose sky)
        {
            brightSkyRenderer ??= new SkyRenderer(device, LampRenderer.LightFormat, sampleCount, isBright: true);
            brightSkyRenderer.Draw(commandBuffer, renderPass, sky, frame, view);
        }

        DrawCommands.PushScene(commandBuffer, view.Scene);
        PushLight(commandBuffer, frame, light);
        HazeRenderer.Push(commandBuffer, HazeUniforms.ForBrightLight(frame.HazePose, view.Eye, FindHorizonColor(frame)));
        BatchDrawer.Draw(commandBuffer, renderPass, canvas, world, part, painter);
    }

    /// <summary>Draws the layers above the effects and ends the pass. They always have plain colors.</summary>
    public void DrawAboveEffects(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        ScreenSize size,
        Frame frame,
        in Scene world,
        LightRenderer? light)
    {
        PushSurroundings(commandBuffer, frame, world, WorldView.Through(frame.CameraPose, size.AspectRatio), light);
        BatchDrawer.Draw(
            commandBuffer, renderPass, canvas, world, world.Plan.PartAboveEffects, CreatePainterAboveEffects(frame, light));
    }

    /// <summary>Says how the pass for <see cref="DrawAboveEffects"/> must end.</summary>
    public PassEnd FindPassEndAboveEffects(Frame frame, in Scene world, LightRenderer? light)
    {
        return BatchDrawer.FindFirstPassEnd(world.Plan, world.Plan.PartAboveEffects, CreatePainterAboveEffects(frame, light));
    }

    public static void PushCamera(SdlGpuCommandBuffer* commandBuffer, in CameraPose pose, ScreenSize size)
    {
        DrawCommands.PushScene(commandBuffer, SceneUniforms.ForCamera(pose, size.AspectRatio));
    }

    public void Dispose()
    {
        brightPipelines?.Dispose();
        brightSkyRenderer?.Dispose();
        lightRenderer?.Dispose();
        skyRenderer?.Dispose();
        hazeRenderer?.Dispose();
        PlainPipelines.Dispose();
    }

    private static Color FindHorizonColor(Frame frame)
    {
        return frame.SkyPose?.HorizonColor ?? frame.BackgroundColor;
    }

    /// <summary>Gives the camera, the light and the haze to the shaders.</summary>
    /// <remarks>This comes after the sky and after the effects, because their shaders keep other numbers in the same places.</remarks>
    private static void PushSurroundings(
        SdlGpuCommandBuffer* commandBuffer, Frame frame, in Scene world, in WorldView view, LightRenderer? light)
    {
        DrawCommands.PushScene(commandBuffer, view.Scene);
        PushLight(commandBuffer, frame, light);

        // A flat view has no distances, so it has no haze.
        if (frame.HazePose is HazePose haze && view.Eye is Vector3 eye)
        {
            HazeRenderer.Push(commandBuffer, HazeUniforms.From(haze, eye, FindHorizonColor(frame)));
        }
        else if (!frame.DrawList.Paintings.IsEmpty || !frame.DrawList.Patterns.IsEmpty || !frame.DrawList.Guises.IsEmpty
            || !frame.DrawList.Waters.IsEmpty || !frame.DrawList.Materials.IsEmpty || frame.DrawList.HasFoliage || world.Weather is not null)
        {
            // The shaders of paintings, patterns, guises, water, materials, foliage and weather always have a haze. This one changes nothing.
            HazeRenderer.Push(commandBuffer, default);
        }
    }

    /// <summary>The shaders of guises, water, materials and foliage always have a light, but do not use it on a frame without one.</summary>
    private static void PushLight(SdlGpuCommandBuffer* commandBuffer, Frame frame, LightRenderer? light)
    {
        if (light is not null)
        {
            light.Push(commandBuffer);
        }
        else if (!frame.DrawList.Guises.IsEmpty || !frame.DrawList.Waters.IsEmpty || !frame.DrawList.Materials.IsEmpty || frame.DrawList.HasFoliage)
        {
            LightRenderer.PushNothing(commandBuffer);
        }
    }

    private ColorPainter CreatePainterAboveEffects(Frame frame, LightRenderer? light)
    {
        return new ColorPainter(PlainPipelines, light, GetHaze(frame), Bends: null);
    }

    private HazeRenderer? GetHaze(Frame frame)
    {
        return frame.HasVisibleHaze ? hazeRenderer ??= new HazeRenderer(device, targetFormat, sampleCount) : null;
    }
}
