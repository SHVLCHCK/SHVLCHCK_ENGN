// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The ways in which the graphics card draws a world whose light can be brighter than white.</summary>
/// <remarks>There is only one of each kind. Its shaders always have a haze and glow, which are 0 on a frame without them.</remarks>
internal sealed unsafe class BrightPipelines : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly PipelineSettings litMeshes;
    private readonly PipelineSettings litSprites;
    private SdlGpuPipeline* litSpritePipeline;
    private BrightLitMeshes? meshesWithLamps;

    /// <param name="device">The device to draw with.</param>
    /// <param name="sampleCount">How many samples the picture keeps for each pixel.</param>
    public BrightPipelines(GraphicsDevice device, SdlGpuSampleCount sampleCount)
    {
        this.device = device;

        PipelineSettings sprites = new("HazyGlowingSprite", "BrightSprite")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = HazeRenderer.UniformBufferCount,
            SamplerCount = 1,
            ColorFormat = LampRenderer.LightFormat,
            DepthFormat = Canvas.DepthFormat,
            SampleCount = sampleCount,
            IsSeeThrough = true,
        };
        Sprites = PipelineFactory.CreateForGlowingSprites(device, sprites);

        PipelineSettings meshes = sprites with
        {
            VertexShader = "BrightMesh",
            FragmentShader = "BrightMesh",
            VertexUniformBufferCount = 2,
            IsSeeThrough = false,
            HidesBacks = true,
        };
        SolidMeshes = PipelineFactory.CreateForMeshes(device, meshes);
        SeeThroughMeshes = PipelineFactory.CreateForMeshes(device, meshes with { IsSeeThrough = true });

        litMeshes = meshes with { FragmentShader = "BrightLitMesh", SamplerCount = 2 };
        litSprites = sprites with { VertexShader = "LitSprite", FragmentShader = "BrightLitSprite", SamplerCount = 2 };
        MeshesWithoutLamps = new BrightLitMeshes(device, litMeshes);
    }

    public SdlGpuPipeline* Sprites { get; }

    public SdlGpuPipeline* SolidMeshes { get; }

    public SdlGpuPipeline* SeeThroughMeshes { get; }

    public BrightLitMeshes MeshesWithoutLamps { get; }

    /// <summary>Like the next one, it exists only from the first frame that needs it.</summary>
    public BrightLitMeshes MeshesWithLamps =>
        meshesWithLamps ??= new BrightLitMeshes(device, litMeshes with { FragmentShader = "BrightLampLitMesh" });

    /// <summary>For sprites that take the light of the world.</summary>
    public SdlGpuPipeline* LitSprites
    {
        get
        {
            if (litSpritePipeline == null)
            {
                litSpritePipeline = PipelineFactory.CreateForGlowingSprites(device, litSprites);
            }

            return litSpritePipeline;
        }
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, Sprites);
        SdlGpu.ReleasePipeline(device.Handle, SolidMeshes);
        SdlGpu.ReleasePipeline(device.Handle, SeeThroughMeshes);
        SdlGpu.ReleasePipeline(device.Handle, litSpritePipeline);
        MeshesWithoutLamps.Dispose();
        meshesWithLamps?.Dispose();
    }
}

/// <summary>The two ways to draw meshes that take the light of the world, when it can be brighter than white.</summary>
internal sealed unsafe class BrightLitMeshes(GraphicsDevice device, PipelineSettings settings) : IDisposable
{
    public SdlGpuPipeline* Solid { get; } = PipelineFactory.CreateForMeshes(device, settings);

    public SdlGpuPipeline* SeeThrough { get; } = PipelineFactory.CreateForMeshes(device, settings with { IsSeeThrough = true });

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, Solid);
        SdlGpu.ReleasePipeline(device.Handle, SeeThrough);
    }
}
