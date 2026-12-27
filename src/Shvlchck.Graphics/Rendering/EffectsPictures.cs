// 261227_code
// 261227_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The pictures that the last pass of the effects reads besides the world.</summary>
/// <param name="nothing">A black picture for each one that the frame does not need.</param>
internal unsafe ref struct EffectsPictures(SdlGpuTexture* nothing)
{
    /// <summary>The colors of what shines by itself.</summary>
    public SdlGpuTexture* OwnColors { get; set; } = nothing;

    /// <summary>The light of all lamps together.</summary>
    public SdlGpuTexture* Lamps { get; set; } = nothing;

    public SdlGpuTexture* Halos { get; set; } = nothing;
}
