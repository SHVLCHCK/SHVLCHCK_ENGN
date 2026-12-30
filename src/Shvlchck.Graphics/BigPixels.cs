// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>Shows the picture with fewer and larger pixels.</summary>
/// <param name="Strength">How far the pixels have grown, from 0 for those of the screen to 1 for those of <see cref="Height"/>.</param>
public readonly record struct BigPixels(float Strength)
{
    /// <summary>Gets how many pixels are above each other, from 8 to 1080.</summary>
    public int Height { get; init; } = 180;

    /// <summary>Gets how many steps of brightness red, green and blue have, from 2 to 64, or 0 for all of them. A few look like an old game.</summary>
    public int ColorSteps { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfOutside(Height, 8f, 1080f, nameof(Height));
        NumberCheck.ThrowIfOutside(ColorSteps, 0f, 64f, nameof(ColorSteps));

        if (ColorSteps == 1)
        {
            throw new ArgumentOutOfRangeException(nameof(ColorSteps), "With only 1 step, everything would be black. Take 2 or more, or 0 for all colors.");
        }
    }
}
