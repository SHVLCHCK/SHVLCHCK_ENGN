// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Breaking;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How the pieces of a whole picture fall, for PicturePiece.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PicturePiecesUniforms
{
    /// <summary>How much later the farthest piece begins to fall than the one at the hit.</summary>
    private const float LongestWait = 0.32f;

    /// <summary>The same as in <see cref="ChangeUniforms.Moment"/>.</summary>
    public Vector4 Moment;
    public Vector4 Hit;

    /// <summary>The middle of each piece, how far its farthest corner is away, and when it begins to fall.</summary>
    public PieceNumbers Shapes;

    /// <summary>The axis around which each piece turns, and how fast.</summary>
    public PieceNumbers Turns;

    /// <param name="pattern">The pieces of a picture with a height of 1.</param>
    /// <param name="moment">What <see cref="ChangeUniforms.Moment"/> has.</param>
    public static PicturePiecesUniforms From(BreakPattern pattern, Vector4 moment)
    {
        PicturePiecesUniforms uniforms = new() { Moment = moment, Hit = new Vector4(pattern.Hit, 0f, 0f) };
        Span<Vector4> shapes = uniforms.Shapes;
        Span<Vector4> turns = uniforms.Turns;
        BreakChance dice = new(pattern.Chance + 0.5f);
        float farthest = pattern.Size.Length() / 2f;

        for (int piece = 0; piece < pattern.Count; piece++)
        {
            Vector2 center = pattern.GetCenter(piece);
            float wait = LongestWait * MathF.Min(Vector2.Distance(center, pattern.Hit) / farthest, 1f);
            shapes[piece] = new Vector4(center, pattern.GetArea(piece) > 0f ? pattern.GetReach(piece) : 0f, wait + (0.06f * dice.Next()));

            Vector2 away = center - pattern.Hit;
            Vector3 axis = Vector3.Normalize(new Vector3(-away.Y + dice.Next() - 0.5f, away.X + dice.Next() - 0.5f, 0.3f * (dice.Next() - 0.5f)));
            turns[piece] = new Vector4(axis, 2f + (4f * dice.Next()));
        }

        return uniforms;
    }

    /// <summary>Four numbers for each piece.</summary>
    [InlineArray(BreakPattern.MostPieces)]
    internal struct PieceNumbers
    {
        private Vector4 first;
    }
}
