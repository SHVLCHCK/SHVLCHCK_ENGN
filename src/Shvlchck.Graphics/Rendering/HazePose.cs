// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a haze was like when the game gave it to the frame. Without a color, it has that of the horizon.</summary>
internal readonly record struct HazePose(Color? Color, float StartDistance, float HalfDistance, float MostHaze)
{
    public HazePose(Haze haze)
        : this(haze.Color, haze.StartDistance, haze.HalfDistance, haze.MostHaze)
    {
    }
}
