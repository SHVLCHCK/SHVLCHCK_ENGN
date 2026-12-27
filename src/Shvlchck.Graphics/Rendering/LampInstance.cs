// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One lamp in the form that Lamp.vert.hlsl reads. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LampInstance
{
    public Vector3 Center;

    /// <summary>How far the light reaches to the side and up, in units of the world.</summary>
    public Vector2 Reach;

    /// <summary>The red, green and blue light in the middle, on the linear scale.</summary>
    public Vector3 Light;

    public static LampInstance Create(in Lamp lamp)
    {
        lamp.ThrowIfImpossible();

        return new LampInstance
        {
            Center = lamp.Position,
            Reach = new Vector2(lamp.Reach, lamp.Reach * lamp.HeightForWidth),
            Light = ColorScale.ToLinear(lamp.Color) * lamp.Strength,
        };
    }
}
