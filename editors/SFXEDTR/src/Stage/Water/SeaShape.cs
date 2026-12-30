// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>An open sea with a buoy and a small boat. It has no ground.</summary>
internal static class SeaShape
{
    private const float HalfSize = 15f;

    public static WaterPlaceShape Create()
    {
        return new WaterPlaceShape
        {
            IsWater = _ => true,
            Corner = new Vector2(-HalfSize),
            Size = new Vector2(HalfSize * 2f),
            Floats =
            [
                FloatingShapes.CreateBuoy() with { Start = new Vector3(2.6f, 0f, 0.6f), AnchorLength = 1.2f },
                FloatingShapes.CreateBoat() with { Start = new Vector3(-3.4f, 0f, -2.2f), Degrees = 28f, AnchorLength = 2f },
            ],
        };
    }
}
