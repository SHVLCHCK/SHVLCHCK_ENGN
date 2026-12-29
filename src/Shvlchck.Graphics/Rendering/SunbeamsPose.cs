// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What the beams of light were like when the game gave them to the frame.</summary>
internal readonly record struct SunbeamsPose(float Strength, float Reach, float TowardLight, float Dust, float Seconds)
{
    public SunbeamsPose(Sunbeams beams)
        : this(beams.Strength, beams.Reach, beams.TowardLight, beams.Dust, beams.Seconds)
    {
    }
}
