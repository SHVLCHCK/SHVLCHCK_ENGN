// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Keeps the world on a picture of its own, and puts it on the player's picture with its light, glow and mood.</summary>
/// <remarks>It exists only from the first frame with effects on, so that other games do not pay for it.</remarks>
internal sealed unsafe class EffectsRenderer : IDisposable
{
    private const uint PictureCount = 4;

    private readonly GraphicsDevice device;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly ResizableTexture world;
    private readonly Texture nothing;
    private readonly LampRenderer lampRenderer;
    private readonly SdlGpuPipeline* pipeline;
    private GlowRenderer? glowRenderer;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public EffectsRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.sampleCount = sampleCount;
        world = new ResizableTexture(
            device, targetFormat, SdlGpuTextureUsages.ColorTarget | SdlGpuTextureUsages.Sampler, SdlGpuSampleCount.One);
        WorldCanvas = new Canvas(device, targetFormat, sampleCount);
        lampRenderer = new LampRenderer(device);

        // One black pixel without color stands for a picture that this frame does not need.
        nothing = device.CreateTexture(new Image(1, 1));
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("WholePicture", "Effects")
        {
            FragmentUniformBufferCount = 1,
            SamplerCount = PictureCount,
            ColorFormat = targetFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
        });
    }

    /// <summary>Where the world is drawn in its own colors.</summary>
    public Canvas WorldCanvas { get; }

    /// <summary>Gets ready for a picture of this size. Do this before the world is drawn.</summary>
    public void Prepare(ScreenSize size)
    {
        world.Resize(size);
        WorldCanvas.Prepare(world.Handle, size);
    }

    /// <summary>
    /// Draws the pictures that the effects need besides the world. Give the camera and the haze to the shaders first, and do this
    /// after the world is drawn.
    /// </summary>
    public EffectsPictures DrawPictures(SdlGpuCommandBuffer* commandBuffer, in Scene scene, Frame frame, ScreenSize size, bool hasHaze)
    {
        EffectsPictures pictures = new(nothing.Handle);

        if (!scene.List.Lamps.IsEmpty)
        {
            pictures.Lamps = lampRenderer.Draw(commandBuffer, scene.List.Lamps, size);
        }

        if (scene.Plan.PartWithGlow.BatchCount > 0)
        {
            glowRenderer ??= new GlowRenderer(device, sampleCount);
            glowRenderer.DrawOwnColors(commandBuffer, scene, size, hasHaze);
            pictures.OwnColors = glowRenderer.OwnColors;
        }

        if (scene.Plan.HasHalo && frame.EffectsPose is EffectsPose { HaloStrength: > 0f } effects)
        {
            float reach = effects.HaloReach / frame.CameraPose.ViewHeight * size.Height;
            pictures.Halos = glowRenderer!.DrawHalos(commandBuffer, size, reach);
        }

        return pictures;
    }

    /// <summary>Puts everything together, behind what will be drawn next.</summary>
    public void DrawResult(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in EffectsPose effects, in EffectsPictures pictures)
    {
        EffectsUniforms uniforms = EffectsUniforms.From(effects);
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(EffectsUniforms));
        SdlGpu.BindPipeline(renderPass, pipeline);

        // The colors must stay on their pixels, but light is soft and has fewer of them.
        SdlGpuSampler* exact = device.GetSampler(TextureFilter.Pixelated);
        SdlGpuSampler* soft = device.GetPictureSampler();
        PicturePass.BindPicture(renderPass, slot: 0, world.Handle, exact);
        PicturePass.BindPicture(renderPass, slot: 1, pictures.OwnColors, exact);
        PicturePass.BindPicture(renderPass, slot: 2, pictures.Lamps, soft);
        PicturePass.BindPicture(renderPass, slot: 3, pictures.Halos, soft);
        PicturePass.DrawWholePicture(renderPass);
    }

    public void Dispose()
    {
        glowRenderer?.Dispose();
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
        nothing.Dispose();
        lampRenderer.Dispose();
        WorldCanvas.Dispose();
        world.Dispose();
    }
}
