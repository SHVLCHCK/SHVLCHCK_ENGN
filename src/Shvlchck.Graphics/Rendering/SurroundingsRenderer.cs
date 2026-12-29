// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Takes the picture of what is around a place: draws the world six times, and makes a softer copy for each roughness.</summary>
/// <remarks>It exists only from the first frame with <see cref="Surroundings"/>, so that other games do not pay for it.</remarks>
internal sealed unsafe class SurroundingsRenderer : IDisposable
{
    /// <summary>Brighter light would make single bright spots on rough things.</summary>
    private const float MostLight = 200f;

    private const uint PictureSlot = 0;
    private const uint UniformSlot = 0;

    /// <summary>The nearest thing that is seen is a hundredth of this away.</summary>
    private const float TargetDistance = 1f;

    /// <summary>
    /// Which way each side of a cube looks, and which way is up on it. The graphics card has decided that. It also sees them from outside, so
    /// left and right are swapped at the end.
    /// </summary>
    private static readonly (Vector3 Forward, Vector3 Up)[] Sides =
    [
        (Vector3.UnitX, Vector3.UnitY),
        (-Vector3.UnitX, Vector3.UnitY),
        (Vector3.UnitY, -Vector3.UnitZ),
        (-Vector3.UnitY, Vector3.UnitZ),
        (Vector3.UnitZ, Vector3.UnitY),
        (-Vector3.UnitZ, Vector3.UnitY),
    ];

    private readonly GraphicsDevice device;
    private readonly WorldRenderer worldRenderer;
    private readonly ResizableTexture side;
    private readonly ResizableTexture emptyDistances;
    private readonly Canvas canvas;
    private readonly GlowBuffer glows;
    private readonly SdlGpuPipeline* swapSides;
    private readonly SdlGpuPipeline* soften;

    /// <param name="device">The device to draw with.</param>
    /// <param name="worldRenderer">What draws the world.</param>
    /// <param name="sampleCount">How many samples the world has for each pixel.</param>
    public SurroundingsRenderer(GraphicsDevice device, WorldRenderer worldRenderer, SdlGpuSampleCount sampleCount)
    {
        this.device = device;
        this.worldRenderer = worldRenderer;
        side = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
        emptyDistances = ResizableTexture.CreatePicture(device, DistanceRenderer.Format);
        canvas = new Canvas(device, LampRenderer.LightFormat, sampleCount);
        glows = new GlowBuffer(device, MostLight);
        PipelineSettings settings = new("WholePicture", "SwapSides")
        {
            FragmentUniformBufferCount = 1,
            SamplerCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        };
        swapSides = PipelineFactory.CreateForWholePicture(device, settings);
        soften = PipelineFactory.CreateForWholePicture(device, settings with { FragmentShader = "SoftenSurroundings" });
    }

    /// <summary>Goes on with taking the picture, when the game wants one. Do this after the light is ready and before the world is drawn.</summary>
    /// <returns>What things can mirror on this frame. It is not ready before the first picture is finished.</returns>
    public SurroundingsMemory Take(SdlGpuCommandBuffer* commandBuffer, Surroundings surroundings, Frame frame, in Scene world, LightRenderer? light)
    {
        SurroundingsMemory memory = device.GetSurroundingsMemory(surroundings);

        if (surroundings.BeginTaking())
        {
            memory.Begin(surroundings.CreatePose(), surroundings.Size);
        }

        if (!memory.IsBeingTaken)
        {
            return memory;
        }

        Prepare(commandBuffer, memory, frame, world, light);

        do
        {
            if (memory.NextSide < SurroundingsMemory.SideCount)
            {
                DrawSide(commandBuffer, memory, frame, world, light);
                memory.FinishSide();
            }
            else
            {
                Soften(commandBuffer, memory);
                memory.Finish();
            }
        }
        while (memory.IsBeingTaken && !surroundings.IsSpread);

        light?.ChooseLamps(world.List.Lamps, frame.CameraPose);
        return memory;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, soften);
        SdlGpu.ReleasePipeline(device.Handle, swapSides);
        glows.Dispose();
        canvas.Dispose();
        emptyDistances.Dispose();
        side.Dispose();
    }

    /// <summary>Gives a camera at a place that sees one side of the cube.</summary>
    private static CameraPose CreatePose(Vector3 place, uint sideNumber)
    {
        (Vector3 forward, Vector3 up) = Sides[sideNumber];
        Vector3 right = Vector3.Cross(forward, up);
        Matrix4x4 rotation = new(
            right.X, right.Y, right.Z, 0f,
            up.X, up.Y, up.Z, 0f,
            -forward.X, -forward.Y, -forward.Z, 0f,
            0f, 0f, 0f, 1f);

        Camera camera = new()
        {
            View = CameraView.Perspective,
            FieldOfView = MathF.PI / 2f,
            ViewHeight = 2f * TargetDistance,
            Rotation = Quaternion.CreateFromRotationMatrix(rotation),
            Target = place + (forward * TargetDistance),
        };
        return new CameraPose(camera, aspectRatio: 1f);
    }

    private void Prepare(SdlGpuCommandBuffer* commandBuffer, SurroundingsMemory memory, Frame frame, in Scene world, LightRenderer? light)
    {
        ScreenSize size = new(memory.Size, memory.Size);
        side.Resize(size);
        glows.Upload(commandBuffer, world);
        DistanceRenderer.FillWithNothing(commandBuffer, emptyDistances, size);
        world.Paintings?.UseDistances(emptyDistances.Handle);
        world.Patterns?.UseDistances(emptyDistances.Handle);

        if (frame.CameraPose.Eye is not null)
        {
            light?.ChooseLampsAround(memory.NextPose.Place, world.List.Lamps);
        }
    }

    private void DrawSide(SdlGpuCommandBuffer* commandBuffer, SurroundingsMemory memory, Frame frame, in Scene world, LightRenderer? light)
    {
        ScreenSize size = new(memory.Size, memory.Size);
        WorldView view = WorldView.Through(CreatePose(memory.NextPose.Place, memory.NextSide), size.AspectRatio) with { HasSun = false };
        world.Materials?.UseView(frame, view, size, memory);
        world.Foliage?.UseView(view.Scene.WorldToClip, view.Eye, size);
        world.Weather?.UseView(frame, view, size, memory, isOfPlayer: false);
        canvas.Prepare(side.Handle, size);
        worldRenderer.DrawAround(commandBuffer, canvas, view, frame, world, glows, light);

        SdlGpuRenderPass* renderPass = BeginPass(commandBuffer, memory.Raw, memory.NextSide, copy: 0);
        SdlGpu.BindPipeline(renderPass, swapSides);
        PicturePass.BindPicture(renderPass, PictureSlot, side.Handle, device.GetSampler(TextureFilter.Pixelated));
        Push(commandBuffer, new Vector4(MostLight, 0f, 0f, 0f));
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
    }

    /// <summary>Makes the copies that rough things mirror. The first one stays sharp.</summary>
    private void Soften(SdlGpuCommandBuffer* commandBuffer, SurroundingsMemory memory)
    {
        SdlGpu.GenerateMipmaps(commandBuffer, memory.Raw);
        SdlGpuSampler* sampler = device.GetSampler(TextureFilter.Smooth, hasSmallerCopies: true);

        for (uint copy = 0; copy < memory.CopyCount; copy++)
        {
            float roughness = memory.CopyCount > 1 ? copy / (memory.CopyCount - 1f) : 0f;

            for (uint sideNumber = 0; sideNumber < SurroundingsMemory.SideCount; sideNumber++)
            {
                SdlGpuRenderPass* renderPass = BeginPass(commandBuffer, memory.Finished, sideNumber, copy);
                SdlGpu.BindPipeline(renderPass, soften);
                PicturePass.BindPicture(renderPass, PictureSlot, memory.Raw, sampler);
                Push(commandBuffer, new Vector4(sideNumber, roughness, memory.Size, 0f));
                PicturePass.DrawWholePicture(renderPass);
                SdlGpu.EndRenderPass(renderPass);
            }
        }
    }

    private static void Push(SdlGpuCommandBuffer* commandBuffer, Vector4 numbers)
    {
        SdlGpu.PushFragmentUniformData(commandBuffer, UniformSlot, &numbers, (uint)sizeof(Vector4));
    }

    private static SdlGpuRenderPass* BeginPass(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* cube, uint sideNumber, uint copy)
    {
        SdlGpuColorTargetInfo target = new()
        {
            Texture = cube,
            MipLevel = copy,
            LayerOrDepthPlane = sideNumber,
            LoadOperation = SdlGpuLoadOperation.DoNotCare,
            StoreOperation = SdlGpuStoreOperation.Store,
        };
        SdlGpuRenderPass* renderPass = SdlGpu.BeginRenderPass(commandBuffer, in target, colorTargetCount: 1, null);
        SdlGpuError.ThrowIfNull(renderPass, "Could not start drawing the picture of the surroundings.");
        return renderPass;
    }
}
