// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the meshes that have a <see cref="Material"/>.</summary>
/// <remarks>It exists only from the first frame with a material, so that other games do not pay for it.</remarks>
internal sealed unsafe class MaterialRenderer : IDisposable
{
    private const uint ShadowMapSlot = 1;
    private const uint SurroundingsSlot = 2;
    private const uint PictureBehindSlot = 3;
    private const uint DistancesSlot = 4;

    /// <summary>Where the marks in the ground are in a dry world. In a wet or white one, they come after what belongs to the weather.</summary>
    private const uint MarksSlot = 3;

    /// <summary>The first two belong to the light and the haze.</summary>
    private const uint ViewUniformSlot = 2;
    private const uint UniformSlot = 3;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;

    /// <summary>Stands for the surroundings on a frame without them.</summary>
    private readonly SdlGpuTexture* noSurroundings;

    /// <summary>One for each <see cref="MaterialLook"/>, in plain colors and in bright light, dry and in a weather, without and with marks. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[Enum.GetValues<MaterialLook>().Length * 8];

    private MaterialViewUniforms view;
    private SdlGpuTexture* surroundings;
    private SdlGpuTexture* distances;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public MaterialRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        noSurroundings = SurroundingsMemory.CreateCube(device, size: 1, copyCount: 1);
        surroundings = noSurroundings;
    }

    /// <summary>Says how the world is seen next. Do this before each view is drawn.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="newView">How it is seen.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="memory">The picture of what is around, or null for only the sky.</param>
    public void UseView(Frame frame, in WorldView newView, ScreenSize size, SurroundingsMemory? memory)
    {
        view = MaterialViewUniforms.From(frame, newView, size, memory);
        surroundings = memory is { IsReady: true } ? memory.Finished : noSurroundings;
    }

    /// <summary>Gives the distances of the solid things, which glass needs to find what is behind it.</summary>
    public void UseDistances(SdlGpuTexture* newDistances)
    {
        distances = newDistances;
    }

    /// <summary>Says how to draw a mesh with a material in its colors.</summary>
    public static MaterialLook FindLook(DrawKind kind)
    {
        return kind switch
        {
            DrawKind.Glass => MaterialLook.Glass,
            DrawKind.SeeThroughMesh => MaterialLook.Faint,
            _ => MaterialLook.Solid,
        };
    }

    /// <summary>Gives the way to draw a mesh with a material.</summary>
    /// <param name="look">How to draw it.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    /// <param name="isWeathered">Whether the world is wet or white. Glass stays as it is.</param>
    /// <param name="isMarked">Whether it is ground that shows marks. Glass never does.</param>
    public SdlGpuPipeline* GetPipeline(MaterialLook look, bool isBright, bool isWeathered, bool isMarked)
    {
        isWeathered &= look != MaterialLook.Glass;
        isMarked &= look != MaterialLook.Glass;
        ref SdlGpuPipeline* pipeline = ref pipelines[((int)look * 8) + (isBright ? 1 : 0) + (isWeathered ? 2 : 0) + (isMarked ? 4 : 0)];

        if (pipeline == null)
        {
            pipeline = PipelineFactory.CreateForMeshes(device, CreateSettings(look, isBright, isWeathered, isMarked));
        }

        return pipeline;
    }

    /// <summary>Draws one mesh. Its pipeline is chosen already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="canvas">What has the picture behind glass.</param>
    /// <param name="list">The things of the frame.</param>
    /// <param name="index">The place of the mesh in the list.</param>
    /// <param name="hasShadowMap">Whether the graphics card has a shadow map already.</param>
    /// <param name="weather">What makes the world wet or white, or null when nothing does.</param>
    /// <param name="memory">What remembers the marks of the mesh, or null when it shows none.</param>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        Canvas canvas,
        DrawList list,
        int index,
        bool hasShadowMap,
        WeatherRenderer? weather,
        GroundMemoryRenderer? memory)
    {
        ref readonly MeshInstance mesh = ref list.Meshes[index];
        MaterialUniforms uniforms = list.Materials[index];

        // Water and guises keep other numbers in the same places.
        PushView(commandBuffer, mesh, uniforms.IsGlass ? null : memory);
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(MaterialUniforms));

        SdlGpuSampler* smooth = device.GetPictureSampler();
        DrawCommands.BindTexture(renderPass, mesh.Texture);
        PicturePass.BindPicture(renderPass, SurroundingsSlot, surroundings, device.GetSampler(TextureFilter.Smooth, hasSmallerCopies: true));

        // Direct3D 12 wants something in every slot, also when the shader does not read it.
        if (!hasShadowMap)
        {
            PicturePass.BindPicture(renderPass, ShadowMapSlot, device.White.Handle, smooth);
        }

        if (weather is not null && !uniforms.IsGlass)
        {
            weather.PushView(commandBuffer, mesh, memory);
            weather.BindRoofsAndMirror(renderPass);
        }

        if (memory is not null && !uniforms.IsGlass)
        {
            memory.BindDents(renderPass, weather is null ? MarksSlot : WeatherSlots.Marks);
        }

        if (uniforms.IsGlass)
        {
            PicturePass.BindPicture(renderPass, PictureBehindSlot, canvas.PictureBehind, smooth);
            PicturePass.BindPicture(renderPass, DistancesSlot, distances, device.GetSampler(TextureFilter.Pixelated));
        }

        DrawCommands.DrawMesh(commandBuffer, renderPass, mesh);
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        SdlGpu.ReleaseTexture(device.Handle, noSurroundings);
    }

    private void PushView(SdlGpuCommandBuffer* commandBuffer, in MeshInstance mesh, GroundMemoryRenderer? memory)
    {
        MarkedViewUniforms uniforms = new() { View = view, Memory = memory?.Uniforms.For(mesh) ?? default };

        // Without marks, the shader knows only the first part.
        int length = memory is null ? sizeof(MaterialViewUniforms) : sizeof(MarkedViewUniforms);
        SdlGpu.PushFragmentUniformData(commandBuffer, ViewUniformSlot, &uniforms, (uint)length);
    }

    private static string FindFragmentShader(MaterialLook look, bool isWeathered, bool isMarked)
    {
        return (look, isWeathered, isMarked) switch
        {
            (MaterialLook.Glass, _, _) => "Glass",
            (MaterialLook.Glow or MaterialLook.FaintGlow, _, _) => "GlowingMaterial",
            (_, true, true) => "MarkedWeatheredMaterial",
            (_, true, false) => "WeatheredMaterial",
            (_, false, true) => "MarkedMaterial",
            _ => "Material",
        };
    }

    private static uint CountSamplers(MaterialLook look, bool isWeathered, bool isMarked)
    {
        if (look == MaterialLook.Glass)
        {
            return DistancesSlot + 1;
        }

        uint first = isWeathered ? WeatherSlots.Count : SurroundingsSlot + 1;
        return isMarked ? first + 1 : first;
    }

    private PipelineSettings CreateSettings(MaterialLook look, bool isBright, bool isWeathered, bool isMarked)
    {
        bool isGlow = look is MaterialLook.Glow or MaterialLook.FaintGlow;
        string fragmentShader = FindFragmentShader(look, isWeathered, isMarked);

        return new PipelineSettings("BrightMesh", isBright ? "Bright" + fragmentShader : fragmentShader)
        {
            VertexUniformBufferCount = 2,
            FragmentUniformBufferCount = UniformSlot + 1,
            SamplerCount = CountSamplers(look, isWeathered, isMarked),
            ColorFormat = isBright ? LampRenderer.LightFormat : targetFormat,
            HasSecondPicture = isGlow,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = look is MaterialLook.Faint or MaterialLook.FaintGlow,
            HidesBacks = true,
        };
    }
}

/// <summary>The ways to draw a mesh with a material.</summary>
internal enum MaterialLook
{
    Solid,

    /// <summary>One that fades, because its tint, texture or mesh is see-through.</summary>
    Faint,

    /// <summary>One that shows the bent picture behind it.</summary>
    Glass,

    /// <summary>Only what it gives off by itself, in a picture with bright light.</summary>
    Glow,
    FaintGlow,
}
