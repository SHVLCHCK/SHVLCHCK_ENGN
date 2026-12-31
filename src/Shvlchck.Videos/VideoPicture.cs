// 261230_code
// 261230_documentation
namespace Shvlchck.Videos;

/// <summary>One decoded picture. Its memory is used again and again, because a picture is large and there are 60 in a second.</summary>
/// <remarks>
/// The brightness has every pixel, and the two colors have a quarter as many. The graphics card turns them into red, green and blue.
/// </remarks>
internal sealed class VideoPicture
{
    /// <param name="width">The width in pixels, which is even.</param>
    /// <param name="height">The height in pixels, which is even.</param>
    public VideoPicture(int width, int height)
    {
        Width = width;
        Height = height;
        Brightness = new byte[width * height];
        Blue = new byte[width / 2 * (height / 2)];
        Red = new byte[Blue.Length];
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>When it is shown, in seconds from the beginning of the video.</summary>
    public double Seconds { get; set; }

    /// <summary>How bright each pixel is, row by row from the top, from 16 for black to 235 for white.</summary>
    public byte[] Brightness { get; }

    /// <summary>How much bluer than gray each group of four pixels is. 128 is gray.</summary>
    public byte[] Blue { get; }

    /// <summary>How much redder than gray each group of four pixels is. 128 is gray.</summary>
    public byte[] Red { get; }
}
