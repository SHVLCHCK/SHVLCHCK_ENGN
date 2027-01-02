// 270101_code
// 270101_documentation
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.PictureLibrary.Pages;

/// <summary>Makes the small image that shows a picture on the page.</summary>
internal static class PreviewImage
{
    /// <summary>No image is wider or higher than this, so four of them fit beside each other.</summary>
    private const int MostPixels = 200;

    /// <summary>Small pixel art becomes larger, but not beyond this.</summary>
    private const int EnlargedPixels = 160;

    private const int MostTimesLarger = 4;

    /// <param name="shown">What shows the picture, in its own size.</param>
    /// <param name="style">The style. Only pixel art is made larger, because only its dots stay sharp.</param>
    public static Image Create(Image shown, PictureStyle style)
    {
        Image image = Images.Trim(shown);
        int longest = Math.Max(image.Width, image.Height);

        if (longest > MostPixels)
        {
            return Images.Shrink(image, (longest + MostPixels - 1) / MostPixels);
        }

        int timesLarger = Math.Min(EnlargedPixels / longest, MostTimesLarger);
        return style == PictureStyle.PixelArt && timesLarger > 1 ? Images.Enlarge(image, timesLarger) : image;
    }
}
