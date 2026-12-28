// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics;

/// <summary>How a <see cref="Painting"/> or a <see cref="Ribbon"/> is drawn: soft like a photo, with hard edges like a cartoon, or in pixel art.</summary>
/// <param name="ColorSteps">How many colors it has from one end to the other, or 0 for as many as there are.</param>
/// <param name="HasHardEdges">Whether its edge is sharp.</param>
/// <param name="Outline">How wide the dark line at the edge of a cloud is, as a part of its size, or 0 for none.</param>
/// <param name="PixelSize">
/// How large a pixel of the art is, in units of the world, or 0 for none. With 16 pixels in a unit, this is 1/16.
/// </param>
public readonly record struct PaintingLook(int ColorSteps = 0, bool HasHardEdges = false, float Outline = 0f, float PixelSize = 0f)
{
    internal void ThrowIfImpossible()
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ColorSteps);
        NumberCheck.ThrowIfNotPart(Outline, nameof(Outline));
        NumberCheck.ThrowIfBelowZero(PixelSize, nameof(PixelSize));
    }
}
