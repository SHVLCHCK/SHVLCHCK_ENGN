// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws what falls from the sky, and lit meshes without a material that are wet or white.</summary>
/// <remarks>It exists only from the first frame with a <see cref="Weather"/>, so that other games do not pay for it.</remarks>
internal sealed unsafe class WeatherRenderer : IDisposable
{
    private const uint SurroundingsSlot = 2;

    /// <summary>The first two belong to the light and the haze.</summary>
    private const uint ViewUniformSlot = 2;

    private const uint FallingUniformSlot = 1;
    private const uint CornersPerDrop = 4;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly RoofMap roofs;

    /// <summary>Stands for the surroundings on a frame without them.</summary>
    private readonly SdlGpuTexture* noSurroundings;

    /// <summary>For plain colors and for bright light. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] fallingPipelines = new SdlGpuPipeline*[2];

    /// <summary>For solid and for see-through meshes, each in plain colors and in bright light, without and with marks.</summary>
    private readonly SdlGpuPipeline*[] meshPipelines = new SdlGpuPipeline*[8];
    private readonly WaterMirror?[] mirrors = new WaterMirror?[2];

    private WeatherPose weather;
    private WeatheredViewUniforms view;
    private SdlGpuTexture* surroundings;

    /// <summary>The picture of the mirrored world on this frame, or null when it has none.</summary>
    private WaterMirror? mirror;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public WeatherRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        roofs = new RoofMap(device);
        noSurroundings = SurroundingsMemory.CreateCube(device, size: 1, copyCount: 1);
        surroundings = noSurroundings;
    }

    /// <summary>Whether things are wet or white, so that they need other shaders.</summary>
    public bool ChangesSurfaces => weather.ChangesSurfaces;

    /// <summary>How white the world is.</summary>
    public float Cover => weather.Cover;

    /// <summary>What the shaders know about the weather, for the view that is drawn now.</summary>
    public WeatherUniforms Uniforms => view.Weather;

    /// <summary>Gets ready for a frame and looks for roofs. Do this after the shadows and before the world is drawn.</summary>
    public void Prepare(SdlGpuCommandBuffer* commandBuffer, in WeatherPose newWeather, Frame frame, in Scene scene, ScreenSize size)
    {
        weather = newWeather;
        mirror = null;
        roofs.Prepare(commandBuffer, weather, frame, scene, size);
    }

    /// <summary>Gets ready for a frame without a weather, on which ground without a material still shows marks.</summary>
    public void PrepareWithoutWeather()
    {
        weather = default;
        mirror = null;
    }

    /// <summary>Gives the mirror for the puddles of the frame. The world is drawn there next.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="pictureSize">The size of the whole picture.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public WaterMirror PrepareMirror(SdlGpuCommandBuffer* commandBuffer, ScreenSize pictureSize, bool isBright)
    {
        mirror = mirrors[isBright ? 1 : 0] ??= new WaterMirror(device, FindFormat(isBright), sampleCount);
        mirror.Prepare(commandBuffer, pictureSize, share: 0.5f);
        return mirror;
    }

    /// <summary>Says how the world is seen next. Do this before each view is drawn.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="newView">How it is seen.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="memory">The picture of what is around, or null for only the sky.</param>
    /// <param name="isOfPlayer">Whether this is what the player sees, to which the mirror belongs.</param>
    public void UseView(Frame frame, in WorldView newView, ScreenSize size, SurroundingsMemory? memory, bool isOfPlayer)
    {
        view.View = MaterialViewUniforms.From(frame, newView, size, memory);
        view.Weather = WeatherUniforms.From(weather, roofs.Pose, frame.DrawList.Waters, isOfPlayer && mirror is not null, size);
        surroundings = memory is { IsReady: true } ? memory.Finished : noSurroundings;
    }

    /// <summary>Gives the way to draw what falls.</summary>
    public SdlGpuPipeline* GetFallingPipeline(bool isBright)
    {
        ref SdlGpuPipeline* pipeline = ref fallingPipelines[isBright ? 1 : 0];

        if (pipeline == null)
        {
            pipeline = PipelineFactory.CreateForFalling(device, new PipelineSettings("Falling", isBright ? "BrightFalling" : "Falling")
            {
                VertexUniformBufferCount = LightRenderer.LampsForCornersSlot + 1,
                VertexSamplerCount = 1,
                FragmentUniformBufferCount = HazeRenderer.UniformBufferCount,
                ColorFormat = FindFormat(isBright),
                DepthFormat = Canvas.DepthFormat,
                SampleCount = sampleCount,
                IsSeeThrough = true,
            });
        }

        return pipeline;
    }

    /// <summary>Gives the way to draw a lit mesh without a material that is wet or white or shows marks.</summary>
    public SdlGpuPipeline* GetMeshPipeline(bool isSolid, bool isBright, bool isMarked)
    {
        ref SdlGpuPipeline* pipeline = ref meshPipelines[(isSolid ? 0 : 2) + (isBright ? 1 : 0) + (isMarked ? 4 : 0)];

        if (pipeline == null)
        {
            string fragmentShader = isMarked ? "MarkedMesh" : "WeatheredMesh";
            pipeline = PipelineFactory.CreateForMeshes(
                device, new PipelineSettings("BrightMesh", isBright ? "Bright" + fragmentShader : fragmentShader)
                {
                    VertexUniformBufferCount = 2,
                    FragmentUniformBufferCount = ViewUniformSlot + 1,
                    SamplerCount = isMarked ? WeatherSlots.Marks + 1 : WeatherSlots.Count,
                    ColorFormat = FindFormat(isBright),
                    DepthFormat = Canvas.DepthFormat,
                    SampleCount = sampleCount,
                    IsSeeThrough = !isSolid,
                    HidesBacks = true,
                });
        }

        return pipeline;
    }

    /// <summary>Draws everything that falls. Its pipeline is chosen already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="light">The light on the drops, or null for none.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public void DrawFalling(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, LightRenderer? light, bool isBright)
    {
        FallingUniforms uniforms = FallingUniforms.From(weather, view.Weather, view.View, light is not null, isBright);
        SdlGpu.PushVertexUniformData(commandBuffer, FallingUniformSlot, &uniforms, (uint)sizeof(FallingUniforms));

        if (light is null)
        {
            LightRenderer.PushNothingForCorners(commandBuffer);
        }
        else
        {
            light.PushForCorners(commandBuffer);
        }

        SdlGpuTextureSamplerBinding binding = roofs.Binding;
        SdlGpu.BindVertexSamplers(renderPass, firstSlot: 0, in binding, bindingCount: 1);
        SdlGpu.DrawPrimitives(renderPass, CornersPerDrop, (uint)weather.Count, firstVertex: 0, firstInstance: 0);
    }

    /// <summary>Draws a lit mesh without a material. Its pipeline is chosen already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="mesh">The mesh.</param>
    /// <param name="memory">What remembers its marks, or null when it shows none.</param>
    public void DrawMesh(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in MeshInstance mesh, GroundMemoryRenderer? memory)
    {
        PushView(commandBuffer, mesh, memory);
        memory?.BindDents(renderPass, WeatherSlots.Marks);
        DrawCommands.BindTexture(renderPass, mesh.Texture);
        PicturePass.BindPicture(renderPass, SurroundingsSlot, surroundings, device.GetSampler(TextureFilter.Smooth, hasSmallerCopies: true));
        BindRoofsAndMirror(renderPass);
        DrawCommands.DrawMesh(commandBuffer, renderPass, mesh);
    }

    /// <summary>Gives the shaders of meshes the weather, how the world is seen, and where the marks are.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="mesh">The mesh that is drawn next.</param>
    /// <param name="memory">What remembers its marks, or null when it shows none.</param>
    public void PushView(SdlGpuCommandBuffer* commandBuffer, in MeshInstance mesh, GroundMemoryRenderer? memory)
    {
        if (memory is null)
        {
            WeatheredViewUniforms pushed = view;
            SdlGpu.PushFragmentUniformData(commandBuffer, ViewUniformSlot, &pushed, (uint)sizeof(WeatheredViewUniforms));
            return;
        }

        MarkedWeatheredViewUniforms marked = new() { View = view, Memory = memory.Uniforms.For(mesh) };
        SdlGpu.PushFragmentUniformData(commandBuffer, ViewUniformSlot, &marked, (uint)sizeof(MarkedWeatheredViewUniforms));
    }

    /// <summary>Lets the shaders of meshes read where the roofs are and what puddles mirror.</summary>
    public void BindRoofsAndMirror(SdlGpuRenderPass* renderPass)
    {
        BindRoofs(renderPass, WeatherSlots.Roofs);
        SdlGpuTexture* mirrored = mirror is null ? device.White.Handle : mirror.Picture;
        PicturePass.BindPicture(renderPass, WeatherSlots.Mirror, mirrored, device.GetPictureSampler());
    }

    /// <summary>Lets a fragment shader read where the roofs are.</summary>
    public void BindRoofs(SdlGpuRenderPass* renderPass, uint slot)
    {
        SdlGpuTextureSamplerBinding binding = roofs.Binding;
        SdlGpu.BindFragmentSamplers(renderPass, slot, in binding, bindingCount: 1);
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in fallingPipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        foreach (SdlGpuPipeline* pipeline in meshPipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        foreach (WaterMirror? existing in mirrors)
        {
            existing?.Dispose();
        }

        SdlGpu.ReleaseTexture(device.Handle, noSurroundings);
        roofs.Dispose();
    }

    private SdlGpuTextureFormat FindFormat(bool isBright)
    {
        return isBright ? LampRenderer.LightFormat : targetFormat;
    }
}

/// <summary>Where the shaders of wet or white meshes look for their pictures. Those before belong to every material.</summary>
internal static class WeatherSlots
{
    public const uint Roofs = 3;
    public const uint Mirror = 4;
    public const uint Count = 5;

    /// <summary>Only ground that shows marks has this one.</summary>
    public const uint Marks = 5;
}
