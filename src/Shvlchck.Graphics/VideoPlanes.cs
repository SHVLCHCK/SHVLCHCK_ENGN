// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>One picture of a video as decoders make them: how bright each pixel is, and two colors with a quarter as many pixels.</summary>
/// <param name="size">The size in pixels. Both numbers are even.</param>
/// <param name="brightness">The rows of the brightness from the top, one after the other.</param>
/// <param name="blue">The same for how blue it is, with half as many pixels in each direction.</param>
/// <param name="red">The same for how red it is.</param>
internal readonly ref struct VideoPlanes(ScreenSize size, ReadOnlySpan<byte> brightness, ReadOnlySpan<byte> blue, ReadOnlySpan<byte> red)
{
    public ScreenSize Size { get; } = size;

    public ReadOnlySpan<byte> Brightness { get; } = brightness;

    public ReadOnlySpan<byte> Blue { get; } = blue;

    public ReadOnlySpan<byte> Red { get; } = red;
}
