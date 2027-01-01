// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Makes a picture of the library out of sheets with movements.</summary>
internal static class MotionSheets
{
    private const int PixelArtTile = 32;

    /// <param name="sheets">The sheets, by what their file names have after the name of the picture.</param>
    /// <param name="paths">The paths of the picture.</param>
    /// <param name="shows">The movement whose first picture stands for it.</param>
    /// <param name="pixelsPerTile">How many pixels are as wide as a tile.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no such movement.</exception>
    public static DrawnPicture Create(IReadOnlyDictionary<string, MotionSheet> sheets, RecipePaths paths, string? shows, int pixelsPerTile = PixelArtTile)
    {
        MotionSheet? shownSheet = sheets.Values.FirstOrDefault(sheet => sheet.Motions.Any(motion => motion.Name == shows));

        if (shownSheet is null)
        {
            throw new ShvlchckException(
                LibraryPictures.ErrorCode,
                $"'shows' on the card is '{shows}', but there is no such movement. The movements are "
                    + $"{string.Join(", ", sheets.Values.SelectMany(sheet => sheet.Motions).Select(motion => motion.Name))}.");
        }

        return new DrawnPicture(
            sheets.ToDictionary(pair => pair.Key, pair => pair.Value.Picture),
            sheets.ToDictionary(
                pair => pair.Key, pair => AnimationText.Write(pair.Value, paths.GetSheet(pair.Key), RecipePaths.AnimationsSchema, pixelsPerTile)),
            new PictureSize { Width = shownSheet.Frame.Width, Height = shownSheet.Frame.Height },
            CutFirstPicture(shownSheet, shows!));
    }

    private static Image CutFirstPicture(MotionSheet sheet, string motionName)
    {
        FrameSize frame = sheet.Frame;
        int cell = sheet.Motions.Single(motion => motion.Name == motionName).Cells[0];
        int columns = sheet.Picture.Width / frame.Width;
        return Images.Cut(
            sheet.Picture, new ImageArea(cell % columns * frame.Width, cell / columns * frame.Height, frame.Width, frame.Height));
    }
}
