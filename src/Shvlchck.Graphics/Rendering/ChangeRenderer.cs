// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Goes from one finished picture to the next. PictureChange.frag.hlsl does the work, and the pieces of a broken picture come on top.</summary>
internal sealed unsafe class ChangeRenderer : IDisposable
{
    private const uint CornersOfPiece = 6;

    private readonly GraphicsDevice device;
    private readonly SdlGpuTextureFormat targetFormat;
    private readonly ResizableTexture newPicture;
    private readonly SdlGpuPipeline* pipeline;
    private readonly BreakPattern pieces = new();
    private SdlGpuPipeline* piecesPipeline;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    public ChangeRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat)
    {
        this.device = device;
        this.targetFormat = targetFormat;
        newPicture = ResizableTexture.CreatePicture(device, targetFormat);
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("WholePicture", "PictureChange")
        {
            FragmentUniformBufferCount = 1,
            SamplerCount = 2,
            ColorFormat = targetFormat,
        });
    }

    /// <summary>Gives the picture on which the new scene must be drawn before <see cref="Draw"/>.</summary>
    public SdlGpuTexture* Prepare(ScreenSize size)
    {
        newPicture.Resize(size);
        return newPicture.Handle;
    }

    /// <summary>Puts both pictures on another one.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, ScreenSize size, in ChangePose change)
    {
        ChangeUniforms uniforms = ChangeUniforms.From(change, size);
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(ChangeUniforms));

        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, target);
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.BindPicture(renderPass, slot: 0, change.Before.Handle, device.GetPictureSampler());
        PicturePass.BindPicture(renderPass, slot: 1, newPicture.Handle, device.GetPictureSampler());
        PicturePass.DrawWholePicture(renderPass);

        if (change.Look.Form == ChangeForm.Shattering && change.Share > 0f)
        {
            DrawPieces(commandBuffer, renderPass, change, uniforms);
        }

        SdlGpu.EndRenderPass(renderPass);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, piecesPipeline);
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
        newPicture.Dispose();
    }

    private void DrawPieces(SdlGpuCommandBuffer* commandBuffer, SdlGpuRenderPass* renderPass, in ChangePose change, in ChangeUniforms uniforms)
    {
        if (piecesPipeline == null)
        {
            piecesPipeline = CreatePiecesPipeline();
        }

        Vector2 size = new(uniforms.Moment.X, 1f);
        Vector2 point = change.Look.Point;
        pieces.Break(BreakMaterial.Glass, size, new Vector2(point.X - 0.5f, 0.5f - point.Y) * size, change.Look.Chance, BreakPattern.MostPieces);

        PicturePiecesUniforms ways = PicturePiecesUniforms.From(pieces, uniforms.Moment);
        PicturePieceUniforms borders = PicturePieceUniforms.From(pieces, uniforms);
        SdlGpu.PushVertexUniformData(commandBuffer, slot: 0, &ways, (uint)sizeof(PicturePiecesUniforms));
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &borders, (uint)sizeof(PicturePieceUniforms));
        SdlGpu.BindPipeline(renderPass, piecesPipeline);
        PicturePass.BindPicture(renderPass, slot: 0, change.Before.Handle, device.GetPictureSampler());
        SdlGpu.DrawPrimitives(renderPass, CornersOfPiece, (uint)pieces.Count, firstVertex: 0, firstInstance: 0);
    }

    private SdlGpuPipeline* CreatePiecesPipeline()
    {
        return PipelineFactory.CreateForWholePicture(device, new PipelineSettings("PicturePiece", "PicturePiece")
        {
            VertexUniformBufferCount = 1,
            FragmentUniformBufferCount = 1,
            SamplerCount = 1,
            ColorFormat = targetFormat,
        });
    }
}
