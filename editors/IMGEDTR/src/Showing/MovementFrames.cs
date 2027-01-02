// 270101_code
// 270101_documentation
using Shvlchck.Animation;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>
/// The frames of one movement, cut out of a sheet that can have thousands. Only these go to the graphics card, and the sheet can be forgotten.
/// </summary>
/// <param name="Strip">The picture with the frames.</param>
/// <param name="Frames">Where each frame of the movement is in it, in the order in which they show.</param>
/// <param name="Still">Where the frame is that shows while nothing moves.</param>
/// <param name="Ground">How far the feet are below the upper edge of a frame, in pixels.</param>
/// <param name="FramesPerSecond">How fast it is.</param>
/// <param name="Repeats">Whether it goes on without an end.</param>
/// <param name="PixelsPerTile">How many pixels are as wide as a tile of a map.</param>
internal sealed record MovementFrames(
    Image Strip, IReadOnlyList<PixelRegion> Frames, PixelRegion Still, float Ground, float FramesPerSecond, bool Repeats, float PixelsPerTile)
{
    /// <summary>Somebody who walks at no usual speed in the file goes this far in a second, in tiles.</summary>
    private const float UsualTilesPerSecond = 3f;

    private const int StripWidth = 2048;

    /// <param name="sheet">The sheet.</param>
    /// <param name="name">The movement.</param>
    /// <param name="still">The movement whose first frame shows while nothing moves.</param>
    /// <param name="isTrimmed">Whether the empty space around all frames is cut away. Without it, every movement of a sheet has the same size.</param>
    public static MovementFrames Cut(AnimationSheet sheet, string name, string still, bool isTrimmed)
    {
        SpriteAnimation movement = sheet[name];
        int stillCell = sheet[still].GetCell(0);
        int[] order = [.. Enumerable.Range(0, movement.FrameCount).Select(movement.GetCell)];
        int[] cells = [.. order.Append(stillCell).Distinct()];
        ImageArea part = isTrimmed ? FindUsedPart(sheet, cells) : GetWholeFrame(sheet);
        (Image strip, IReadOnlyList<ImageArea> areas) = Images.Lay([.. cells.Select(cell => CutFrame(sheet, cell, part))], StripWidth);
        Dictionary<int, PixelRegion> places = cells.Zip(areas).ToDictionary(
            pair => pair.First, pair => new PixelRegion(pair.Second.X, pair.Second.Y, pair.Second.Width, pair.Second.Height));

        float tilesPerSecond = movement.UsualUnitsPerSecond > 0f ? movement.UsualUnitsPerSecond : UsualTilesPerSecond;
        float framesPerSecond = movement.FramesPerSecond ?? (movement.FramesPerUnit!.Value * tilesPerSecond);
        return new MovementFrames(
            strip, [.. order.Select(cell => places[cell])], places[stillCell], sheet.Origin.Y - part.Y, framesPerSecond, movement.Repeats, sheet.PixelsPerUnit);
    }

    private static ImageArea GetWholeFrame(AnimationSheet sheet)
    {
        PixelRegion frame = sheet.GetFrame(0);
        return new ImageArea(0, 0, frame.Width, frame.Height);
    }

    private static Image CutFrame(AnimationSheet sheet, int cell, ImageArea part)
    {
        PixelRegion frame = sheet.GetFrame(cell);
        return Images.Cut(sheet.Picture, part with { X = frame.X + part.X, Y = frame.Y + part.Y });
    }

    /// <summary>Finds the part of a frame in which at least one of some frames has something.</summary>
    private static ImageArea FindUsedPart(AnimationSheet sheet, IReadOnlyList<int> cells)
    {
        ImageArea whole = GetWholeFrame(sheet);
        (int left, int top, int right, int bottom) = (whole.Width, whole.Height, 0, 0);

        foreach (PixelRegion frame in cells.Select(sheet.GetFrame))
        {
            for (int y = 0; y < whole.Height; y++)
            {
                for (int x = 0; x < whole.Width; x++)
                {
                    if (sheet.Picture.GetPixel(frame.X + x, frame.Y + y).Alpha > 0f)
                    {
                        (left, top) = (Math.Min(left, x), Math.Min(top, y));
                        (right, bottom) = (Math.Max(right, x + 1), Math.Max(bottom, y + 1));
                    }
                }
            }
        }

        return right == 0 ? whole : new ImageArea(left, top, right - left, bottom - top);
    }
}
