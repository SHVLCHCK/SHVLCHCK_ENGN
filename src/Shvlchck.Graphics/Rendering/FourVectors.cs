// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Four groups of four numbers in a row, as an array in a <c>cbuffer</c> has them.</summary>
[InlineArray(4)]
internal struct FourVectors
{
    private Vector4 first;
}
