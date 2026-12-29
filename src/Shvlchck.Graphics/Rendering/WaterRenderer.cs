// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws the surface of water from the picture behind it and the picture in its mirror.</summary>
/// <remarks>It exists only from the first frame with water, so that other games do not pay for it.</remarks>
internal sealed unsafe class WaterRenderer : IDisposable
{
    /// <summary>The shaders share the second place with everything that shows shadows.</summary>
    private const uint PictureBehindSlot = 0;
    private const uint ShadowMapSlot = 1;
    private const uint MirrorSlot = 2;
    private const uint RingsSlot = 3;
    private const uint DistancesSlot = 4;

    /// <summary>The first two belong to the light and the haze.</summary>
    private const uint UniformSlot = 2;
    private const uint MovingUniformSlot = 3;

    /// <summary>For the vertex shader of a sea. The first two say how to place everything.</summary>
    private const uint MovingVertexSlot = 2;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly Texture white;

    /// <summary>One for each different rings of a frame. Waters that share their rings share the picture too.</summary>
    private readonly List<RingPicture> ringPictures = [];
    private readonly List<WaterRings> ringsOfFrame = [];

    /// <summary>For each kind of water, one for plain colors and one for bright light. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[Enum.GetValues<WaterKind>().Length * 2];

    /// <summary>Two for a sea that only hides what is behind it, on the pictures of plain and of bright light.</summary>
    private readonly SdlGpuPipeline*[] hidingPipelines = new SdlGpuPipeline*[2];
    private readonly WaterMirror?[] mirrors = new WaterMirror?[2];

    private WaterSurroundings surroundings;

    /// <summary>The mesh of every sea, from the first frame that has one.</summary>
    private Mesh? seaNet;
    private WaterMirror? mirror;
    private float mirrorHeight;
    private SkyMap? skyMap;

    /// <summary>The painted sky of the frame, or null when all its waters have a mirror or the sky has plain colors.</summary>
    private SdlGpuTexture* skyPicture;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public WaterRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = device.CreateTexture(pixel);
    }

    /// <summary>A texture for a pass in which water only hides what is behind it.</summary>
    public Texture White => white;

    /// <summary>Copies the rings of a frame to the graphics card. Do this before drawing starts.</summary>
    public void Upload(SdlGpuCommandBuffer* commandBuffer, DrawList list)
    {
        ringsOfFrame.Clear();
        mirror = null;

        foreach (ref readonly WaterInstance water in list.Waters)
        {
            if (water.Waves is not null)
            {
                seaNet ??= device.CreateMesh(SeaNet.Create());
            }

            if (water.Rings is not WaterRings rings || ringsOfFrame.Contains(rings))
            {
                continue;
            }

            ringsOfFrame.Add(rings);

            if (ringPictures.Count < ringsOfFrame.Count)
            {
                ringPictures.Add(new RingPicture(device));
            }

            ringPictures[ringsOfFrame.Count - 1].Upload(commandBuffer, rings, water.Blend);
        }
    }

    /// <summary>Gives the mirror of the frame. The world is drawn there next.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="water">The water whose mirror it is.</param>
    /// <param name="pictureSize">The size of the whole picture.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public WaterMirror PrepareMirror(SdlGpuCommandBuffer* commandBuffer, in WaterInstance water, ScreenSize pictureSize, bool isBright)
    {
        mirror = mirrors[isBright ? 1 : 0] ??= new WaterMirror(device, FindFormat(isBright), sampleCount);
        mirror.Prepare(commandBuffer, pictureSize, water.Look.MirrorSize);
        mirrorHeight = water.Area.Height;
        return mirror;
    }

    /// <summary>Draws a painted sky for the waters that mirror nothing else. Do this after <see cref="PrepareMirror"/> and before the world.</summary>
    public void PrepareSky(SdlGpuCommandBuffer* commandBuffer, in SkyPose? sky, DrawList list)
    {
        skyPicture = null;

        if (sky is not SkyPose { Painting: PaintedSkyUniforms painting } painted)
        {
            return;
        }

        foreach (ref readonly WaterInstance water in list.Waters)
        {
            if (!HasMirror(water))
            {
                skyMap ??= new SkyMap(device);
                skyPicture = skyMap.Draw(commandBuffer, painted, painting);
                return;
            }
        }
    }

    /// <summary>Says what the waters of the frame need to know. Do this before the world is drawn.</summary>
    public void UseSurroundings(in WaterSurroundings newSurroundings)
    {
        surroundings = newSurroundings;
    }

    /// <summary>Gives the way to draw a kind of water in its colors.</summary>
    public SdlGpuPipeline* GetPipeline(WaterKind kind, bool isBright)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[((int)kind * 2) + (isBright ? 1 : 0)];

        if (pipeline == null)
        {
            (string vertexShader, string fragmentShader) = kind switch
            {
                WaterKind.Patterned => ("Water", "PatternedWater"),
                WaterKind.River => ("River", "River"),
                WaterKind.Sea => ("Sea", "Sea"),
                _ => ("Water", "Water"),
            };
            pipeline = PipelineFactory.CreateForMeshes(device, new PipelineSettings(vertexShader, isBright ? "Bright" + fragmentShader : fragmentShader)
            {
                VertexUniformBufferCount = kind == WaterKind.Sea ? MovingVertexSlot + 1 : 2,
                FragmentUniformBufferCount = (kind == WaterKind.Still ? UniformSlot : MovingUniformSlot) + 1,
                SamplerCount = DistancesSlot + 1,
                ColorFormat = FindFormat(isBright),
                DepthFormat = Canvas.DepthFormat,
                SampleCount = sampleCount,
            });
        }

        return pipeline;
    }

    /// <summary>Gives the way to draw a sea on the pictures of what shines, where it only hides what is behind it.</summary>
    public SdlGpuPipeline* GetPipelineThatHides(bool isBright)
    {
        ref SdlGpuPipeline* pipeline = ref hidingPipelines[isBright ? 1 : 0];

        if (pipeline == null)
        {
            pipeline = PipelineFactory.CreateForMeshes(device, new PipelineSettings("Sea", "DarkSea")
            {
                VertexUniformBufferCount = MovingVertexSlot + 1,
                ColorFormat = FindFormat(isBright),
                HasSecondPicture = true,
                DepthFormat = Canvas.DepthFormat,
                SampleCount = sampleCount,
            });
        }

        return pipeline;
    }

    /// <summary>Draws one water. Its pipeline is chosen already, and the canvas must have the picture behind.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="canvas">What has the picture behind.</param>
    /// <param name="list">The things of the frame.</param>
    /// <param name="index">The place of the water in the list.</param>
    /// <param name="hasShadowMap">Whether the graphics card has a shadow map already.</param>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, Canvas canvas, DrawList list, int index, bool hasShadowMap)
    {
        ref readonly WaterInstance water = ref list.Waters[index];
        bool hasMirror = HasMirror(water);
        WaterUniforms uniforms = WaterUniforms.From(water, surroundings, hasMirror, hasSkyMap: skyPicture != null);

        if (list.Weather is WeatherPose { Rain: > 0f } weather)
        {
            uniforms.Rain = weather.Rain;
            uniforms.RainSeconds = weather.Seconds;
        }

        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(WaterUniforms));

        if (water.Kind != WaterKind.Still)
        {
            MovingWaterUniforms moving = MovingWaterUniforms.From(water, surroundings.Camera.Eye!.Value);
            SdlGpu.PushFragmentUniformData(commandBuffer, MovingUniformSlot, &moving, (uint)sizeof(MovingWaterUniforms));
        }

        SdlGpuSampler* smooth = device.GetPictureSampler();
        PicturePass.BindPicture(renderPass, PictureBehindSlot, canvas.PictureBehind, smooth);
        SdlGpuTexture* withoutMirror = skyPicture == null ? white.Handle : skyPicture;
        PicturePass.BindPicture(renderPass, MirrorSlot, hasMirror ? mirror!.Picture : withoutMirror, smooth);
        PicturePass.BindPicture(renderPass, RingsSlot, FindRings(water.Rings), smooth);
        PicturePass.BindPicture(renderPass, DistancesSlot, surroundings.Distances, device.GetSampler(TextureFilter.Pixelated));

        // Direct3D 12 wants something in every slot, also when the shader does not read it.
        if (!hasShadowMap)
        {
            PicturePass.BindPicture(renderPass, ShadowMapSlot, white.Handle, smooth);
        }

        DrawShape(commandBuffer, renderPass, water);
    }

    /// <summary>Draws only the shape of a water, for a pass in which it hides what is behind it.</summary>
    public void DrawShape(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in WaterInstance water)
    {
        if (water.Waves is not null)
        {
            MovingWaterUniforms moving = MovingWaterUniforms.From(water, surroundings.Camera.Eye!.Value);
            SdlGpu.PushVertexUniformData(commandBuffer, MovingVertexSlot, &moving, (uint)sizeof(MovingWaterUniforms));
            DrawCommands.DrawTriangles(renderPass, seaNet!, copies: 1);
            return;
        }

        DrawCommands.DrawMesh(commandBuffer, renderPass, new MeshInstance(water.Mesh!, white) { Position = water.Position });
    }

    public void Dispose()
    {
        foreach (RingPicture picture in ringPictures)
        {
            picture.Dispose();
        }

        foreach (WaterMirror? existing in mirrors)
        {
            existing?.Dispose();
        }

        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        foreach (SdlGpuPipeline* pipeline in hidingPipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        skyMap?.Dispose();
        seaNet?.Dispose();
        white.Dispose();
    }

    private bool HasMirror(in WaterInstance water)
    {
        return mirror is not null && water.IsAtHeight(mirrorHeight);
    }

    private SdlGpuTexture* FindRings(WaterRings? rings)
    {
        return rings is null ? white.Handle : ringPictures[ringsOfFrame.IndexOf(rings)].Handle;
    }

    private SdlGpuTextureFormat FindFormat(bool isBright)
    {
        return isBright ? LampRenderer.LightFormat : targetFormat;
    }
}
