// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a sky was like when the game gave it to the frame.</summary>
internal readonly record struct SkyPose(Color TopColor, Color HorizonColor, Color GroundColor, float HorizonDegrees)
{
    public SkyPose(Sky sky)
        : this(sky.TopColor, sky.HorizonColor, sky.GroundColor, sky.HorizonDegrees)
    {
    }
}
