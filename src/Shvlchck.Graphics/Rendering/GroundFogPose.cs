// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a fog on the ground was like when the game gave it to the frame. Without a color, it has that of the horizon.</summary>
internal readonly record struct GroundFogPose(
    Color? Color, float Top, float FadeHeight, float HalfDistance, float Strength, float Lumps, float LumpSize, Vector2 Offset)
{
    public GroundFogPose(GroundFog fog)
        : this(fog.Color, fog.Top, fog.FadeHeight, fog.HalfDistance, fog.Strength, fog.Lumps, fog.LumpSize, fog.Offset)
    {
    }
}
