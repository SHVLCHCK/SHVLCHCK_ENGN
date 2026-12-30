// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Draws copied meshes, grass and flags.</summary>
/// <remarks>It exists only from the first frame with one of them, so that other games do not pay for it.</remarks>
internal sealed unsafe class FoliageRenderer : IDisposable
{
    private const uint ShadowMapSlot = 1;
    private const uint UniformSlot = 1;

    /// <summary>The first two belong to the light and the haze.</summary>
    private const uint LightUniformSlot = 2;
    private const uint RoofsSlot = 2;

    /// <summary>Where the shader that places the blades reads which of them were trodden down.</summary>
    private const uint TroddenSlot = 0;

    /// <summary>Blades that are about to go get narrower over this part of those that stay. Grass.vert.hlsl has the same number.</summary>
    private const float FadingPart = 0.15f;

    /// <summary>How much shorter grass is that is white all over.</summary>
    private const float PressedBySnow = 0.6f;

    /// <summary>Farther than anything, so that a flat view shows all blades. The shader still has to work with it.</summary>
    private const float Everywhere = 1_000_000_000f;

    private static readonly int KindCount = Enum.GetValues<FoliageKind>().Length;
    private static readonly int PassCount = Enum.GetValues<FoliagePass>().Length;

    /// <summary>A blade that is higher than this many pixels gets the next larger number of pieces.</summary>
    private static readonly (float Pixels, int Segments)[] SegmentsForPixels = [(45f, 4), (10f, 2), (0f, 1)];

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly SdlGpuSampleCount sampleCount;

    /// <summary>For grass that was trodden down, one for each <see cref="FoliagePass"/>. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] troddenPipelines = new SdlGpuPipeline*[PassCount];

    /// <summary>One for each <see cref="FoliageKind"/> and each <see cref="FoliagePass"/>. Each exists only when it is needed.</summary>
    private readonly SdlGpuPipeline*[] pipelines =
        new SdlGpuPipeline*[KindCount * PassCount];

    private ViewLimits limits;
    private Vector3 right;
    private Vector3? eye;
    private float pixelSize;

    /// <summary>How white the world is. Snow presses the grass down.</summary>
    private float snowCover;

    /// <summary>What remembers who trod on the grass, or null when nothing does.</summary>
    private GroundMemoryRenderer? memory;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the player's picture.</param>
    /// <param name="sampleCount">How many samples to keep for each pixel of the world.</param>
    public FoliageRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        this.sampleCount = sampleCount;
    }

    /// <summary>Copies what is new to the graphics card. Do this before drawing starts.</summary>
    public static void Upload(SdlGpuCommandBuffer* commandBuffer, FoliageList list)
    {
        foreach (ref readonly CopiedMeshInstance mesh in list.CopiedMeshes)
        {
            mesh.Mesh.Copies.Upload(commandBuffer);
        }
    }

    /// <summary>Says how the world is seen next. Do this before each view is drawn.</summary>
    /// <param name="worldToClip">What places things on the picture.</param>
    /// <param name="newEye">Where the viewer is, or null for a flat view.</param>
    /// <param name="size">The size of the picture.</param>
    public void UseView(in Matrix4x4 worldToClip, Vector3? newEye, ScreenSize size)
    {
        limits = ViewLimits.OfCamera(worldToClip);
        eye = newEye;
        right = Vector3.Normalize(new Vector3(worldToClip.M11, worldToClip.M21, worldToClip.M31));
        float unitsToEdge = 1f / new Vector3(worldToClip.M12, worldToClip.M22, worldToClip.M32).Length();
        pixelSize = newEye is null ? 0f : 2f * unitsToEdge / size.Height;
    }

    /// <summary>Says how white the world is. Do this once for each frame.</summary>
    public void UseSnow(float cover)
    {
        snowCover = cover;
    }

    /// <summary>Says what remembers who trod on the grass, or null for nothing. Do this once for each frame.</summary>
    public void UseMemory(GroundMemoryRenderer? newMemory)
    {
        memory = newMemory;
    }

    /// <summary>Gives the way to draw one thing.</summary>
    public SdlGpuPipeline* GetPipeline(FoliageKind kind, FoliagePass pass)
    {
        ref SdlGpuPipeline* pipeline = ref pipelines[((int)kind * PassCount) + (int)pass];

        if (kind == FoliageKind.Grass && memory is not null)
        {
            pipeline = ref troddenPipelines[(int)pass];
        }

        if (pipeline == null)
        {
            PipelineSettings settings = CreateSettings(kind, pass);

            if (kind == FoliageKind.Grass && memory is not null)
            {
                settings = settings with { VertexShader = "Trodden" + settings.VertexShader, VertexSamplerCount = TroddenSlot + 1 };
            }

            pipeline = kind switch
            {
                FoliageKind.CopiedMesh => PipelineFactory.CreateForCopiedMeshes(device, settings),
                FoliageKind.Grass => PipelineFactory.CreateForGrass(device, settings),
                _ => PipelineFactory.CreateForFlags(device, settings),
            };
        }

        return pipeline;
    }

    /// <summary>Draws one thing. Its pipeline is chosen already.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="list">What is on the frame.</param>
    /// <param name="index">The place of the thing in the list.</param>
    /// <param name="hasLight">Whether the frame has a light, and the graphics card a shadow map.</param>
    /// <param name="weather">What makes the world wet or white, or null when nothing does.</param>
    public void Draw(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        FoliageList list,
        int index,
        bool hasLight,
        WeatherRenderer? weather)
    {
        ref readonly FoliageInstance item = ref list.Items[index];
        FoliageLightUniforms light = item.Light;
        light.HasLight = hasLight ? light.HasLight : 0f;

        // Materials and water keep other numbers in the same place.
        if (weather is null)
        {
            SdlGpu.PushFragmentUniformData(commandBuffer, LightUniformSlot, &light, (uint)sizeof(FoliageLightUniforms));
        }
        else
        {
            WeatheredFoliageUniforms weathered = new() { Light = light, Weather = weather.Uniforms };

            // A flag shakes the snow off.
            weathered.Weather.Cover = item.Kind == FoliageKind.Flag ? 0f : weathered.Weather.Cover;
            SdlGpu.PushFragmentUniformData(commandBuffer, LightUniformSlot, &weathered, (uint)sizeof(WeatheredFoliageUniforms));
            weather.BindRoofs(renderPass, RoofsSlot);
        }

        DrawCommands.BindTexture(renderPass, FindTexture(list, item));

        // Direct3D 12 wants something in every slot, also when the shader does not read it.
        if (!hasLight)
        {
            PicturePass.BindPicture(renderPass, ShadowMapSlot, device.White.Handle, device.GetPictureSampler());
        }

        DrawShape(commandBuffer, renderPass, list, item);
    }

    /// <summary>Draws everything that throws a shadow into the picture of the shadows.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="list">What is on the frame.</param>
    /// <param name="worldToShadow">What places things on that picture.</param>
    /// <param name="camera">The camera of the player. Blades of grass stay where the player sees them.</param>
    /// <param name="size">The size of the player's picture.</param>
    public void DrawShadows(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        FoliageList list,
        in Matrix4x4 worldToShadow,
        in CameraPose camera,
        ScreenSize size)
    {
        UseView(camera.GetWorldToClip(size.AspectRatio), camera.Eye, size);
        limits = ViewLimits.OfShadows(worldToShadow);

        foreach (ref readonly FoliageInstance item in list.Items)
        {
            if (item.ThrowsShadow)
            {
                SdlGpu.BindPipeline(renderPass, GetPipeline(item.Kind, FoliagePass.Shadow));
                DrawShape(commandBuffer, renderPass, list, item);
            }
        }
    }

    /// <summary>Draws the copied meshes that throw a shadow into the picture of the roofs. Grass and flags keep nothing dry.</summary>
    /// <param name="commandBuffer">Where the commands go.</param>
    /// <param name="renderPass">The pass.</param>
    /// <param name="list">What is on the frame.</param>
    /// <param name="worldToRoofs">What places things on that picture.</param>
    /// <param name="camera">The camera of the player.</param>
    /// <param name="size">The size of the player's picture.</param>
    public void DrawRoofs(
        SdlGpuCommandBuffer* commandBuffer,
        SdlGpuRenderPass* renderPass,
        FoliageList list,
        in Matrix4x4 worldToRoofs,
        in CameraPose camera,
        ScreenSize size)
    {
        UseView(camera.GetWorldToClip(size.AspectRatio), camera.Eye, size);
        limits = ViewLimits.OfShadows(worldToRoofs);

        foreach (ref readonly FoliageInstance item in list.Items)
        {
            if (item.ThrowsShadow && item.Kind == FoliageKind.CopiedMesh)
            {
                SdlGpu.BindPipeline(renderPass, GetPipeline(item.Kind, FoliagePass.Shadow));
                DrawShape(commandBuffer, renderPass, list, item);
            }
        }
    }

    public void Dispose()
    {
        foreach (SdlGpuPipeline* pipeline in pipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }

        foreach (SdlGpuPipeline* pipeline in troddenPipelines)
        {
            SdlGpu.ReleasePipeline(device.Handle, pipeline);
        }
    }

    /// <summary>Says how many blades of a group are drawn at a distance. The others would have no width.</summary>
    internal static int CountBlades(in GrassUniforms look, in CopyGroup group, float distance)
    {
        if (distance >= look.Reach)
        {
            return 0;
        }

        float kept = look.Amount * MathF.Min(look.FullDistance / MathF.Max(distance, 0.001f), 1f);
        return Math.Min((int)MathF.Ceiling(kept * (1f + FadingPart) * group.Count) + 1, group.Count);
    }

    private Texture FindTexture(FoliageList list, in FoliageInstance item)
    {
        return item.Kind switch
        {
            FoliageKind.CopiedMesh => list.CopiedMeshes[item.Index].Mesh.Texture,
            FoliageKind.Flag => list.Flags[item.Index].Texture,
            _ => device.White,
        };
    }

    private void DrawShape(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, FoliageList list, in FoliageInstance item)
    {
        switch (item.Kind)
        {
            case FoliageKind.CopiedMesh:
                DrawCopies(commandBuffer, renderPass, list.CopiedMeshes[item.Index]);
                break;
            case FoliageKind.Grass:
                DrawGrass(commandBuffer, renderPass, list.Grasses[item.Index]);
                break;
            default:
                DrawFlag(commandBuffer, renderPass, list.Flags[item.Index]);
                break;
        }
    }

    private void DrawCopies(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in CopiedMeshInstance instance)
    {
        MeshCopies copies = instance.Mesh.Copies;

        if (copies.Count == 0)
        {
            return;
        }

        CopiesUniforms uniforms = instance.Uniforms;
        SdlGpu.PushVertexUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(CopiesUniforms));
        SdlGpuBufferBinding places = new() { Buffer = copies.Handle };
        SdlGpu.BindVertexBuffers(renderPass, PipelineFactory.CopyBufferSlot, in places, bindingCount: 1);
        ReadOnlySpan<CopyGroup> groups = copies.Groups;
        int first = 0;
        int count = 0;

        // Groups that follow each other need only one command.
        for (int index = 0; index < groups.Length; index++)
        {
            ref readonly CopyGroup group = ref groups[index];

            if (limits.CanShow(group.Center, group.Radius + (instance.Reach * group.LargestScale)))
            {
                first = count == 0 ? group.First : first;
                count += group.Count;
                continue;
            }

            DrawCopiesFrom(renderPass, instance.Mesh.Mesh, first, count);
            count = 0;
        }

        DrawCopiesFrom(renderPass, instance.Mesh.Mesh, first, count);
    }

    private static void DrawCopiesFrom(SdlGpuRenderPass* renderPass, Mesh mesh, int first, int count)
    {
        if (count > 0)
        {
            DrawCommands.DrawTriangles(renderPass, mesh, (uint)count, (uint)first);
        }
    }

    private void DrawGrass(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in GrassInstance instance)
    {
        if (instance.Field.BladeCount == 0)
        {
            return;
        }

        GrassUniforms uniforms = instance.Uniforms;
        uniforms.Eye = eye ?? Vector3.Zero;
        uniforms.Height *= 1f - (PressedBySnow * snowCover);
        uniforms.PixelSize = pixelSize;
        uniforms.Right = right;

        // A flat view has no distances, so it shows all blades.
        if (eye is null)
        {
            uniforms.FullDistance = Everywhere;
            uniforms.Reach = Everywhere;
        }

        SdlGpuBufferBinding blades = new() { Buffer = instance.Field.Handle };
        SdlGpu.BindVertexBuffers(renderPass, firstSlot: 0, in blades, bindingCount: 1);
        float nextLess = float.PositiveInfinity;

        if (memory is not null)
        {
            SdlGpuTextureSamplerBinding trodden = memory.Grass;
            SdlGpu.BindVertexSamplers(renderPass, TroddenSlot, in trodden, bindingCount: 1);
        }

        // The nearest first, so that they hide the others before those are colored.
        foreach ((float pixels, int segments) in SegmentsForPixels)
        {
            uniforms.Segments = segments;
            PushGrass(commandBuffer, uniforms);
            DrawBlades(renderPass, instance.Field, uniforms, segments, pixels, nextLess);
            nextLess = pixels;
        }
    }

    private void PushGrass(SdlGpuCommandBuffer* commandBuffer, in GrassUniforms uniforms)
    {
        TroddenGrassUniforms pushed = new() { Grass = uniforms, Memory = memory?.Uniforms ?? default };

        // Without a memory, the shader knows only the first part.
        int length = memory is null ? sizeof(GrassUniforms) : sizeof(TroddenGrassUniforms);
        SdlGpu.PushVertexUniformData(commandBuffer, UniformSlot, &pushed, (uint)length);
    }

    /// <summary>Draws the groups whose blades are at least as high on the picture as the first number of pixels, and lower than the second.</summary>
    private void DrawBlades(
        SdlGpuRenderPass* renderPass, GrassField field, in GrassUniforms uniforms, int segments, float leastPixels, float mostPixels)
    {
        foreach (ref readonly CopyGroup group in field.Groups)
        {
            float distance = eye is Vector3 viewer ? MathF.Max(Vector3.Distance(viewer, group.Center) - group.Radius, 0f) : 0f;
            float pixels = uniforms.Height / MathF.Max(distance * uniforms.PixelSize, 0.000001f);

            if (pixels < leastPixels || pixels >= mostPixels || !limits.CanShow(group.Center, group.Radius + uniforms.Height))
            {
                continue;
            }

            int count = CountBlades(uniforms, group, distance);

            if (count > 0)
            {
                SdlGpu.DrawPrimitives(
                    renderPass, (uint)((2 * segments) + 1), (uint)count, firstVertex: 0, firstInstance: (uint)group.First);
            }
        }
    }

    private void DrawFlag(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in FlagInstance flag)
    {
        if (limits.CanShow(flag.Position, flag.Reach))
        {
            FlagUniforms uniforms = flag.Uniforms;
            SdlGpu.PushVertexUniformData(commandBuffer, UniformSlot, &uniforms, (uint)sizeof(FlagUniforms));
            SdlGpu.DrawPrimitives(
                renderPass, FlagUniforms.Columns * FlagUniforms.Rows * 6, instanceCount: 1, firstVertex: 0, firstInstance: 0);
        }
    }

    private static string FindFragmentShader(FoliagePass pass)
    {
        return pass switch
        {
            FoliagePass.BrightLight => "BrightFoliage",
            FoliagePass.WeatheredColors => "WeatheredFoliage",
            FoliagePass.WeatheredBrightLight => "BrightWeatheredFoliage",
            _ => "Foliage",
        };
    }

    private PipelineSettings CreateSettings(FoliageKind kind, FoliagePass pass)
    {
        string vertexShader = kind.ToString();
        string onlyPlace = vertexShader + "Place";
        bool hidesBacks = kind == FoliageKind.CopiedMesh;

        return pass switch
        {
            FoliagePass.Shadow => new PipelineSettings(onlyPlace, "MeshShadow")
            {
                VertexUniformBufferCount = UniformSlot + 1,
                DepthFormat = ShadowMap.Format,
                KeepsWhatIsOutOfReach = true,
            },
            FoliagePass.Distances => new PipelineSettings(onlyPlace, "MeshDistance")
            {
                VertexUniformBufferCount = UniformSlot + 1,
                FragmentUniformBufferCount = 1,
                ColorFormat = DistanceRenderer.Format,
                DepthFormat = Canvas.DepthFormat,
                HidesBacks = hidesBacks,
            },
            FoliagePass.HidingGlow or FoliagePass.HidingBrightGlow => new PipelineSettings(onlyPlace, "DarkSea")
            {
                VertexUniformBufferCount = UniformSlot + 1,
                ColorFormat = pass == FoliagePass.HidingBrightGlow ? LampRenderer.LightFormat : targetFormat,
                HasSecondPicture = true,
                DepthFormat = Canvas.DepthFormat,
                SampleCount = sampleCount,
                HidesBacks = hidesBacks,
            },
            _ => new PipelineSettings(vertexShader, FindFragmentShader(pass))
            {
                VertexUniformBufferCount = UniformSlot + 1,
                FragmentUniformBufferCount = LightUniformSlot + 1,
                SamplerCount = pass is FoliagePass.WeatheredColors or FoliagePass.WeatheredBrightLight ? RoofsSlot + 1 : ShadowMapSlot + 1,
                ColorFormat = pass is FoliagePass.BrightLight or FoliagePass.WeatheredBrightLight ? LampRenderer.LightFormat : targetFormat,
                DepthFormat = Canvas.DepthFormat,
                SampleCount = sampleCount,
                HidesBacks = hidesBacks,
            },
        };
    }
}

/// <summary>What copies, grass and flags are drawn for.</summary>
internal enum FoliagePass
{
    Colors,
    BrightLight,

    /// <summary>The same two in a wet or white world.</summary>
    WeatheredColors,
    WeatheredBrightLight,

    /// <summary>The pictures of what shines, on which they only hide what is behind them.</summary>
    HidingGlow,
    HidingBrightGlow,
    Distances,
    Shadow,
}
