// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Helps with passes that draw on a picture which another pass reads.</summary>
internal static unsafe class PicturePass
{
    private const uint CornersOfPicture = 3;

    /// <summary>Starts a pass without a depth on an empty picture.</summary>
    public static SdlGpuRenderPass* Begin(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* picture)
    {
        SdlGpuColorTargetInfo colorTarget = new()
        {
            Texture = picture,
            LoadOperation = SdlGpuLoadOperation.Clear,
            StoreOperation = SdlGpuStoreOperation.Store,
        };

        SdlGpuRenderPass* renderPass = SdlGpu.BeginRenderPass(commandBuffer, in colorTarget, colorTargetCount: 1, null);
        SdlGpuError.ThrowIfNull(renderPass, "Could not start drawing the effects of a frame.");
        return renderPass;
    }

    /// <summary>Lets the fragment shader read a picture.</summary>
    public static void BindPicture(
        SdlGpuRenderPass* renderPass, uint slot, SdlGpuTexture* picture, SdlGpuSampler* sampler)
    {
        SdlGpuTextureSamplerBinding binding = new() { Texture = picture, Sampler = sampler };
        SdlGpu.BindFragmentSamplers(renderPass, slot, in binding, bindingCount: 1);
    }

    /// <summary>Draws the triangle that covers everything. The pipeline must have WholePicture.vert.hlsl.</summary>
    public static void DrawWholePicture(SdlGpuRenderPass* renderPass)
    {
        SdlGpu.DrawPrimitives(renderPass, CornersOfPicture, instanceCount: 1, firstVertex: 0, firstInstance: 0);
    }

    /// <summary>Gives the size of a picture that has fewer pixels, but at least one.</summary>
    public static ScreenSize ShrinkBy(this ScreenSize size, int pixelsForOne)
    {
        return new ScreenSize(
            Math.Max(1, (size.Width + pixelsForOne - 1) / pixelsForOne),
            Math.Max(1, (size.Height + pixelsForOne - 1) / pixelsForOne));
    }
}
