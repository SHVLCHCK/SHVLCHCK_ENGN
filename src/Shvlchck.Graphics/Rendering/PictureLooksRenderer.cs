// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Changes how a finished picture looks. PictureLooks.frag.hlsl does the work in one pass.</summary>
internal sealed unsafe class PictureLooksRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly ResizableTexture picture;
    private readonly SdlGpuPipeline* pipeline;

    /// <param name="device">The device to draw with.</param>
    /// <param name="targetFormat">The kind of pixels in the pictures that will be drawn on.</param>
    public PictureLooksRenderer(GraphicsDevice device, SdlGpuTextureFormat targetFormat)
    {
        this.device = device;
        picture = ResizableTexture.CreatePicture(device, targetFormat);
        pipeline = PipelineFactory.CreateForWholePicture(device, new PipelineSettings("WholePicture", "PictureLooks")
        {
            FragmentUniformBufferCount = 1,
            SamplerCount = 1,
            ColorFormat = targetFormat,
        });
    }

    /// <summary>Gives the picture to draw on before <see cref="Draw"/>.</summary>
    public SdlGpuTexture* Prepare(ScreenSize size)
    {
        picture.Resize(size);
        return picture.Handle;
    }

    /// <summary>Puts the picture on another one, with its looks.</summary>
    public void Draw(SdlGpuCommandBuffer* commandBuffer, SdlGpuTexture* target, in PictureLooksPose looks)
    {
        PictureLooksUniforms uniforms = looks.Uniforms;
        SdlGpu.PushFragmentUniformData(commandBuffer, slot: 0, &uniforms, (uint)sizeof(PictureLooksUniforms));

        SdlGpuRenderPass* renderPass = PicturePass.Begin(commandBuffer, target);
        SdlGpu.BindPipeline(renderPass, pipeline);
        PicturePass.BindPicture(renderPass, slot: 0, picture.Handle, device.GetPictureSampler());
        PicturePass.DrawWholePicture(renderPass);
        SdlGpu.EndRenderPass(renderPass);
    }

    public void Dispose()
    {
        SdlGpu.ReleasePipeline(device.Handle, pipeline);
        picture.Dispose();
    }
}
