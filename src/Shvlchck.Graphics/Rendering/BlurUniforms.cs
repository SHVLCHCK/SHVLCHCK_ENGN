// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One direction of a blur for Blur.frag.hlsl. The fields are in the same order there.</summary>
/// <param name="Step">The way to the next pixel, where the whole picture is 1.</param>
/// <param name="Reach">How many pixels the blur reaches to each side.</param>
/// <param name="Unused">The graphics card wants each group of four numbers to be complete.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct BlurUniforms(Vector2 Step, float Reach, float Unused = 0f);
