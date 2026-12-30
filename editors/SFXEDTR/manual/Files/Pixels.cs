// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>A color with 8 bits for each part, as it is in a file.</summary>
internal readonly record struct Rgb(byte Red, byte Green, byte Blue)
{
    public int Sum => Red + Green + Blue;

    /// <summary>Says how different two colors look. Eyes see green best and blue worst.</summary>
    public static int Distance(Rgb one, Rgb other)
    {
        int red = one.Red - other.Red;
        int green = one.Green - other.Green;
        int blue = one.Blue - other.Blue;
        return (red * red * 3) + (green * green * 4) + (blue * blue * 2);
    }

    /// <summary>Gives red for 0, green for 1 and blue for 2.</summary>
    public int GetPart(int part)
    {
        return part == 0 ? Red : part == 1 ? Green : Blue;
    }

    /// <summary>Mixes this color with another one.</summary>
    /// <param name="other">The other one.</param>
    /// <param name="share">How much of the other one there is, from 0 to 1.</param>
    public Rgb Mix(Rgb other, float share)
    {
        return new Rgb(MixPart(Red, other.Red), MixPart(Green, other.Green), MixPart(Blue, other.Blue));

        byte MixPart(byte from, byte to)
        {
            return (byte)MathF.Round(from + ((to - from) * share));
        }
    }
}

/// <summary>A picture without see-through places, which can be cut, made smaller and drawn on.</summary>
internal sealed class Pixels(int width, int height)
{
    private readonly Rgb[] colors = new Rgb[width * height];

    public int Width { get; } = width;

    public int Height { get; } = height;

    /// <summary>All colors, in rows from the top.</summary>
    public Span<Rgb> Colors => colors;

    public ref Rgb this[int x, int y] => ref colors[(y * Width) + x];

    public static Pixels From(Image image)
    {
        const int BytesPerPixel = 4;
        Pixels pixels = new(image.Width, image.Height);
        ReadOnlySpan<byte> bytes = image.Pixels;

        for (int index = 0; index < pixels.colors.Length; index++)
        {
            pixels.colors[index] = MemoryMarshal.Read<Rgb>(bytes.Slice(index * BytesPerPixel, 3));
        }

        return pixels;
    }

    /// <summary>Cuts out a part. What is outside the picture is left out.</summary>
    public Pixels Cut(Cutout cutout)
    {
        int left = Math.Clamp(cutout.Left, 0, Width - 1);
        int top = Math.Clamp(cutout.Top, 0, Height - 1);
        Pixels cut = new(Math.Clamp(cutout.Width, 1, Width - left), Math.Clamp(cutout.Height, 1, Height - top));

        for (int y = 0; y < cut.Height; y++)
        {
            colors.AsSpan(((y + top) * Width) + left, cut.Width).CopyTo(cut.colors.AsSpan(y * cut.Width));
        }

        return cut;
    }

    /// <summary>Makes the picture smaller. Each new pixel is the average of what it covers.</summary>
    /// <param name="share">How wide it is then, compared with now, up to 1.</param>
    public Pixels Shrink(float share)
    {
        if (share >= 1f)
        {
            return this;
        }

        Pixels small = new(Math.Max(1, (int)MathF.Round(Width * share)), Math.Max(1, (int)MathF.Round(Height * share)));
        float stepX = (float)Width / small.Width;
        float stepY = (float)Height / small.Height;

        Parallel.For(0, small.Height, y =>
        {
            for (int x = 0; x < small.Width; x++)
            {
                small[x, y] = FindAverage(x * stepX, (x + 1) * stepX, y * stepY, (y + 1) * stepY);
            }
        });

        return small;
    }

    /// <summary>Puts another picture onto this one.</summary>
    public void Paste(Pixels other, int left, int top)
    {
        for (int y = 0; y < Math.Min(other.Height, Height - top); y++)
        {
            other.colors.AsSpan(y * other.Width, Math.Min(other.Width, Width - left)).CopyTo(colors.AsSpan(((y + top) * Width) + left));
        }
    }

    private Rgb FindAverage(float left, float right, float top, float bottom)
    {
        float red = 0f;
        float green = 0f;
        float blue = 0f;
        float all = 0f;

        for (int y = (int)top; y < Math.Min(Height, (int)MathF.Ceiling(bottom)); y++)
        {
            float high = MathF.Min(bottom, y + 1) - MathF.Max(top, y);

            for (int x = (int)left; x < Math.Min(Width, (int)MathF.Ceiling(right)); x++)
            {
                float covered = high * (MathF.Min(right, x + 1) - MathF.Max(left, x));
                Rgb color = colors[(y * Width) + x];
                red += color.Red * covered;
                green += color.Green * covered;
                blue += color.Blue * covered;
                all += covered;
            }
        }

        return new Rgb((byte)MathF.Round(red / all), (byte)MathF.Round(green / all), (byte)MathF.Round(blue / all));
    }
}

/// <summary>A part of a picture, in pixels.</summary>
internal readonly record struct Cutout(int Left, int Top, int Width, int Height);
