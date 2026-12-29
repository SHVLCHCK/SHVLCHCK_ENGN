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

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;
    private readonly Texture white;

    /// <summary>One for each different rings of a frame. Waters that share their rings share the picture too.</summary>
    private readonly List<RingPicture> ringPictures = [];
    private readonly List<WaterRings> ringsOfFrame = [];

    /// <summary>For plain colors and for bright light. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] pipelines = new SdlGpuPipeline*[2];
    private readonly WaterMirror?[] mirrors = new WaterMirror?[2];

    private WaterSurroundings surroundings;
    private WaterMirror? mirror;
    private float mirrorHeight;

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

    /// <summary>Says what the waters of the frame need to know. Do this before the world is drawn.</summary>
    public void UseSurroundings(in WaterSurroundings newSurroundings)
    {
        surroundings = newSurroundings;
    }

    /// <summary>Gives the way to draw water in its colors.</summary>
    public SdlGpuPipeline* GetPipeline(bool isBright)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[isBright ? 1 : 0];

        if (pipeline == null)
        {
            pipeline = PipelineFactory.CreateForMeshes(device, new PipelineSettings("Water", isBright ? "BrightWater" : "Water")
            {
                VertexUniformBufferCount = 2,
                FragmentUniformBufferCount = UniformSlot + 1,
                SamplerCount = DistancesSlot + 1,
                ColorFormat = FindFormat(isBright),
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
        bool hasMirror = mirror is not null && water.IsAtHeight(mirrorHeight);
        WaterUniforms uniforms = WaterUniforms.From(water, surroundings, hasMirror);
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(WaterUniforms));

        SdlGpuSampler* smooth = device.GetPictureSampler();
        PicturePass.BindPicture(renderPass, PictureBehindSlot, canvas.PictureBehind, smooth);
        PicturePass.BindPicture(renderPass, MirrorSlot, hasMirror ? mirror!.Picture : white.Handle, smooth);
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
        DrawCommands.DrawMesh(commandBuffer, renderPass, new MeshInstance(water.Mesh, white) { Position = water.Position });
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

        white.Dispose();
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
