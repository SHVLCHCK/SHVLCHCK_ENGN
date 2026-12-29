// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A bad signal: rows slip to the side, colors come apart, and some blocks are wrong. It gets worse and better again.</summary>
/// <remarks>It changes six times in one second at most, so that it never flashes more than three times.</remarks>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct BrokenSignal(float Strength)
{
    /// <summary>Gets how far the rows slip, from 0 to 1.</summary>
    public float Slip { get; init; } = 0.6f;

    /// <summary>Gets how far the colors come apart, from 0 to 1.</summary>
    public float Fringes { get; init; } = 0.5f;

    /// <summary>Gets how many blocks are wrong, from 0 to 1.</summary>
    public float Blocks { get; init; } = 0.5f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Slip, nameof(Slip));
        NumberCheck.ThrowIfNotPart(Fringes, nameof(Fringes));
        NumberCheck.ThrowIfNotPart(Blocks, nameof(Blocks));
    }
}
