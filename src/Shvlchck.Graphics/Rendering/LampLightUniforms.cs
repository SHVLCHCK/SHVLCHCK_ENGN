// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The light on a picture with its lamps, for WorldLighting.hlsli. The fields are in the same order there.</summary>
/// <remarks>Shaders without lamps read only the first part, so a picture without them gives only that one to the graphics card.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct LampLightUniforms
{
    public LightUniforms Light;
    public float LampCount;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector3 Unused;

    public LampLights Lamps;
}

/// <summary>Places for all lamps of a picture.</summary>
[InlineArray(Lamp.MostInSpace)]
internal struct LampLights
{
    private LampLight first;
}
