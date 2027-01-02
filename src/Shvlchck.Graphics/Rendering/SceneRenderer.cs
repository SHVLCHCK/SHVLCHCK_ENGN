// 270102_code
// 270102_documentation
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
    private readonly WorldRenderer worldRenderer;

    /// <summary>The same ones as for the world, unless that one smooths its edges.</summary>
    private readonly Canvas screenCanvas;
    private readonly ScenePipelines screenPipelines;

    private readonly DrawPlan worldPlan = new();
    private readonly DrawPlan screenPlan = new();
    private EffectsRenderer? effectsRenderer;
    private EffectsRenderer? brightEffectsRenderer;
    private DistanceRenderer? distanceRenderer;
    private PaintingRenderer? paintingRenderer;
    private SilhouetteRenderer? silhouetteRenderer;
    private PatternRenderer? patternRenderer;
    private GuiseRenderer? guiseRenderer;
    private WaterRenderer? waterRenderer;
    private MaterialRenderer? materialRenderer;
    private FoliageRenderer? foliageRenderer;
    private WeatherRenderer? weatherRenderer;
    private FlatRenderer? flatRenderer;
    private LivingPictureRenderer? livingPictureRenderer;
    private DeepPictureRenderer? deepPictureRenderer;
    private FreeSpriteRenderer? freeSpriteRenderer;
    private FreeSpriteRenderer? screenFreeSpriteRenderer;
    private ReliefRenderer? reliefRenderer;
    private ReliefRenderer? screenReliefRenderer;
    private GroundMemoryRenderer? memoryRenderer;
    private SurroundingsRenderer? surroundingsRenderer;

    /// <summary>What things mirror on the frame that is being drawn, or null for only the sky.</summary>
    private SurroundingsMemory? surroundings;
    private PictureLooksRenderer? looksRenderer;
    private ChangeRenderer? changeRenderer;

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
        worldRenderer = new WorldRenderer(device, targetFormat, sampleCount);

        // Texts and menus are flat pictures without edges to smooth. They are drawn after the samples of the world are mixed, so
        // they look exactly the same with and without smoothing, and see-through ones cover the finished picture.
        bool isScreenLikeWorld = sampleCount == SdlGpuSampleCount.One;
        screenCanvas = isScreenLikeWorld ? worldCanvas : new Canvas(device, targetFormat, SdlGpuSampleCount.One);
        screenPipelines = isScreenLikeWorld
            ? worldRenderer.PlainPipelines
            : new ScenePipelines(device, targetFormat, SdlGpuSampleCount.One, hasHaze: false);
    }

    /// <summary>Adds the commands that draw the frame. The caller submits them.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        if (frame.VisibleChange is not ChangePose change)
        {
            DrawWithLooks(commandBuffer, target, targetSize, frame);
            return;
        }

        changeRenderer ??= new ChangeRenderer(device, targetFormat);
        DrawWithLooks(commandBuffer, changeRenderer.Prepare(targetSize), targetSize, frame);
        changeRenderer.Draw(commandBuffer, target, targetSize, change);
    }

    public void Dispose()
    {
        changeRenderer?.Dispose();
        looksRenderer?.Dispose();
        surroundingsRenderer?.Dispose();
        screenReliefRenderer?.Dispose();
        reliefRenderer?.Dispose();
        screenFreeSpriteRenderer?.Dispose();
        freeSpriteRenderer?.Dispose();
        deepPictureRenderer?.Dispose();
        livingPictureRenderer?.Dispose();
        flatRenderer?.Dispose();
        memoryRenderer?.Dispose();
        weatherRenderer?.Dispose();
        foliageRenderer?.Dispose();
        materialRenderer?.Dispose();
        waterRenderer?.Dispose();
        guiseRenderer?.Dispose();
        patternRenderer?.Dispose();
        silhouetteRenderer?.Dispose();
        paintingRenderer?.Dispose();
        distanceRenderer?.Dispose();
        brightEffectsRenderer?.Dispose();
        effectsRenderer?.Dispose();

        if (screenCanvas != worldCanvas)
        {
            screenPipelines.Dispose();
            screenCanvas.Dispose();
        }

        worldRenderer.Dispose();
        worldCanvas.Dispose();
        screenSprites.Dispose();
        worldSprites.Dispose();
    }

    /// <summary>Draws the frame, and changes how the whole picture looks when the game wants that.</summary>
    private void DrawWithLooks(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        if (frame.VisibleLooks is not PictureLooksPose looks)
        {
            DrawPlainWorld(commandBuffer, target, targetSize, frame);
            DrawScreen(commandBuffer, target, targetSize, frame);
            return;
        }

        looksRenderer ??= new PictureLooksRenderer(device, targetFormat);
        SdlGpuTexture* plain = looksRenderer.Prepare(targetSize);
        DrawPlainWorld(commandBuffer, plain, targetSize, frame);

        if (looks.CoversScreen)
        {
            DrawScreen(commandBuffer, plain, targetSize, frame);
            looksRenderer.Draw(commandBuffer, target, looks);
        }
        else
        {
            looksRenderer.Draw(commandBuffer, target, looks);
            DrawScreen(commandBuffer, target, targetSize, frame);
        }
    }

    /// <summary>Draws everything but texts and menus, and gets those ready.</summary>
    private void DrawPlainWorld(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        EffectsPose? effects = FindEffects(frame);
        worldPlan.Build(frame.DrawList, frame.CameraPose, effects?.LastLayer, ChooseGlowSearch(frame));
        screenPlan.Build(frame.ScreenDrawList, frame.ScreenPose);
        worldSprites.Upload(commandBuffer, frame.DrawList, worldPlan.SpriteOrder, frame.CameraPose.Grid);
        screenSprites.Upload(commandBuffer, frame.ScreenDrawList, screenPlan.SpriteOrder, grid: null);

        Scene world = new(
            frame.DrawList,
            worldPlan,
            worldSprites,
            PreparePaintings(commandBuffer, frame),
            PrepareSilhouettes(frame),
            PreparePatterns(commandBuffer, frame),
            PrepareGuises(frame, targetSize),
            PrepareWater(commandBuffer, frame),
            PrepareMaterials(frame),
            PrepareFoliage(commandBuffer, frame),
            FindWeather(frame),
            PrepareMemory(commandBuffer, frame),
            PrepareFlatThings(commandBuffer, frame, targetSize),
            PrepareLivingPictures(frame, targetSize),
            PrepareDeepPictures(frame),
            PrepareFreeSprites(commandBuffer, frame),
            PrepareReliefs(commandBuffer, frame));
        PrepareFreeScreenSprites(commandBuffer, frame);
        PrepareScreenReliefs(commandBuffer, frame);
        world.Foliage?.UseMemory(world.Memory);
        LightRenderer? light = worldRenderer.PrepareLight(commandBuffer, frame, targetSize, world);
        PrepareWeather(commandBuffer, frame, world, targetSize);
        TakeSurroundings(commandBuffer, frame, world, light);

        if (effects is EffectsPose usedEffects)
        {
            DrawWorldWithEffects(commandBuffer, target, targetSize, frame, usedEffects, world, light);
        }
        else
        {
            DrawDistances(commandBuffer, targetSize, frame, world);
            UseViewOfPlayer(frame, world, targetSize);
            worldCanvas.Prepare(target, targetSize);
            worldRenderer.Draw(commandBuffer, worldCanvas, targetSize, frame, world, light, bends: null);
        }
    }

    /// <summary>Gives the effects of the frame. Some things need the world on a picture of its own even when a game has set none.</summary>
    private static EffectsPose? FindEffects(Frame frame)
    {
        bool needsOwnPicture = frame.BrightLightPose is not null || frame.VisibleBlur is not null || frame.HasVisibleAir || frame.DrawList.BendsPicture
            || !frame.DrawList.Waters.IsEmpty || frame.DrawList.HasGlass || FindMirrorOfPuddles(frame) is not null;
        return frame.EffectsPose ?? (needsOwnPicture ? EffectsPose.Neutral : null);
    }

    /// <summary>Gives what draws paintings, or null when there are none on this frame.</summary>
    private PaintingRenderer? PreparePaintings(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.DrawList.Paintings.IsEmpty)
        {
            return null;
        }

        paintingRenderer ??= new PaintingRenderer(device, targetFormat, sampleCount);
        paintingRenderer.Upload(commandBuffer, frame.DrawList, worldPlan);
        return paintingRenderer;
    }

    /// <summary>Gives what draws the shapes of things in one color, or null when there are none on this frame.</summary>
    private SilhouetteRenderer? PrepareSilhouettes(Frame frame)
    {
        if (frame.DrawList.Silhouettes.IsEmpty)
        {
            return null;
        }

        silhouetteRenderer ??= new SilhouetteRenderer(device, targetFormat, sampleCount);
        silhouetteRenderer.Prepare(frame.CameraPose, frame.LightPose);
        return silhouetteRenderer;
    }

    /// <summary>Gives what draws mixed patterns, or null when there are none on this frame.</summary>
    private PatternRenderer? PreparePatterns(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.DrawList.Patterns.IsEmpty)
        {
            return null;
        }

        patternRenderer ??= new PatternRenderer(device, targetFormat, sampleCount);
        patternRenderer.Upload(commandBuffer, frame.DrawList, worldPlan);
        return patternRenderer;
    }

    /// <summary>Gives what draws things in a guise, or null when there are none on this frame.</summary>
    private GuiseRenderer? PrepareGuises(Frame frame, ScreenSize size)
    {
        if (frame.DrawList.Guises.IsEmpty)
        {
            return null;
        }

        guiseRenderer ??= new GuiseRenderer(device, targetFormat, sampleCount);
        bool hasHaze = frame.HazePose is not null && frame.CameraPose.Eye is not null;
        guiseRenderer.Prepare(new GuiseSurroundings(frame.CameraPose, size.Height, frame.LightPose is not null, hasHaze));
        return guiseRenderer;
    }

    /// <summary>Gives what draws water, or null when there is none on this frame.</summary>
    private WaterRenderer? PrepareWater(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.DrawList.Waters.IsEmpty)
        {
            return null;
        }

        waterRenderer ??= new WaterRenderer(device, targetFormat, sampleCount);
        waterRenderer.Upload(commandBuffer, frame.DrawList);
        return waterRenderer;
    }

    /// <summary>Gives what draws meshes with a material, or null when there are none on this frame.</summary>
    private MaterialRenderer? PrepareMaterials(Frame frame)
    {
        return frame.DrawList.Materials.IsEmpty ? null : materialRenderer ??= new MaterialRenderer(device, targetFormat, sampleCount);
    }

    /// <summary>Gives what draws copied meshes, grass and flags, or null when there are none on this frame.</summary>
    private FoliageRenderer? PrepareFoliage(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (!frame.DrawList.HasFoliage)
        {
            return null;
        }

        foliageRenderer ??= new FoliageRenderer(device, targetFormat, sampleCount);
        FoliageRenderer.Upload(commandBuffer, frame.DrawList.Foliage!);
        foliageRenderer.UseSnow(frame.IsInSpace ? frame.DrawList.Weather?.Cover ?? 0f : 0f);
        return foliageRenderer;
    }

    /// <summary>Gives what draws the weather, or null when there is none on this frame. A flat view has no distances, so nothing can fall in it.</summary>
    /// <remarks>It also draws ground without a material that shows marks, because the snow on it has the same shaders.</remarks>
    private WeatherRenderer? FindWeather(Frame frame)
    {
        bool hasMarks = frame.DrawList.Memory is not null && frame.DrawList.HasGroundWithMarks;
        return frame.IsInSpace && (hasMarks || frame.DrawList.Weather is not null)
            ? weatherRenderer ??= new WeatherRenderer(device, targetFormat, sampleCount)
            : null;
    }

    /// <summary>Gives what shows the memory of the ground, or null when there is none on this frame. A flat view shows none of it.</summary>
    private GroundMemoryRenderer? PrepareMemory(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.DrawList.Memory is not GroundMemory memory || !frame.IsInSpace)
        {
            return null;
        }

        memoryRenderer ??= new GroundMemoryRenderer(device);
        memoryRenderer.Prepare(commandBuffer, memory);
        return memoryRenderer;
    }

    /// <summary>Gives what draws the things that only a flat view shows, or null when there are none on this frame.</summary>
    private FlatRenderer? PrepareFlatThings(SdlGpuCommandBuffer* commandBuffer, Frame frame, ScreenSize size)
    {
        if (!frame.DrawList.HasFlatThings)
        {
            return null;
        }

        flatRenderer ??= new FlatRenderer(device, targetFormat, sampleCount);
        flatRenderer.Prepare(commandBuffer, frame.DrawList.Flat!, frame.CameraPose, size);
        return flatRenderer;
    }

    /// <summary>Gives what draws pictures that move a little by themselves, or null when there are none on this frame.</summary>
    private LivingPictureRenderer? PrepareLivingPictures(Frame frame, ScreenSize size)
    {
        if (frame.DrawList.LivingPictures.IsEmpty)
        {
            return null;
        }

        livingPictureRenderer ??= new LivingPictureRenderer(device, targetFormat, sampleCount);
        livingPictureRenderer.Prepare(frame.CameraPose, size.Height);
        return livingPictureRenderer;
    }

    /// <summary>Gives what draws paintings with depth, or null when there are none on this frame.</summary>
    private DeepPictureRenderer? PrepareDeepPictures(Frame frame)
    {
        return frame.DrawList.DeepPictures.IsEmpty ? null : deepPictureRenderer ??= new DeepPictureRenderer(device, targetFormat, sampleCount);
    }

    /// <summary>Gives what draws sprites that are turned in any direction or have sharp edges, or null when there are none in the world.</summary>
    private FreeSpriteRenderer? PrepareFreeSprites(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.DrawList.FreeSprites.IsEmpty)
        {
            return null;
        }

        freeSpriteRenderer ??= new FreeSpriteRenderer(device, targetFormat, sampleCount);
        freeSpriteRenderer.Upload(commandBuffer, frame.DrawList, worldPlan);
        return freeSpriteRenderer;
    }

    /// <summary>Gets the same ready for what covers the world, such as sharp texts on the screen.</summary>
    private void PrepareFreeScreenSprites(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (!frame.ScreenDrawList.FreeSprites.IsEmpty)
        {
            screenFreeSpriteRenderer ??= new FreeSpriteRenderer(device, targetFormat, SdlGpuSampleCount.One);
            screenFreeSpriteRenderer.Upload(commandBuffer, frame.ScreenDrawList, screenPlan);
        }
    }

    /// <summary>Gives what draws things with a raised edge, or null when there are none on this frame.</summary>
    private ReliefRenderer? PrepareReliefs(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (frame.DrawList.Reliefs.IsEmpty)
        {
            return null;
        }

        reliefRenderer ??= new ReliefRenderer(device, targetFormat, sampleCount);
        reliefRenderer.Upload(commandBuffer, frame.DrawList, worldPlan, frame.CameraPose);
        return reliefRenderer;
    }

    /// <summary>Gets the same ready for what covers the world, such as the frame of a menu.</summary>
    private void PrepareScreenReliefs(SdlGpuCommandBuffer* commandBuffer, Frame frame)
    {
        if (!frame.ScreenDrawList.Reliefs.IsEmpty)
        {
            screenReliefRenderer ??= new ReliefRenderer(device, targetFormat, SdlGpuSampleCount.One);
            screenReliefRenderer.Upload(commandBuffer, frame.ScreenDrawList, screenPlan, frame.ScreenPose);
        }
    }

    private static void PrepareWeather(SdlGpuCommandBuffer* commandBuffer, Frame frame, in Scene world, ScreenSize size)
    {
        if (frame.DrawList.Weather is WeatherPose weather)
        {
            world.Weather?.Prepare(commandBuffer, weather, frame, world, size);
        }
        else
        {
            world.Weather?.PrepareWithoutWeather();
        }
    }

    /// <summary>Gives the area whose puddles mirror the world, or null when nobody can see that now.</summary>
    private static PuddleArea? FindMirrorOfPuddles(Frame frame)
    {
        return frame.CameraPose.Eye is Vector3 eye && frame.DrawList.Weather is WeatherPose { Wetness: > 0f, MirrorArea: PuddleArea area }
            && eye.Y > area.Height ? area : null;
    }

    /// <summary>Takes a picture of what is around the place that the game named, if that has to be done now.</summary>
    private void TakeSurroundings(SdlGpuCommandBuffer* commandBuffer, Frame frame, in Scene world, LightRenderer? light)
    {
        surroundings = null;

        // Without a material or something wet, nothing mirrors it. It is taken as soon as there is one.
        if (frame.Surroundings is Surroundings wanted && (world.Materials is not null || world.Weather is { ChangesSurfaces: true }))
        {
            surroundingsRenderer ??= new SurroundingsRenderer(device, worldRenderer, sampleCount);
            surroundings = surroundingsRenderer.Take(commandBuffer, wanted, frame, world, light);
        }
    }

    private void UseViewOfPlayer(Frame frame, in Scene world, ScreenSize size)
    {
        world.Materials?.UseView(frame, WorldView.Through(frame.CameraPose, size.AspectRatio), size, surroundings);
        world.Foliage?.UseView(frame.CameraPose.GetWorldToClip(size.AspectRatio), frame.CameraPose.Eye, size);
        world.Weather?.UseView(frame, WorldView.Through(frame.CameraPose, size.AspectRatio), size, surroundings, isOfPlayer: true);
    }

    private static GlowSearch ChooseGlowSearch(Frame frame)
    {
        if (frame.BrightLightPose is not null)
        {
            return GlowSearch.SpritesAndMeshes;
        }

        return frame.EffectsPose is null ? GlowSearch.None : GlowSearch.Sprites;
    }

    /// <summary>Draws the world on a picture of its own, puts that on the target with its effects, and draws the other layers there.</summary>
    private void DrawWorldWithEffects(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuTexture* target,
        ScreenSize targetSize,
        Frame frame,
        in EffectsPose effects,
        in Scene world,
        LightRenderer? light)
    {
        EffectsRenderer renderer = GetEffectsRenderer(frame);
        renderer.Prepare(commandBuffer, world, targetSize);
        DrawMirror(commandBuffer, renderer, targetSize, frame, world, light);
        world.Water?.PrepareSky(commandBuffer, frame.SkyPose, frame.DrawList);
        SdlGpuTexture* distances = DrawDistances(commandBuffer, targetSize, frame, world);
        world.Water?.UseSurroundings(new WaterSurroundings(frame, targetSize, distances));
        world.Materials?.UseDistances(distances);
        UseViewOfPlayer(frame, world, targetSize);
        BendSurroundings bendSurroundings = new(
            frame.CameraPose, targetSize, distances == null ? renderer.Nothing : distances, hasDistances: distances != null);

        DrawWorld(commandBuffer, renderer, frame, world, light, bendSurroundings);

        // The camera and the haze are still in the places where the shaders look for them.
        EffectsPictures pictures = renderer.DrawPictures(commandBuffer, world, frame, effects, bendSurroundings);

        if (frame.HasVisibleAir)
        {
            renderer.DrawAir(commandBuffer, frame, distances, targetSize, light, world.Memory, pictures);
        }

        if (frame.VisibleBlur is BackgroundBlurPose blur)
        {
            renderer.BlurBackground(commandBuffer, blur, distances, targetSize, ref pictures);
        }

        EffectsUniforms uniforms = EffectsUniforms.From(effects);

        if (frame.BrightLightPose is BrightLightPose bright)
        {
            uniforms = EffectsUniforms.From(effects, bright, targetSize);
            renderer.DrawBrightPictures(commandBuffer, effects, bright, targetSize, ref pictures);
        }

        uniforms.HasSoftLight = light?.HasLamps == true ? 1f : 0f;

        // Without layers above the effects no edges are left to smooth. Then the canvas for the screen saves the memory and the time for
        // samples.
        Canvas canvas = worldPlan.PartAboveEffects.BatchCount > 0 ? worldCanvas : screenCanvas;
        canvas.Prepare(target, targetSize);
        SdlGpuRenderPass* renderPass = canvas.BeginFirstPass(
            commandBuffer, Color.Black, worldRenderer.FindPassEndAboveEffects(frame, world, light));
        renderer.DrawResult(commandBuffer, renderPass, canvas, uniforms, pictures);
        worldRenderer.DrawAboveEffects(commandBuffer, renderPass, canvas, targetSize, frame, world, light);
    }

    /// <summary>Draws the world once more as water or puddles mirror it. A frame without them needs nothing.</summary>
    private void DrawMirror(
        SdlGpuCommandBuffer* commandBuffer, EffectsRenderer renderer, ScreenSize size, Frame frame, in Scene world, LightRenderer? light)
    {
        CameraPose camera = frame.CameraPose;

        int? waterIndex = WaterFinder.FindMirror(world.List.Waters, camera, size.AspectRatio);
        float? height = waterIndex is int index ? world.List.Waters[index].Area.Height : FindMirrorOfPuddles(frame)?.Height;

        if (height is null || WorldView.InMirror(camera, size.AspectRatio, height.Value) is not WorldView view)
        {
            return;
        }

        // There is only one mirror, and water needs it more than puddles.
        WaterMirror mirror = waterIndex is int found
            ? world.Water!.PrepareMirror(commandBuffer, world.List.Waters[found], size, frame.HasBrightLight)
            : world.Weather!.PrepareMirror(commandBuffer, size, frame.HasBrightLight);

        // DrawDistances gives them the right ones for the player's view after this.
        world.Paintings?.UseDistances(mirror.EmptyDistances);
        world.Patterns?.UseDistances(mirror.EmptyDistances);
        world.Materials?.UseView(frame, view, mirror.Size, surroundings);
        world.Foliage?.UseView(view.Scene.WorldToClip, view.Eye, mirror.Size);
        world.Weather?.UseView(frame, view, mirror.Size, surroundings, isOfPlayer: false);
        worldRenderer.DrawInMirror(commandBuffer, mirror.Canvas, view, frame, world, renderer.Glows, light);
    }

    /// <summary>Draws how far away solid things are. Returns null when nothing on the frame needs that.</summary>
    private SdlGpuTexture* DrawDistances(
        SdlGpuCommandBuffer* commandBuffer, ScreenSize size, Frame frame, in Scene world)
    {
        // In a flat view, the draw layers say what is behind something that bends the picture.
        bool hasBendsInSpace = frame.CameraPose.Eye is not null && world.List.BendsPicture;

        if (frame.VisibleBlur is null && !frame.HasVisibleAir && !hasBendsInSpace && !world.List.HasSoftPaintings && world.List.Waters.IsEmpty
            && !world.List.HasGlass)
        {
            return null;
        }

        distanceRenderer ??= new DistanceRenderer(device);
        WorldRenderer.PushCamera(commandBuffer, frame.CameraPose, size);
        world.Foliage?.UseView(frame.CameraPose.GetWorldToClip(size.AspectRatio), frame.CameraPose.Eye, size);
        SdlGpuTexture* distances = distanceRenderer.Draw(commandBuffer, world, frame.CameraPose, size);
        world.Paintings?.UseDistances(distances);
        world.Patterns?.UseDistances(distances);
        return distances;
    }

    private void DrawWorld(
        SdlGpuCommandBuffer* commandBuffer,
        EffectsRenderer renderer,
        Frame frame,
        in Scene world,
        LightRenderer? light,
        in BendSurroundings surroundings)
    {
        BendRenderer? bends = renderer.PrepareBends(world, surroundings);

        if (frame.BrightLightPose is null)
        {
            worldRenderer.Draw(commandBuffer, renderer.WorldCanvas, surroundings.Size, frame, world, light, bends);
        }
        else
        {
            worldRenderer.DrawBright(
                commandBuffer, renderer.WorldCanvas, surroundings.Size, frame, world, renderer.Glows, light, bends);
        }
    }

    private EffectsRenderer GetEffectsRenderer(Frame frame)
    {
        return frame.BrightLightPose is null
            ? effectsRenderer ??= new EffectsRenderer(device, targetFormat, sampleCount, isBright: false)
            : brightEffectsRenderer ??= new EffectsRenderer(device, targetFormat, sampleCount, isBright: true);
    }

    private void DrawScreen(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize targetSize, Frame frame)
    {
        if (screenPlan.Batches.IsEmpty)
        {
            return;
        }

        DrawPart part = screenPlan.MainPart;
        ColorPainter painter = new(screenPipelines, Light: null, Haze: null, Bends: null);
        screenCanvas.Prepare(target, targetSize);
        WorldRenderer.PushCamera(commandBuffer, frame.ScreenPose, targetSize);

        // The new pass forgets the depth of the world, so that no mesh hides what is on the screen.
        SdlGpuRenderPass* renderPass = screenCanvas.BeginNextPass(
            commandBuffer, BatchDrawer.FindFirstPassEnd(screenPlan, part, painter));
        Scene screen = new(frame.ScreenDrawList, screenPlan, screenSprites, Paintings: null, Silhouettes: null, Patterns: null, Guises: null, Water: null, Materials: null, Foliage: null, Weather: null, Memory: null, Flat: null, LivingPictures: null, DeepPictures: null, FreeSprites: screenFreeSpriteRenderer, Reliefs: screenReliefRenderer);
        BatchDrawer.Draw(commandBuffer, renderPass, screenCanvas, screen, part, painter);
    }
}
