// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What is usual for one <see cref="FallingKind"/>.</summary>
/// <param name="Speed">How fast it falls, in units for each second.</param>
/// <param name="CarriedByWind">How much of the speed of the wind it takes on.</param>
/// <param name="Radius">Half of how wide it is.</param>
/// <param name="Sway">How far it sways to each side.</param>
/// <param name="Count">How many there are at once when the most falls.</param>
/// <param name="Color">Its color and how much it hides.</param>
internal readonly record struct FallingLook(float Speed, float CarriedByWind, float Radius, float Sway, int Count, Color Color)
{
    public static FallingLook Of(FallingKind kind)
    {
        return kind switch
        {
            FallingKind.Hail => new FallingLook(13f, 0.35f, 0.011f, 0f, 16_000, new Color(0.9f, 0.94f, 0.98f, 0.95f)),
            FallingKind.Snow => new FallingLook(1.3f, 0.9f, 0.017f, 0.16f, 40_000, new Color(0.97f, 0.98f, 1f, 0.95f)),
            FallingKind.Ash => new FallingLook(0.75f, 0.9f, 0.018f, 0.22f, 22_000, new Color(0.24f, 0.23f, 0.23f, 0.95f)),
            _ => new FallingLook(8.5f, 0.6f, 0.0032f, 0f, 40_000, new Color(0.8f, 0.86f, 0.93f, 0.42f)),
        };
    }
}
