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
    private readonly SpriteBuffer worldSprites;
    private readonly SpriteBuffer screenSprites;
    private readonly Canvas worldCanvas;

    /// <summary>The same one as for the world, unless that one smooths its edges.</summary>
    private readonly Canvas screenCanvas;

    private readonly DrawPlan worldPlan = new();
    private readonly DrawPlan screenPlan = new();
    private LightRenderer? lightRenderer;
    private SkyRenderer? skyRenderer;
    private HazeRenderer? hazeRenderer;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world. Four make the edges of shapes smooth.</param>
    public SceneRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        worldSprites = new SpriteBuffer(device);
        screenSprites = new SpriteBuffer(device);
        worldCanvas = new Canvas(device, targetFormat, sampleCount);

        // Texts and menus are flat pictures without edges to smooth. They are drawn after the samples of the world are mixed, so
        // they look exactly the same with and without smoothing, and see-through ones cover the finished picture.
        screenCanvas = sampleCount == SdlGpuSampleCount.One
            ? worldCanvas
            : new Canvas(device, targetFormat, SdlGpuSampleCount.One);
    }

    /// <summary>Adds the commands that draw the frame. The caller submits them.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        worldPlan.Build(frame.DrawList, frame.CameraPose);
        screenPlan.Build(frame.ScreenDrawList, frame.ScreenPose);
        worldCanvas.Prepare(target, targetSize);
        worldSprites.Upload(commandBuffer, frame.DrawList, worldPlan.SpriteOrder, frame.CameraPose.Grid);
        screenSprites.Upload(commandBuffer, frame.ScreenDrawList, screenPlan.SpriteOrder, grid: null);

        Scene world = new(frame.DrawList, worldPlan, worldSprites);
        LightRenderer? worldLight = PrepareLight(commandBuffer, frame, world);
        SdlGpuRenderPass* worldPass = worldCanvas.BeginFirstPass(
            commandBuffer, frame.BackgroundColor, isLast: worldPlan.DepthClearCount == 0);
        DrawSky(commandBuffer, worldPass, frame, targetSize);

        // These come after the sky, because its shaders keep other numbers in the same places.
        PushCamera(commandBuffer, frame.CameraPose, targetSize);
        worldLight?.Push(commandBuffer);
        HazeRenderer? worldHaze = PrepareHaze(commandBuffer, frame);
        DrawBatches(commandBuffer, worldPass, worldCanvas, world, worldLight, worldHaze);

        if (!screenPlan.Batches.IsEmpty)
        {
            screenCanvas.Prepare(target, targetSize);
            PushCamera(commandBuffer, frame.ScreenPose, targetSize);

            // The new pass forgets the depth of the world, so that no mesh hides what is on the screen.
            SdlGpuRenderPass* screenPass = screenCanvas.BeginNextPass(
                commandBuffer, isLast: screenPlan.DepthClearCount == 0);
            Scene screen = new(frame.ScreenDrawList, screenPlan, screenSprites);
            DrawBatches(commandBuffer, screenPass, screenCanvas, screen, light: null, haze: null);
        }
    }

    public void Dispose()
    {
        lightRenderer?.Dispose();
        skyRenderer?.Dispose();
        hazeRenderer?.Dispose();

        if (screenCanvas != worldCanvas)
        {
            screenCanvas.Dispose();
        }

        worldCanvas.Dispose();
        screenSprites.Dispose();
        worldSprites.Dispose();
    }

    private static void PushCamera(SdlGpuCommandBuffer* commandBuffer, in CameraPose pose, ScreenSize targetSize)
    {
        DrawCommands.PushScene(commandBuffer, SceneUniforms.ForCamera(pose, targetSize.AspectRatio));
    }

    /// <summary>Draws the shadows. Returns null when the frame has no light.</summary>
    private LightRenderer? PrepareLight(SdlGpuCommandBuffer* commandBuffer, Frame frame, in Scene world)
    {
        if (frame.LightPose is not LightPose light)
        {
            return null;
        }

        lightRenderer ??= new LightRenderer(device, targetFormat, worldCanvas.SampleCount);
        lightRenderer.Prepare(commandBuffer, light, frame.CameraPose, world);
        return lightRenderer;
    }

    private void DrawSky(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Frame frame, ScreenSize targetSize)
    {
        if (frame.SkyPose is SkyPose sky)
        {
            skyRenderer ??= new SkyRenderer(device, targetFormat, worldCanvas.SampleCount);
            skyRenderer.Draw(commandBuffer, renderPass, sky, frame.CameraPose, targetSize.AspectRatio);
        }
    }

    /// <summary>Gives the haze to the shaders. Returns null when the frame has none, or when a flat view has no distances.</summary>
    private HazeRenderer? PrepareHaze(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.HazePose is not HazePose haze || frame.CameraPose.Eye is not Vector3 eye)
        {
            return null;
        }

        hazeRenderer ??= new HazeRenderer(device, targetFormat, worldCanvas.SampleCount);
        HazeRenderer.Push(commandBuffer, haze, eye, frame.SkyPose?.HorizonColor ?? frame.BackgroundColor);
        return hazeRenderer;
    }

    /// <summary>Draws the world or the screen. It ends the pass, and all others that it needs.</summary>
    private static void DrawBatches(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        in Scene scene,
        LightRenderer? light,
        HazeRenderer? haze)
    {
        SdlGpuPipeline* boundPipeline = null;
        int depthClearsLeft = scene.Plan.DepthClearCount;
        light?.BindShadowMap(renderPass);

        foreach (DrawBatch batch in scene.Plan.Batches)
        {
            if (batch.ClearsDepth)
            {
                SdlGpu.EndRenderPass(renderPass);
                depthClearsLeft--;
                renderPass = canvas.BeginNextPass(commandBuffer, isLast: depthClearsLeft == 0);
                boundPipeline = null;
                light?.BindShadowMap(renderPass);
            }

            SdlGpuPipeline* pipeline = GetPipeline(batch, scene.List, canvas.Pipelines, light, haze);

            if (pipeline != boundPipeline)
            {
                SdlGpu.BindPipeline(renderPass, pipeline);
                boundPipeline = pipeline;
            }

            if (batch.Kind == DrawKind.Sprite)
            {
                DrawCommands.DrawSprites(renderPass, batch, scene);
            }
            else
            {
                MeshInstance mesh = scene.List.Meshes[batch.First];
                DrawCommands.BindTexture(renderPass, mesh.Texture);
                DrawCommands.DrawMesh(commandBuffer, renderPass, mesh);
            }
        }

        SdlGpu.EndRenderPass(renderPass);
    }

    private static SdlGpuPipeline* GetPipeline(
        in DrawBatch batch, DrawList list, ScenePipelines plainPipelines, LightRenderer? light, HazeRenderer? haze)
    {
        if (batch.Kind == DrawKind.Sprite)
        {
            return (haze?.Pipelines ?? plainPipelines).Sprites;
        }

        MeshInstance mesh = list.Meshes[batch.First];
        bool isSolid = batch.Kind == DrawKind.SolidMesh;
        HazeRenderer? meshHaze = mesh.HasHaze ? haze : null;

        if (light is not null && mesh.IsLit)
        {
            LitPipelines litPipelines = meshHaze?.LitPipelines ?? light.Pipelines;
            return isSolid ? litPipelines.SolidMeshes : litPipelines.SeeThroughMeshes;
        }

        ScenePipelines pipelines = meshHaze?.Pipelines ?? plainPipelines;
        return isSolid ? pipelines.SolidMeshes : pipelines.SeeThroughMeshes;
    }
}
