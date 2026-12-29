// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Decides how the things of a plan are drawn. The world is drawn once in color, and once more to find what shines.</summary>
internal unsafe interface IBatchPainter
{
    /// <summary>What bends the picture, or null when nothing does or when it makes no difference to this painter.</summary>
    BendRenderer? Bends { get; }

    /// <summary>The light on the world, or null when there is none or when it makes no difference to this painter.</summary>
    LightRenderer? Light { get; }

    /// <summary>Whether the colors can be brighter than white.</summary>
    bool IsBright { get; }

    /// <summary>Whether <see cref="StartPass"/> gave a shadow map to the graphics card.</summary>
    bool HasShadowMap { get; }

    /// <summary>
    /// Whether water and glass are drawn with the picture behind them. Otherwise water only hides what is behind it or is left out, and glass is
    /// always left out.
    /// </summary>
    bool ShowsPictureBehind { get; }

    /// <summary>Whether a mesh with a material is drawn by its own shaders. Otherwise only its shape counts.</summary>
    bool ShowsMaterials { get; }

    /// <summary>Whether wet and white things look different.</summary>
    bool ShowsWeather { get; }

    /// <summary>Gives the graphics card what all things of a pass share. Each new pass needs this again.</summary>
    void StartPass(SdlGpuRenderPass* renderPass);

    /// <summary>Chooses how to draw something, or gives null to leave it out.</summary>
    SdlGpuPipeline* GetPipeline(in DrawBatch batch, in Scene scene);
}
