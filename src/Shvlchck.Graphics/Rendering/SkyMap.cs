// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>A small picture of the whole upper half of a painted sky, for water that has no mirror of the world, such as the sea.</summary>
/// <remarks>
/// It leaves out the disks of the sun and the moon, whose glitter the water has already, and the stars, which are smaller than its pixels. It exists only
/// from the first frame with such water below a painted sky, so that other games do not pay for it.
/// </remarks>
internal sealed unsafe class SkyMap : IDisposable
{
    /// <summary>How many pixels it has on each side. The ripples of the water hide that there are not more.</summary>
    private const int Size = 512;

    private readonly GraphicsDevice device;
    private readonly ResizableTexture picture;
    private readonly SdlGpuPipeline* pipeline;

    public SkyMap(GraphicsDevice device)
    {
        this.device = device;
        picture = ResizableTexture.CreatePicture(device, LampRenderer.LightFormat);
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("Sky", "SkyMap")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = 1,
            ColorFormat = LampRenderer.LightFormat,
        });
    }

    /// <summary>Draws the sky. Do this before the world, whose shaders keep other numbers in the same places.</summary>
    /// <returns>The picture on the linear scale. Straight up is in its middle, and the horizon is a circle that touches its sides.</returns>
    public SdlGpuTexture* Draw(SdlGpuCommandBuffer* commandBuffer, in SkyPose sky, PaintedSkyUniforms painting)
    {
        picture.Resize(new ScreenSize(Size, Size));
        painting.Colors = SkyUniforms.From(sky);
        painting.SunLight = default;
        painting.MoonRadius = 0f;
        painting.StarBrightness = 0f;
        painting.ShootingStarCount = 0f;
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &painting, (uint)sizeof(PaintedSkyUniforms));

        // The shader makes a direction from the place on the picture, which is from -1 to 1 along X and Z.
        SkyViewUniforms places = new() { ToRightEdge = Vector4.UnitX, ToTopEdge = -Vector4.UnitZ };
        SdlGpu.PushVertexUniformData(commandBuffer, slot: 0, &places, (uint)sizeof(SkyViewUniforms));

        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, picture.Handle);
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
        return picture.Handle;
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
        picture.Dispose();
    }
}
