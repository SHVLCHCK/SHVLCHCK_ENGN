// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>Puts the parts of a JPG picture together to pixels.</summary>
/// <remarks>
/// Most files keep the color in half the size, because people see it less sharply than the brightness. The color between two
/// samples is mixed softly, so that no steps show at the edges of things.
/// </remarks>
internal static class JpgPainter
{
    private const int FractionBits = 16;
    private const int Half = 1 << (FractionBits - 1);

    /// <summary>A color part of this value adds no color.</summary>
    private const int MiddleSample = 128;

    // How much the two parts for the color add to red, green and blue, from the JFIF standard, times 65536.
    private const int RedFromSecond = 91881;
    private const int GreenFromFirst = -22554;
    private const int GreenFromSecond = -46802;
    private const int BlueFromFirst = 116130;

    public static Image Paint(JpgFrame frame, bool hasRedGreenBlue)
    {
        Image image = new(frame.Width, frame.Height);
        byte[][] rows = [.. frame.Components.Select(_ => new byte[frame.Width])];
        int rowLength = image.Width * Image.BytesPerPixel;

        for (int y = 0; y < image.Height; y++)
        {
            for (int index = 0; index < rows.Length; index++)
            {
                FillRow(frame, frame.Components[index], y, rows[index]);
            }

            Span<byte> pixels = image.Pixels.Slice(y * rowLength, rowLength);

            if (rows.Length == 1)
            {
                PaintRow(rows[0], rows[0], rows[0], pixels);
            }
            else if (hasRedGreenBlue)
            {
                PaintRow(rows[0], rows[1], rows[2], pixels);
            }
            else
            {
                PaintMixedRow(rows[0], rows[1], rows[2], pixels);
            }
        }

        return image;
    }

    /// <summary>Gives a row of one part in the full width of the picture.</summary>
    private static void FillRow(JpgFrame frame, JpgComponent component, int y, Span<byte> target)
    {
        bool isHalfWide = component.SamplingX * 2 == frame.LargestSamplingX;
        bool isHalfHigh = component.SamplingY * 2 == frame.LargestSamplingY;
        int row = y * component.SamplingY / frame.LargestSamplingY;
        ReadOnlySpan<byte> samples = component.GetRow(row);

        // The nearer one of two rows counts three times as much as the other one.
        ReadOnlySpan<byte> otherSamples = isHalfHigh ? component.GetRow((y & 1) == 0 ? row - 1 : row + 1) : samples;

        if (isHalfWide)
        {
            FillFromHalf(samples, otherSamples, target);
            return;
        }

        for (int x = 0; x < target.Length; x++)
        {
            int column = x * component.SamplingX / frame.LargestSamplingX;
            target[x] = (byte)(((samples[column] * 3) + otherSamples[column] + 2) >> 2);
        }
    }

    private static void FillFromHalf(ReadOnlySpan<byte> samples, ReadOnlySpan<byte> otherSamples, Span<byte> target)
    {
        int before = (samples[0] * 3) + otherSamples[0];
        int here = before;

        for (int column = 0; column < samples.Length; column++)
        {
            int nextColumn = Math.Min(column + 1, samples.Length - 1);
            int after = (samples[nextColumn] * 3) + otherSamples[nextColumn];
            int x = column * 2;
            target[x] = (byte)(((here * 3) + before + 8) >> 4);

            if (x + 1 < target.Length)
            {
                target[x + 1] = (byte)(((here * 3) + after + 8) >> 4);
            }

            before = here;
            here = after;
        }
    }

    private static void PaintRow(ReadOnlySpan<byte> red, ReadOnlySpan<byte> green, ReadOnlySpan<byte> blue, Span<byte> pixels)
    {
        for (int x = 0; x < red.Length; x++)
        {
            WritePixel(pixels, x, red[x], green[x], blue[x]);
        }
    }

    private static void PaintMixedRow(ReadOnlySpan<byte> brightness, ReadOnlySpan<byte> firstColor, ReadOnlySpan<byte> secondColor, Span<byte> pixels)
    {
        for (int x = 0; x < brightness.Length; x++)
        {
            int light = (brightness[x] << FractionBits) + Half;
            int first = firstColor[x] - MiddleSample;
            int second = secondColor[x] - MiddleSample;
            WritePixel(
                pixels,
                x,
                Limit((light + (second * RedFromSecond)) >> FractionBits),
                Limit((light + (first * GreenFromFirst) + (second * GreenFromSecond)) >> FractionBits),
                Limit((light + (first * BlueFromFirst)) >> FractionBits));
        }
    }

    private static void WritePixel(Span<byte> pixels, int x, byte red, byte green, byte blue)
    {
        Span<byte> pixel = pixels.Slice(x * Image.BytesPerPixel, Image.BytesPerPixel);
        pixel[3] = byte.MaxValue;
        pixel[2] = blue;
        pixel[1] = green;
        pixel[0] = red;
    }

    private static byte Limit(int value)
    {
        return (byte)Math.Clamp(value, byte.MinValue, byte.MaxValue);
    }
}
