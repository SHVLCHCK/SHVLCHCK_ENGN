// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One lamp in space for WorldLighting.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LampLight
{
    /// <summary>Below this, the edge of a cone would be sharper than one pixel can show, and its numbers would get too large.</summary>
    private const float SmallestConeEdge = 0.0005f;

    public Vector3 Position;

    /// <summary>How much of its reach one unit of the world is.</summary>
    public float PartOfReach;

    /// <summary>The red, green and blue light at the lamp, on the linear scale.</summary>
    public Vector3 Light;

    /// <summary>
    /// With <see cref="ConeOffset"/>, it turns the cosine of the angle from the middle of the cone into 0 at its edge and 1 where it is
    /// brightest. A lamp that shines to all sides has 0 here and an offset of 1.
    /// </summary>
    public float ConeScale;
    public Vector3 Direction;
    public float ConeOffset;

    /// <param name="lamp">The lamp.</param>
    /// <param name="weight">How much of its light the picture shows, from 0 to 1.</param>
    public static LampLight From(in Lamp lamp, float weight)
    {
        LampLight light = new()
        {
            Position = lamp.Position,
            PartOfReach = 1f / lamp.Reach,
            Light = ColorScale.ToLinear(lamp.Color) * (lamp.Strength * weight),
            ConeOffset = 1f,
        };

        if (lamp.IsCone)
        {
            light.LimitToCone(lamp);
        }

        return light;
    }

    private void LimitToCone(in Lamp lamp)
    {
        float halfAngle = float.DegreesToRadians(lamp.ConeDegrees / 2f);
        float edge = MathF.Cos(halfAngle);
        float brightest = MathF.Cos(halfAngle * (1f - lamp.ConeSoftness));

        Direction = Vector3.Normalize(lamp.Direction);
        ConeScale = 1f / MathF.Max(brightest - edge, SmallestConeEdge);
        ConeOffset = -edge * ConeScale;
    }
}
