// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Gives the shaders with WorldLight.hlsli the pictures that they read.</summary>
internal static unsafe class WorldLightBinder
{
    /// <summary>How many pictures there are. A shader can have others of its own after them.</summary>
    public const uint PictureCount = 4;

    public static void Bind(SdlGpuRenderPass* renderPass, GraphicsDevice device, in EffectsPictures pictures)
    {
        // The colors must stay on their pixels, but light is soft and has fewer of them.
        SdlGpuSampler* exact = device.GetSampler(TextureFilter.Pixelated);
        PicturePass.BindPicture(renderPass, slot: 0, pictures.World, exact);
        PicturePass.BindPicture(renderPass, slot: 1, pictures.OwnColors, exact);
        PicturePass.BindPicture(renderPass, slot: 2, pictures.Lamps, device.GetPictureSampler());
        PicturePass.BindPicture(renderPass, slot: 3, pictures.Eyes, exact);
    }
}
