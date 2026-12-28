// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The pictures that the last pass of the effects reads.</summary>
/// <param name="world">The world in its own colors.</param>
/// <param name="nothing">A black picture for each one that the frame does not need.</param>
internal unsafe ref struct EffectsPictures(SdlGpuTexture* world, SdlGpuTexture* nothing)
{
    public SdlGpuTexture* World { get; set; } = world;

    /// <summary>The colors of what shines by itself.</summary>
    public SdlGpuTexture* OwnColors { get; set; } = nothing;

    /// <summary>The light of all lamps together.</summary>
    public SdlGpuTexture* Lamps { get; set; } = nothing;

    public SdlGpuTexture* Halos { get; set; } = nothing;

    /// <summary>The light that very bright things spread over the picture. Only bright light has it, and the next one.</summary>
    public SdlGpuTexture* Glare { get; set; } = nothing;

    /// <summary>A single pixel with how the eyes of the player have adapted.</summary>
    public SdlGpuTexture* Eyes { get; set; } = nothing;
}
