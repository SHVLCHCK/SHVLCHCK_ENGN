// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>Rain drops on the lens. Some sit there, and others run down and wipe a way through them.</summary>
/// <remarks>Each drop shows the picture behind it upside down, as real ones do.</remarks>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct RainOnLens(float Strength)
{
    /// <summary>Gets how large the drops are. 1 is a normal size. It goes from 0.25 to 4.</summary>
    public float Size { get; init; } = 1f;

    /// <summary>Gets how fast the drops run down. 1 is normal. It goes from 0 to 3.</summary>
    public float Speed { get; init; } = 1f;

    /// <summary>Gets how misty the lens is between the drops, from 0 for clear to 1.</summary>
    public float Mist { get; init; } = 0.5f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfOutside(Size, 0.25f, 4f, nameof(Size));
        NumberCheck.ThrowIfOutside(Speed, 0f, 3f, nameof(Speed));
        NumberCheck.ThrowIfNotPart(Mist, nameof(Mist));
    }
}
