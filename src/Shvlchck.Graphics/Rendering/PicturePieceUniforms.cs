// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Which places belong to a piece of a whole picture, for PicturePiece.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PicturePieceUniforms
{
    /// <summary>The same as in <see cref="ChangeUniforms.Moment"/>.</summary>
    public Vector4 Moment;

    /// <summary>How many pieces there are.</summary>
    public Vector4 Count;
    public Vector4 EdgeColor;
    public GuiseUniforms.PieceSeeds Seeds;

    /// <param name="pattern">The pieces.</param>
    /// <param name="change">What the change is like.</param>
    public static PicturePieceUniforms From(BreakPattern pattern, in ChangeUniforms change)
    {
        PicturePieceUniforms uniforms = new()
        {
            Moment = change.Moment,
            Count = new Vector4(pattern.Count, 0f, 0f, 0f),
            EdgeColor = change.HotColor with { W = change.HotColor.W * MathF.Min(change.Form.Z * 2f, 1f) },
        };
        pattern.Seeds.CopyTo(MemoryMarshal.CreateSpan(
            ref Unsafe.As<GuiseUniforms.PieceSeeds, Vector2>(ref uniforms.Seeds), BreakPattern.MostPieces));
        return uniforms;
    }
}
