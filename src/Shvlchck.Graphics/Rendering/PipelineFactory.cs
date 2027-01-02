// 270102_code
// 270102_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Prepares the graphics card for one way of drawing. Release a pipeline when nothing draws with it anymore.</summary>
internal static unsafe class PipelineFactory
{
    /// <summary>Where a pipeline for glowing sprites expects how each one shines.</summary>
    public const uint GlowBufferSlot = 1;

    /// <summary>Where a pipeline for copied meshes expects the places of the copies.</summary>
    public const uint CopyBufferSlot = 1;

    private static readonly SdlGpuVertexAttribute[] SpriteAttributes =
    [
        Attribute<SpriteInstance>(0, nameof(SpriteInstance.Center), SdlGpuVertexElementFormat.Float3),
        Attribute<SpriteInstance>(1, nameof(SpriteInstance.Rotation), SdlGpuVertexElementFormat.Float1),
        Attribute<SpriteInstance>(2, nameof(SpriteInstance.Size), SdlGpuVertexElementFormat.Float2),
        Attribute<SpriteInstance>(3, nameof(SpriteInstance.TextureArea), SdlGpuVertexElementFormat.Float4),
        Attribute<SpriteInstance>(4, nameof(SpriteInstance.Tint), SdlGpuVertexElementFormat.NormalizedByte4),
        Attribute<SpriteInstance>(5, nameof(SpriteInstance.Facing), SdlGpuVertexElementFormat.UnsignedInteger1),
        Attribute<SpriteInstance>(6, nameof(SpriteInstance.Part), SdlGpuVertexElementFormat.Half4),
    ];

    private static readonly SdlGpuVertexAttribute[] MeshAttributes =
    [
        Attribute<GpuMeshVertex>(0, nameof(GpuMeshVertex.Position), SdlGpuVertexElementFormat.Float3),
        Attribute<GpuMeshVertex>(1, nameof(GpuMeshVertex.TextureCoordinates), SdlGpuVertexElementFormat.Float2),
        Attribute<GpuMeshVertex>(2, nameof(GpuMeshVertex.Color), SdlGpuVertexElementFormat.NormalizedByte4),
        Attribute<GpuMeshVertex>(3, nameof(GpuMeshVertex.Normal), SdlGpuVertexElementFormat.Float3),
    ];

    /// <summary>Makes a pipeline for a buffer of <see cref="SpriteInstance"/>.</summary>
    public static SdlGpuPipeline* CreateForSprites(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(
            device,
            settings,
            SdlGpuPrimitiveType.TriangleStrip,
            [DescribeInstances<SpriteInstance>(slot: 0)],
            SpriteAttributes);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="GpuMeshVertex"/>.</summary>
    public static SdlGpuPipeline* CreateForMeshes(GraphicsDevice device, in PipelineSettings settings)
    {
        // A shader does not have to read all of the attributes.
        return Create(device, settings, SdlGpuPrimitiveType.TriangleList, [DescribeMeshVertices()], MeshAttributes);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="GpuMeshVertex"/> and one of <see cref="GpuMeshCopy"/>.</summary>
    public static SdlGpuPipeline* CreateForCopiedMeshes(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            .. MeshAttributes,
            Attribute<GpuMeshCopy>(4, nameof(GpuMeshCopy.Position), SdlGpuVertexElementFormat.Float3, CopyBufferSlot),
            Attribute<GpuMeshCopy>(5, nameof(GpuMeshCopy.Rotation), SdlGpuVertexElementFormat.Float4, CopyBufferSlot),
            Attribute<GpuMeshCopy>(6, nameof(GpuMeshCopy.Scale), SdlGpuVertexElementFormat.Float3, CopyBufferSlot),
            Attribute<GpuMeshCopy>(7, nameof(GpuMeshCopy.Tint), SdlGpuVertexElementFormat.NormalizedByte4, CopyBufferSlot),
        ];

        return Create(
            device,
            settings,
            SdlGpuPrimitiveType.TriangleList,
            [DescribeMeshVertices(), DescribeInstances<GpuMeshCopy>(slot: CopyBufferSlot)],
            attributes);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="GrassBlade"/>. The shader makes the corners of each blade.</summary>
    public static SdlGpuPipeline* CreateForGrass(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<GrassBlade>(0, nameof(GrassBlade.Position), SdlGpuVertexElementFormat.Float3),
            Attribute<GrassBlade>(1, nameof(GrassBlade.Chances), SdlGpuVertexElementFormat.NormalizedByte4),
            Attribute<GrassBlade>(2, nameof(GrassBlade.GroundAndOrder), SdlGpuVertexElementFormat.NormalizedByte4),
        ];

        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<GrassBlade>(slot: 0)], attributes);
    }

    /// <summary>Makes a pipeline for the cloth of a flag. The shader makes its triangles.</summary>
    public static SdlGpuPipeline* CreateForFlags(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(device, settings, SdlGpuPrimitiveType.TriangleList, [], []);
    }

    /// <summary>Makes a pipeline for what falls from the sky. The shader makes the four corners of each drop.</summary>
    public static SdlGpuPipeline* CreateForFalling(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [], []);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="SpriteInstance"/> and one of <see cref="Glow"/>.</summary>
    public static SdlGpuPipeline* CreateForGlowingSprites(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexBufferDescription> buffers =
        [
            DescribeInstances<SpriteInstance>(slot: 0),
            DescribeInstances<Glow>(slot: GlowBufferSlot),
        ];

        // The shader reads both numbers of a glow at once.
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            .. SpriteAttributes,
            new SdlGpuVertexAttribute
            {
                Location = (uint)SpriteAttributes.Length,
                BufferSlot = GlowBufferSlot,
                Format = SdlGpuVertexElementFormat.Float2,
            },
        ];

        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, buffers, attributes);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="LampInstance"/>.</summary>
    public static SdlGpuPipeline* CreateForLamps(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<LampInstance>(0, nameof(LampInstance.Center), SdlGpuVertexElementFormat.Float3),
            Attribute<LampInstance>(1, nameof(LampInstance.Reach), SdlGpuVertexElementFormat.Float2),
            Attribute<LampInstance>(2, nameof(LampInstance.Light), SdlGpuVertexElementFormat.Float3),
        ];

        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<LampInstance>(slot: 0)], attributes);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="PaintingInstance"/>.</summary>
    public static SdlGpuPipeline* CreateForPaintings(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<PaintingInstance>(0, nameof(PaintingInstance.BottomLeft), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(1, nameof(PaintingInstance.BottomRight), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(2, nameof(PaintingInstance.TopLeft), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(3, nameof(PaintingInstance.TopRight), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(4, nameof(PaintingInstance.Area), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(5, nameof(PaintingInstance.Blocks), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(6, nameof(PaintingInstance.BlockStart), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(7, nameof(PaintingInstance.Look), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(8, nameof(PaintingInstance.Shine), SdlGpuVertexElementFormat.Float4),
            Attribute<PaintingInstance>(9, nameof(PaintingInstance.Color), SdlGpuVertexElementFormat.NormalizedByte4),
            Attribute<PaintingInstance>(10, nameof(PaintingInstance.GlowColor), SdlGpuVertexElementFormat.NormalizedByte4),
            Attribute<PaintingInstance>(11, nameof(PaintingInstance.HotColor), SdlGpuVertexElementFormat.NormalizedByte4),
            Attribute<PaintingInstance>(12, nameof(PaintingInstance.Turned), SdlGpuVertexElementFormat.Float1),
        ];

        return Create(
            device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<PaintingInstance>(slot: 0)], attributes);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="PatternInstance"/>.</summary>
    public static SdlGpuPipeline* CreateForPatterns(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<PatternInstance>(0, nameof(PatternInstance.BottomLeft), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(1, nameof(PatternInstance.BottomRight), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(2, nameof(PatternInstance.TopLeft), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(3, nameof(PatternInstance.TopRight), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(4, nameof(PatternInstance.Area), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(5, nameof(PatternInstance.ToPattern), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(6, nameof(PatternInstance.Blocks), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(7, nameof(PatternInstance.Repeats), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(8, nameof(PatternInstance.Motion), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(9, nameof(PatternInstance.Shape), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(10, nameof(PatternInstance.Shine), SdlGpuVertexElementFormat.Float4),
            Attribute<PatternInstance>(11, nameof(PatternInstance.Surroundings), SdlGpuVertexElementFormat.Float4),

            // The three colors and what completes them. The shader takes them apart, because there is room for only 16 of these lines.
            Attribute<PatternInstance>(12, nameof(PatternInstance.Color), SdlGpuVertexElementFormat.UnsignedInteger4),
            Attribute<PatternInstance>(13, nameof(PatternInstance.FirstHits), SdlGpuVertexElementFormat.UnsignedInteger4),
            Attribute<PatternInstance>(14, nameof(PatternInstance.LastHits), SdlGpuVertexElementFormat.UnsignedInteger4),
        ];

        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<PatternInstance>(slot: 0)], attributes);
    }

    /// <summary>Makes a pipeline for places that bend the picture. Solid things in front hide them, but they hide nothing.</summary>
    /// <remarks>Free sprites are sprites that are turned in any direction or have sharp edges.</remarks>
    public static SdlGpuPipeline* CreateForFreeSprites(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<FreeSpriteInstance>(0, nameof(FreeSpriteInstance.Center), SdlGpuVertexElementFormat.Float3),
            Attribute<FreeSpriteInstance>(1, nameof(FreeSpriteInstance.Right), SdlGpuVertexElementFormat.Float3),
            Attribute<FreeSpriteInstance>(2, nameof(FreeSpriteInstance.Up), SdlGpuVertexElementFormat.Float3),
            Attribute<FreeSpriteInstance>(3, nameof(FreeSpriteInstance.TextureArea), SdlGpuVertexElementFormat.Float4),
            Attribute<FreeSpriteInstance>(4, nameof(FreeSpriteInstance.Tint), SdlGpuVertexElementFormat.NormalizedByte4),
            Attribute<FreeSpriteInstance>(5, nameof(FreeSpriteInstance.Outline), SdlGpuVertexElementFormat.NormalizedByte4),
            Attribute<FreeSpriteInstance>(6, nameof(FreeSpriteInstance.Edge), SdlGpuVertexElementFormat.Float2),
            Attribute<FreeSpriteInstance>(7, nameof(FreeSpriteInstance.Glow), SdlGpuVertexElementFormat.Float2),
        ];

        return Create(
            device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<FreeSpriteInstance>(slot: 0)], attributes);
    }

    public static SdlGpuPipeline* CreateForReliefs(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<ReliefInstance>(0, nameof(ReliefInstance.CenterAndSeed), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(1, nameof(ReliefInstance.RightAndDepth), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(2, nameof(ReliefInstance.UpAndBevel), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(3, nameof(ReliefInstance.Form), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(4, nameof(ReliefInstance.LightAndReach), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(5, nameof(ReliefInstance.SignArea), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(6, nameof(ReliefInstance.Pattern), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(7, nameof(ReliefInstance.Shine), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(8, nameof(ReliefInstance.BandPlace), SdlGpuVertexElementFormat.Float4),
            Attribute<ReliefInstance>(9, nameof(ReliefInstance.BandDirection), SdlGpuVertexElementFormat.Float4),

            // The four colors, and the four kinds. The shader takes them apart.
            Attribute<ReliefInstance>(10, nameof(ReliefInstance.Color), SdlGpuVertexElementFormat.UnsignedInteger4),
            Attribute<ReliefInstance>(11, nameof(ReliefInstance.Shape), SdlGpuVertexElementFormat.UnsignedInteger4),
        ];

        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<ReliefInstance>(slot: 0)], attributes);
    }

    public static SdlGpuPipeline* CreateForBends(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(device, settings with { HidesNothing = true }, SdlGpuPrimitiveType.TriangleStrip, [], []);
    }

    /// <summary>Makes a pipeline for a rectangle in a flat view, whose corners the shader makes.</summary>
    public static SdlGpuPipeline* CreateForFlatAreas(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [], []);
    }

    /// <summary>Makes a pipeline for a buffer of <see cref="FlatDrop"/>.</summary>
    public static SdlGpuPipeline* CreateForFlatDrops(GraphicsDevice device, in PipelineSettings settings)
    {
        ReadOnlySpan<SdlGpuVertexAttribute> attributes =
        [
            Attribute<FlatDrop>(0, nameof(FlatDrop.Place), SdlGpuVertexElementFormat.Float2),
            Attribute<FlatDrop>(1, nameof(FlatDrop.HalfSize), SdlGpuVertexElementFormat.Float2),
            Attribute<FlatDrop>(2, nameof(FlatDrop.Direction), SdlGpuVertexElementFormat.Float2),
            Attribute<FlatDrop>(3, nameof(FlatDrop.KindAndAge), SdlGpuVertexElementFormat.Float2),
            Attribute<FlatDrop>(4, nameof(FlatDrop.ChanceAndBlur), SdlGpuVertexElementFormat.Float2),
            Attribute<FlatDrop>(5, nameof(FlatDrop.Color), SdlGpuVertexElementFormat.NormalizedByte4),
        ];

        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [DescribeInstances<FlatDrop>(slot: 0)], attributes);
    }

    /// <summary>Makes a pipeline for the shape of one sprite, whose corners the shader makes.</summary>
    public static SdlGpuPipeline* CreateForSpriteSilhouettes(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(device, settings, SdlGpuPrimitiveType.TriangleStrip, [], []);
    }

    /// <summary>Makes a pipeline for one triangle that covers the picture behind everything. The shader makes its corners.</summary>
    public static SdlGpuPipeline* CreateForWholePicture(GraphicsDevice device, in PipelineSettings settings)
    {
        return Create(device, settings with { IsBehindEverything = true }, SdlGpuPrimitiveType.TriangleList, [], []);
    }

    private static SdlGpuPipeline* Create(
        GraphicsDevice device,
        in PipelineSettings settings,
        SdlGpuPrimitiveType primitiveType,
        ReadOnlySpan<SdlGpuVertexBufferDescription> buffers,
        ReadOnlySpan<SdlGpuVertexAttribute> attributes)
    {
        SdlGpuColorTargetDescription colorTarget = new()
        {
            Format = settings.ColorFormat ?? SdlGpuTextureFormat.Invalid,
            BlendState = CreateBlending(settings),
        };
        SdlGpuColorTargetDescription* colorTargets = stackalloc[] { colorTarget, colorTarget };
        uint pictureCount = settings.HasSecondPicture ? 2u : 1u;
        SdlGpuShader* vertexShader = null;
        SdlGpuShader* fragmentShader = null;

        try
        {
            vertexShader = ShaderLoader.Load(
                device,
                settings.VertexShader + ".vert",
                SdlGpuShaderStage.Vertex,
                settings.VertexSamplerCount,
                settings.VertexUniformBufferCount);
            fragmentShader = ShaderLoader.Load(
                device,
                settings.FragmentShader + ".frag",
                SdlGpuShaderStage.Fragment,
                settings.SamplerCount,
                settings.FragmentUniformBufferCount);

            fixed (SdlGpuVertexAttribute* firstAttribute = attributes)
            fixed (SdlGpuVertexBufferDescription* firstBuffer = buffers)
            {
                SdlGpuPipelineCreateInfo createInfo = new()
                {
                    VertexShader = vertexShader,
                    FragmentShader = fragmentShader,
                    VertexInputState = new SdlGpuVertexInputState
                    {
                        VertexBufferDescriptions = firstBuffer,
                        VertexBufferCount = (uint)buffers.Length,
                        VertexAttributes = firstAttribute,
                        VertexAttributeCount = (uint)attributes.Length,
                    },
                    PrimitiveType = primitiveType,
                    RasterizerState = new SdlGpuRasterizerState
                    {
                        CullMode = settings.HidesBacks ? SdlGpuCullMode.Back : settings.HidesFronts ? SdlGpuCullMode.Front : SdlGpuCullMode.None,
                        EnableDepthClip = (byte)(settings.KeepsWhatIsOutOfReach ? 0 : 1),
                    },
                    MultisampleState = new SdlGpuMultisampleState { SampleCount = settings.SampleCount },
                    DepthStencilState = CreateDepthState(settings),
                    TargetInfo = new SdlGpuPipelineTargetInfo
                    {
                        ColorTargetDescriptions = colorTargets,
                        ColorTargetCount = settings.ColorFormat is null ? 0u : pictureCount,
                        DepthStencilFormat = settings.DepthFormat,
                        HasDepthStencilTarget = (byte)(KeepsDepth(settings) ? 1 : 0),
                    },
                };

                SdlGpuPipeline* pipeline = SdlGpu.CreatePipeline(device.Handle, in createInfo);
                SdlGpuError.ThrowIfNull(
                    pipeline, $"Could not prepare the graphics card for '{settings.FragmentShader}'.");
                return pipeline;
            }
        }
        finally
        {
            // Releasing nothing is allowed, which happens when a shader could not be loaded.
            SdlGpu.ReleaseShader(device.Handle, vertexShader);
            SdlGpu.ReleaseShader(device.Handle, fragmentShader);
        }
    }

    private static SdlGpuVertexBufferDescription DescribeMeshVertices()
    {
        return new SdlGpuVertexBufferDescription
        {
            Pitch = (uint)sizeof(GpuMeshVertex),
            InputRate = SdlGpuVertexInputRate.Vertex,
        };
    }

    /// <summary>One entry of such a buffer is a whole sprite or lamp, and the shader makes its four corners.</summary>
    private static SdlGpuVertexBufferDescription DescribeInstances<TInstance>(uint slot)
        where TInstance : unmanaged
    {
        return new SdlGpuVertexBufferDescription
        {
            Slot = slot,
            Pitch = (uint)sizeof(TInstance),
            InputRate = SdlGpuVertexInputRate.Instance,
        };
    }

    private static bool KeepsDepth(in PipelineSettings settings)
    {
        return settings.DepthFormat != SdlGpuTextureFormat.Invalid;
    }

    private static SdlGpuVertexAttribute Attribute<TBuffer>(
        uint location, string fieldName, SdlGpuVertexElementFormat format, uint bufferSlot = 0)
        where TBuffer : unmanaged
    {
        return new SdlGpuVertexAttribute
        {
            Location = location,
            BufferSlot = bufferSlot,
            Format = format,
            Offset = (uint)Marshal.OffsetOf<TBuffer>(fieldName),
        };
    }

    /// <summary>Everything is hidden by solid things in front of it, but only solid things hide others.</summary>
    private static SdlGpuDepthStencilState CreateDepthState(in PipelineSettings settings)
    {
        bool ignoresDepth = settings.IsBehindEverything || settings.IgnoresDepth || !KeepsDepth(settings);

        return new SdlGpuDepthStencilState
        {
            // Nearer things have a larger depth. CameraPose explains why.
            CompareOperation = settings.ShowsOnlyWhatIsHidden ? SdlGpuCompareOperation.Less : SdlGpuCompareOperation.GreaterOrEqual,
            EnableDepthTest = (byte)(ignoresDepth ? 0 : 1),
            EnableDepthWrite = (byte)(settings.IsSeeThrough || settings.HidesNothing || ignoresDepth ? 0 : 1),
        };
    }

    /// <summary>Colors are already scaled by their alpha, so they are added to what is left of the picture behind.</summary>
    private static SdlGpuColorTargetBlendState CreateBlending(in PipelineSettings settings)
    {
        if (!settings.IsSeeThrough && !settings.AddsUp)
        {
            return default;
        }

        // Light takes nothing away from the light that is there already.
        SdlGpuBlendFactor whatIsLeft = settings.AddsUp ? SdlGpuBlendFactor.One : SdlGpuBlendFactor.OneMinusSourceAlpha;

        return new SdlGpuColorTargetBlendState
        {
            EnableBlend = 1,
            SourceColorFactor = SdlGpuBlendFactor.One,
            DestinationColorFactor = whatIsLeft,
            ColorOperation = SdlGpuBlendOperation.Add,
            SourceAlphaFactor = SdlGpuBlendFactor.One,
            DestinationAlphaFactor = whatIsLeft,
            AlphaOperation = SdlGpuBlendOperation.Add,
        };
    }
}
