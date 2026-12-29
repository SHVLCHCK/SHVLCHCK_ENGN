// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Keeps the world on a picture of its own, and puts it on the player's picture with its light, glow and mood.</summary>
/// <remarks>
/// It exists only from the first frame that needs it, so that other games do not pay for it. A frame with bright light has another one
/// than a frame without.
/// </remarks>
internal sealed unsafe class EffectsRenderer : IDisposable
{
    private const uint PlainPictureCount = 4;
    private const uint BrightPictureCount = WorldLightBinder.PictureCount + 2;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuTextureFormat worldFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly bool isBright;
    private readonly ResizableTexture world;
    private readonly Texture nothing;
    private readonly LampRenderer lampRenderer;
    private readonly SdlGpuPipeline* pipeline;

    /// <summary>For a canvas that smooths the edges of the layers above the effects, or null before the first one.</summary>
    private SdlGpuPipeline* smoothPipeline;
    private GlowRenderer? glowRenderer;
    private BendRenderer? bendRenderer;
    private AirRenderer? airRenderer;
    private BlurredBackground? blurredBackground;
    private GlareRenderer? glareRenderer;
    private EyeRenderer? eyeRenderer;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public EffectsRenderer(
        GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount, bool isBright)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        this.isBright = isBright;
        worldFormat = isBright ? LampRenderer.LightFormat : targetFormat;
        world = ResizableTexture.CreatePicture(device, worldFormat);
        WorldCanvas = new Canvas(device, worldFormat, sampleCount);
        Glows = new GlowBuffer(device, isBright ? BrightLight.MostBrightness : 1f);
        lampRenderer = new LampRenderer(device);

        // One black pixel without color stands for a picture that this frame does not need.
        nothing = device.CreateTexture(new Image(1, 1));
        pipeline = CreatePipeline(SdlGpuSampleCount.One);
    }

    /// <summary>Where the world is drawn in its own colors.</summary>
    public Canvas WorldCanvas { get; }

    /// <summary>How each sprite shines.</summary>
    public GlowBuffer Glows { get; }

    /// <summary>A picture for a shader that has nothing to read.</summary>
    public SdlGpuTexture* Nothing => nothing.Handle;

    /// <summary>Gets ready for a frame. Do this before the world is drawn.</summary>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, in Scene scene, ScreenSize size)
    {
        world.Resize(size);
        WorldCanvas.Prepare(world.Handle, size);

        // In bright light, how a sprite shines counts for its color too.
        if (isBright || scene.Plan.PartWithGlow.BatchCount > 0)
        {
            Glows.Upload(commandBuffer, scene);
        }
    }

    /// <summary>Gives what bends the picture of the world, or null when nothing does.</summary>
    public BendRenderer? PrepareBends(in Scene scene, in BendSurroundings surroundings)
    {
        if (!scene.List.BendsPicture)
        {
            return null;
        }

        bendRenderer ??= new BendRenderer(device, worldFormat, sampleCount, hasSecondPicture: false);
        bendRenderer.Prepare(surroundings);
        return bendRenderer;
    }

    /// <summary>
    /// Draws the pictures that the effects need besides the world. Give the camera and the haze to the shaders first, and do this
    /// after the world is drawn.
    /// </summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="scene">The world.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="effects">What happens to the colors.</param>
    /// <param name="surroundings">What places that bend the picture need to know.</param>
    public EffectsPictures DrawPictures(
        SdlGpuCommandBuffer* commandBuffer,
        in Scene scene,
        Frame frame,
        in EffectsPose effects,
        in BendSurroundings surroundings)
    {
        ScreenSize size = surroundings.Size;
        EffectsPictures pictures = new(world.Handle, nothing.Handle);

        // In space, the lamps already shine on the things themselves.
        if (!scene.List.Lamps.IsEmpty && frame.CameraPose.Eye is null)
        {
            pictures.Lamps = lampRenderer.Draw(commandBuffer, scene.List.Lamps, size);
        }

        if (scene.Plan.PartWithGlow.BatchCount > 0)
        {
            glowRenderer ??= new GlowRenderer(device, sampleCount, Glows, isBright);
            glowRenderer.DrawOwnColors(commandBuffer, scene, size, frame.HasVisibleHaze, surroundings);
            pictures.OwnColors = glowRenderer.OwnColors;
        }

        if (scene.Plan.HasHalo && effects.HaloStrength > 0f)
        {
            float reach = effects.HaloReach / frame.CameraPose.ViewHeight * size.Height;
            pictures.Halos = glowRenderer!.DrawHalos(commandBuffer, size, reach);
        }

        return pictures;
    }

    /// <summary>Lays the fog and the beams of light of a frame over the pictures of the world and of what shines in it.</summary>
    public void DrawAir(
        SdlGpuCommandBuffer* commandBuffer,
        Frame frame,
        SdlGpuTexture* distances,
        ScreenSize size,
        LightRenderer? light,
        GroundMemoryRenderer? memory,
        in EffectsPictures pictures)
    {
        airRenderer ??= new AirRenderer(device, worldFormat);
        airRenderer.Prepare(commandBuffer, frame, size, distances, light, memory, nothing.Handle);
        airRenderer.LayOver(commandBuffer, pictures.World, distances, isOwnColors: false);

        if (pictures.OwnColors != nothing.Handle)
        {
            airRenderer.LayOver(commandBuffer, pictures.OwnColors, distances, isOwnColors: true);
        }
    }

    /// <summary>Blurs what is far away on the pictures of the world and of what shines in it.</summary>
    public void BlurBackground(
        SdlGpuCommandBuffer* commandBuffer,
        in BackgroundBlurPose blur,
        SdlGpuTexture* distances,
        ScreenSize size,
        ref EffectsPictures pictures)
    {
        blurredBackground ??= new BlurredBackground(device, worldFormat, isBright);
        pictures.World = blurredBackground.Draw(commandBuffer, blur, pictures.World, distances, size, isOwnColors: false);

        if (pictures.OwnColors != nothing.Handle)
        {
            pictures.OwnColors = blurredBackground.Draw(
                commandBuffer, blur, pictures.OwnColors, distances, size, isOwnColors: true);
        }
    }

    /// <summary>Lets the eyes adapt and draws the glare, for the frames that have them.</summary>
    public void DrawBrightPictures(
        SdlGpuCommandBuffer* commandBuffer,
        in EffectsPose effects,
        in BrightLightPose light,
        ScreenSize size,
        ref EffectsPictures pictures)
    {
        EffectsUniforms uniforms = EffectsUniforms.From(effects, light, size);

        if (light.Eyes is EyeAdaptation eyes)
        {
            Push(commandBuffer, uniforms);
            eyeRenderer ??= new EyeRenderer(device);
            pictures.Eyes = eyeRenderer.Draw(commandBuffer, eyes, pictures);
        }

        if (light.GlareStrength > 0f)
        {
            Push(commandBuffer, uniforms);
            glareRenderer ??= new GlareRenderer(device);
            pictures.Glare = glareRenderer.Draw(commandBuffer, pictures, size);
        }
    }

    /// <summary>Puts everything together, behind what will be drawn next.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The first pass on the canvas.</param>
    /// <param name="canvas">Where the result goes.</param>
    /// <param name="uniforms">What happens to the colors.</param>
    /// <param name="pictures">What <see cref="DrawPictures"/> gave.</param>
    public void DrawResult(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        in EffectsUniforms uniforms,
        in EffectsPictures pictures)
    {
        Push(commandBuffer, uniforms);
        SdlGpu.BindPipeline(renderPass, GetPipeline(canvas));
        SdlGpuSampler* soft = device.GetPictureSampler();

        if (isBright)
        {
            WorldLightBinder.Bind(renderPass, device, pictures);
            PicturePass.BindPicture(renderPass, WorldLightBinder.PictureCount, pictures.Halos, soft);
            PicturePass.BindPicture(renderPass, WorldLightBinder.PictureCount + 1, pictures.Glare, soft);
        }
        else
        {
            // The colors must stay on their pixels, but light is soft and has fewer of them.
            SdlGpuSampler* exact = device.GetSampler(TextureFilter.Pixelated);
            PicturePass.BindPicture(renderPass, slot: 0, pictures.World, exact);
            PicturePass.BindPicture(renderPass, slot: 1, pictures.OwnColors, exact);
            PicturePass.BindPicture(renderPass, slot: 2, pictures.Lamps, soft);
            PicturePass.BindPicture(renderPass, slot: 3, pictures.Halos, soft);
        }

        PicturePass.DrawWholePicture(renderPass);
    }

    public void Dispose()
    {
        eyeRenderer?.Dispose();
        glareRenderer?.Dispose();
        blurredBackground?.Dispose();
        airRenderer?.Dispose();
        bendRenderer?.Dispose();
        glowRenderer?.Dispose();
        SdlGpu.ReleasePipeline(device.Handle, smoothPipeline);
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
        nothing.Dispose();
        lampRenderer.Dispose();
        Glows.Dispose();
        WorldCanvas.Dispose();
        world.Dispose();
    }

    private static void Push(SdlGpuCommandBuffer* commandBuffer, EffectsUniforms uniforms)
    {
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(EffectsUniforms));
    }

    private SdlGpuPipeline* GetPipeline(Canvas canvas)
    {
        if (canvas.SampleCount == SdlGpuSampleCount.One)
        {
            return pipeline;
        }

        if (smoothPipeline == null)
        {
            smoothPipeline = CreatePipeline(canvas.SampleCount);
        }

        return smoothPipeline;
    }

    private SdlGpuPipeline* CreatePipeline(SdlGpuSampleCount canvasSampleCount)
    {
        return PipelineFactory.CreateForWholePicture(device, new PipelineSettings("WholePicture", isBright ? "BrightEffects" : "Effects")
        {
            FragmentUniformBufferCount = 1,
            SamplerCount = isBright ? BrightPictureCount : PlainPictureCount,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = canvasSampleCount,
        });
    }
}
