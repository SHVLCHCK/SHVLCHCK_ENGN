// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>A thing of the file, with the size of its picture worked out.</summary>
internal sealed class ReadyThing
{
    private readonly PixelRegion[] frames;
    private readonly float secondsPerFrame;

    /// <param name="thing">What the file says about it.</param>
    /// <param name="fileSize">The size of its file, for a thing that is the whole file.</param>
    public ReadyThing(PaintedThing thing, (int Width, int Height) fileSize)
    {
        Thing = thing;
        frames = thing.Frames is null
            ? [new PixelRegion(0, 0, fileSize.Width, fileSize.Height)]
            : [.. thing.Frames.Select(part => part.Pixels)];
        secondsPerFrame = thing.SecondsPerFrame ?? 1f;
    }

    public PaintedThing Thing { get; }

    public int Width => frames[0].Width;

    public int Height => frames[0].Height;

    /// <summary>Finds the part of the file that shows at a time.</summary>
    public PixelRegion GetFrame(double seconds)
    {
        return frames[(int)(seconds / secondsPerFrame % frames.Length)];
    }
}
