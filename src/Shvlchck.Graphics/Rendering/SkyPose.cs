// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a sky was like when the game gave it to the frame.</summary>
internal readonly record struct SkyPose(Color TopColor, Color HorizonColor, Color GroundColor, float HorizonDegrees)
{
    /// <param name="sky">The sky.</param>
    /// <param name="blend">How far the picture is between the last two steps, for clouds in a wind.</param>
    public SkyPose(Sky sky, float blend)
        : this(sky.TopColor, sky.HorizonColor, sky.GroundColor, sky.HorizonDegrees)
    {
        Painting = PaintedSkyUniforms.From(sky, blend);
    }

    /// <summary>Everything on the sky besides its colors, or null when it has nothing else.</summary>
    public PaintedSkyUniforms? Painting { get; init; }
}
