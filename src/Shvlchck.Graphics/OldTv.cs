// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>The screen of an old TV or of a machine in an arcade.</summary>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct OldTv(float Strength)
{
    /// <summary>Gets how curved the screen is, from 0 for flat to 1.</summary>
    public float Curve { get; init; } = 0.5f;

    /// <summary>Gets how dark the lines between the rows are, from 0 to 1.</summary>
    public float Lines { get; init; } = 0.5f;

    /// <summary>Gets how many rows there are. A small window shows fewer, because each of them needs two pixels. It goes from 60 to 540.</summary>
    public int LineCount { get; init; } = 240;

    /// <summary>Gets how soft the picture is, from 0 for sharp to 1.</summary>
    public float Softness { get; init; } = 0.5f;

    /// <summary>Gets how clearly the red, green and blue stripes of the screen are seen, from 0 to 1.</summary>
    public float Stripes { get; init; } = 0.4f;

    /// <summary>Gets how dark the edge of the screen is, from 0 to 1.</summary>
    public float DarkEdge { get; init; } = 0.5f;

    /// <summary>Gets how clearly a slightly brighter band moves down the screen, from 0 to 1.</summary>
    public float Band { get; init; } = 0.4f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Curve, nameof(Curve));
        NumberCheck.ThrowIfNotPart(Lines, nameof(Lines));
        NumberCheck.ThrowIfOutside(LineCount, 60f, 540f, nameof(LineCount));
        NumberCheck.ThrowIfNotPart(Softness, nameof(Softness));
        NumberCheck.ThrowIfNotPart(Stripes, nameof(Stripes));
        NumberCheck.ThrowIfNotPart(DarkEdge, nameof(DarkEdge));
        NumberCheck.ThrowIfNotPart(Band, nameof(Band));
    }
}
