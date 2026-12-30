// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How light falls on copies, grass and flags, for Foliage.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FoliageLightUniforms
{
    /// <summary>1 when a light shines on it, and 0 when it has its own colors.</summary>
    public float HasLight;

    /// <summary>How much light comes through from the other side.</summary>
    public float LightFromBehind;

    /// <summary>1 for cloth, whose other side faces the other way.</summary>
    public float ShowsBothSides;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;
}
