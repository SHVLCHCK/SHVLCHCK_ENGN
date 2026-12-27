// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws a frame on a picture, which is either the window's next picture or one that will be saved.</summary>
internal sealed unsafe class SceneRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly SpriteBuffer worldSprites;
    private readonly SpriteBuffer screenSprites;
    private readonly Canvas worldCanvas;
    private readonly ScenePipelines worldPipelines;

    /// <summary>The same ones as for the world, unless that one smooths its edges.</summary>
    private readonly Canvas screenCanvas;
    private readonly ScenePipelines screenPipelines;

    private readonly DrawPlan worldPlan = new();
    private readonly DrawPlan screenPlan = new();
    private LightRenderer? lightRenderer;
    private SkyRenderer? skyRenderer;
    private HazeRenderer? hazeRenderer;
    private EffectsRenderer? effectsRenderer;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world. Four make the edges of shapes smooth.</param>
    public SceneRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        worldSprites = new SpriteBuffer(device);
        screenSprites = new SpriteBuffer(device);
        worldCanvas = new Canvas(device, targetFormat, sampleCount);
        worldPipelines = new ScenePipelines(device, targetFormat, sampleCount, hasHaze: false);

        // Texts and menus are flat pictures without edges to smooth. They are drawn after the samples of the world are mixed, so
        // they look exactly the same with and without smoothing, and see-through ones cover the finished picture.
        bool isScreenLikeWorld = sampleCount == SdlGpuSampleCount.One;
        screenCanvas = isScreenLikeWorld ? worldCanvas : new Canvas(device, targetFormat, SdlGpuSampleCount.One);
        screenPipelines = isScreenLikeWorld
            ? worldPipelines
            : new ScenePipelines(device, targetFormat, SdlGpuSampleCount.One, hasHaze: false);
    }

    /// <summary>Adds the commands that draw the frame. The caller submits them.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        worldPlan.Build(frame.DrawList, frame.CameraPose, frame.EffectsPose?.LastLayer);
        screenPlan.Build(frame.ScreenDrawList, frame.ScreenPose);
        worldSprites.Upload(commandBuffer, frame.DrawList, worldPlan.SpriteOrder, frame.CameraPose.Grid);
        screenSprites.Upload(commandBuffer, frame.ScreenDrawList, screenPlan.SpriteOrder, grid: null);

        Scene world = new(frame.DrawList, worldPlan, worldSprites);
        LightRenderer? worldLight = PrepareLight(commandBuffer, frame, world);

        if (frame.EffectsPose is EffectsPose effects)
        {
            DrawWorldWithEffects(commandBuffer, target, targetSize, frame, effects, world, worldLight);
        }
        else
        {
            worldCanvas.Prepare(target, targetSize);
            DrawWorld(commandBuffer, worldCanvas, targetSize, frame, world, worldLight);
        }

        if (!screenPlan.Batches.IsEmpty)
        {
            DrawScreen(commandBuffer, target, targetSize, frame);
        }
    }

    public void Dispose()
    {
        effectsRenderer?.Dispose();
        lightRenderer?.Dispose();
        skyRenderer?.Dispose();
        hazeRenderer?.Dispose();

        if (screenCanvas != worldCanvas)
        {
            screenPipelines.Dispose();
            screenCanvas.Dispose();
        }

        worldPipelines.Dispose();
        worldCanvas.Dispose();
        screenSprites.Dispose();
        worldSprites.Dispose();
    }

    private static void PushCamera(SdlGpuCommandBuffer* commandBuffer, in CameraPose pose, ScreenSize targetSize)
    {
        DrawCommands.PushScene(commandBuffer, SceneUniforms.ForCamera(pose, targetSize.AspectRatio));
    }

    /// <summary>Draws the sky and the world without the layers above the effects, if there are any.</summary>
    private void DrawWorld(
        SdlGpuCommandBuffer* commandBuffer,
        Canvas canvas,
        ScreenSize targetSize,
        Frame frame,
        in Scene world,
        LightRenderer? worldLight)
    {
        DrawPart part = worldPlan.MainPart;
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, frame.BackgroundColor, isLast: part.DepthClearCount == 0);
        DrawSky(commandBuffer, renderPass, frame, targetSize);
        DrawWorldPart(commandBuffer, renderPass, canvas, targetSize, frame, world, part, worldLight);
    }

    /// <summary>Draws the world on a picture of its own, puts that on the target with its effects, and draws the other layers there.</summary>
    private void DrawWorldWithEffects(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuTexture* target,
        ScreenSize targetSize,
        Frame frame,
        in EffectsPose effects,
        in Scene world,
        LightRenderer? worldLight)
    {
        effectsRenderer ??= new EffectsRenderer(device, targetFormat, sampleCount);
        effectsRenderer.Prepare(targetSize);
        DrawWorld(commandBuffer, effectsRenderer.WorldCanvas, targetSize, frame, world, worldLight);

        // The camera and the haze are still in the places where the shaders look for them.
        EffectsPictures pictures = effectsRenderer.DrawPictures(commandBuffer, world, frame, targetSize, HasHaze(frame));

        // Without such layers no edges are left to smooth. Then the canvas for the screen saves the memory and the time for samples.
        DrawPart part = worldPlan.PartAboveEffects;
        Canvas canvas = part.BatchCount > 0 ? worldCanvas : screenCanvas;
        canvas.Prepare(target, targetSize);
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, Color.Black, isLast: part.DepthClearCount == 0);
        effectsRenderer.DrawResult(commandBuffer, renderPass, canvas, effects, pictures);
        DrawWorldPart(commandBuffer, renderPass, canvas, targetSize, frame, world, part, worldLight);
    }

    /// <summary>Draws a part of the world and ends the pass.</summary>
    private void DrawWorldPart(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        ScreenSize targetSize,
        Frame frame,
        in Scene world,
        in DrawPart part,
        LightRenderer? worldLight)
    {
        // These come after the sky and after the effects, because their shaders keep other numbers in the same places.
        PushCamera(commandBuffer, frame.CameraPose, targetSize);
        worldLight?.Push(commandBuffer);
        HazeRenderer? worldHaze = PrepareHaze(commandBuffer, frame);
        BatchDrawer.Draw(
            commandBuffer, renderPass, canvas, world, part, new ColorPainter(worldPipelines, worldLight, worldHaze));
    }

    private void DrawScreen(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        DrawPart part = screenPlan.MainPart;
        screenCanvas.Prepare(target, targetSize);
        PushCamera(commandBuffer, frame.ScreenPose, targetSize);

        // The new pass forgets the depth of the world, so that no mesh hides what is on the screen.
        SdlGpuRenderPass* renderPass = screenCanvas.BeginNextPass(commandBuffer, isLast: part.DepthClearCount == 0);
        Scene screen = new(frame.ScreenDrawList, screenPlan, screenSprites);
        BatchDrawer.Draw(
            commandBuffer, renderPass, screenCanvas, screen, part, new ColorPainter(screenPipelines, Light: null, Haze: null));
    }

    /// <summary>Draws the shadows. Returns null when the frame has no light.</summary>
    private LightRenderer? PrepareLight(SdlGpuCommandBuffer* commandBuffer, Frame frame, in Scene world)
    {
        if (frame.LightPose is not LightPose light)
        {
            return null;
        }

        lightRenderer ??= new LightRenderer(device, targetFormat, sampleCount);
        lightRenderer.Prepare(commandBuffer, light, frame.CameraPose, world);
        return lightRenderer;
    }

    private void DrawSky(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Frame frame, ScreenSize targetSize)
    {
        if (frame.SkyPose is SkyPose sky)
        {
            skyRenderer ??= new SkyRenderer(device, targetFormat, sampleCount);
            skyRenderer.Draw(commandBuffer, renderPass, sky, frame.CameraPose, targetSize.AspectRatio);
        }
    }

    /// <summary>A flat view has no distances, so it has no haze.</summary>
    private static bool HasHaze(Frame frame)
    {
        return frame.HazePose is not null && frame.CameraPose.Eye is not null;
    }

    /// <summary>Gives the haze to the shaders. Returns null when the frame has none, or when a flat view has no distances.</summary>
    private HazeRenderer? PrepareHaze(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.HazePose is not HazePose haze || frame.CameraPose.Eye is not Vector3 eye)
        {
            return null;
        }

        hazeRenderer ??= new HazeRenderer(device, targetFormat, sampleCount);
        HazeRenderer.Push(commandBuffer, haze, eye, frame.SkyPose?.HorizonColor ?? frame.BackgroundColor);
        return hazeRenderer;
    }
}
