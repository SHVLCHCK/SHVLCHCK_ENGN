// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>One piece of a figure that is broken. Draw it with <see cref="Frame.Draw(in BrokenPiece, in Sprite)"/>.</summary>
/// <remarks>
/// Give every sprite of the figure as it was before it broke. The frame moves and turns the part of it that belongs to this piece, and leaves
/// out the rest. For a mesh, there is <see cref="BrokenMesh"/>.
/// </remarks>
/// <param name="Pattern">How the figure is broken.</param>
/// <param name="Index">Which piece it is, from 0 on.</param>
public readonly record struct BrokenPiece(BreakPattern Pattern, int Index)
{
    /// <summary>Gets where the middle of the figure was when it broke.</summary>
    public Vector3 Center { get; init; }

    /// <summary>Gets how far the piece has moved since then.</summary>
    public Vector3 Offset { get; init; }

    /// <summary>Gets how far it has turned around its own middle, in radians and counterclockwise.</summary>
    public float Rotation { get; init; }

    /// <summary>Gets how large it is now, as a part of what it was before. 1 is as large, and 0 is gone.</summary>
    public float Size { get; init; } = 1f;

    /// <summary>Gets how much of its sides can be seen, from 0 for a piece that is still in its place to 1.</summary>
    public float Looseness { get; init; }

    /// <summary>Gets the color of the sides.</summary>
    public Color SideColor { get; init; } = new(0.2f, 0.15f, 0.12f);

    /// <summary>Gets how much the sides give light by itself, from 0 to 1.</summary>
    public float SideHeat { get; init; }

    /// <summary>Gets how it is drawn. The outline makes no difference. On a pixelated texture, it has the pixels of that one.</summary>
    public PaintingLook Look { get; init; }

    internal void ThrowIfImpossible()
    {
        if (Pattern is null)
        {
            throw new ArgumentException("The piece has no pattern. Create it with new BrokenPiece(pattern, index).", nameof(Pattern));
        }

        if (Index < 0 || Index >= Pattern.Count)
        {
            throw new ArgumentException(
                $"The piece has the number {Index}, but the pattern has {Pattern.Count} pieces. Call Pattern.Break before.", nameof(Index));
        }

        NumberCheck.ThrowIfNotFinite(Center, nameof(Center));
        NumberCheck.ThrowIfNotFinite(Offset, nameof(Offset));
        NumberCheck.ThrowIfNotFinite(Rotation, nameof(Rotation));
        NumberCheck.ThrowIfBelowZero(Size, nameof(Size));
        NumberCheck.ThrowIfNotPart(Looseness, nameof(Looseness));
        NumberCheck.ThrowIfNotPart(SideHeat, nameof(SideHeat));
        Look.ThrowIfImpossible();
    }
}
