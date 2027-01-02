// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>The size of a picture and its parts, from the header of the file.</summary>
internal sealed class JpgFrame
{
    private const int LengthBeforeComponents = 6;
    private const int LengthOfComponent = 3;

    private JpgFrame(int width, int height, JpgComponent[] components)
    {
        Width = width;
        Height = height;
        Components = components;
        LargestSamplingX = components.Max(component => component.SamplingX);
        LargestSamplingY = components.Max(component => component.SamplingY);
        UnitsX = DivideUp(width, LargestSamplingX * JpgFormat.BlockSize);
        UnitsY = DivideUp(height, LargestSamplingY * JpgFormat.BlockSize);
    }

    public int Width { get; }

    public int Height { get; }

    public JpgComponent[] Components { get; }

    public int LargestSamplingX { get; }

    public int LargestSamplingY { get; }

    /// <summary>Gets how many units there are from left to right. A unit has all blocks that belong to the same place in the picture.</summary>
    public int UnitsX { get; }

    public int UnitsY { get; }

    public long BlockCount => Components.Sum(component => (long)UnitsX * UnitsY * component.SamplingX * component.SamplingY);

    public static JpgFrame Read(ReadOnlySpan<byte> part, JpgErrors errors)
    {
        if (part.Length < LengthBeforeComponents || part.Length < LengthBeforeComponents + (part[5] * LengthOfComponent))
        {
            throw errors.CreateDamaged("its header is too short");
        }

        int height = (part[1] << 8) | part[2];
        int width = (part[3] << 8) | part[4];
        ThrowIfUnknownKind(bits: part[0], componentCount: part[5], errors);

        if (width == 0 || height == 0)
        {
            throw errors.CreateDamaged("its header has no size");
        }

        if (width > Image.LargestSize || height > Image.LargestSize)
        {
            throw errors.Create(
                $"It is {width} x {height} pixels, and the largest size is {Image.LargestSize} x {Image.LargestSize}.", "Make it smaller.");
        }

        JpgComponent[] components = new JpgComponent[part[5]];

        for (int index = 0; index < components.Length; index++)
        {
            components[index] = ReadComponent(part.Slice(LengthBeforeComponents + (index * LengthOfComponent), LengthOfComponent), errors);
        }

        return new JpgFrame(width, height, components);
    }

    private static void ThrowIfUnknownKind(int bits, int componentCount, JpgErrors errors)
    {
        if (bits != 8)
        {
            throw errors.Create($"It has {bits} bits for each color, and the engine reads JPG files with 8.");
        }

        if (componentCount == 4)
        {
            throw errors.Create("It has the four colors of a printer (CMYK).", "Change it to RGB in an image editor, and save it again.");
        }

        if (componentCount is not (1 or 3))
        {
            throw errors.CreateDamaged($"it has {componentCount} parts for its colors instead of 1 or 3");
        }
    }

    private static JpgComponent ReadComponent(ReadOnlySpan<byte> part, JpgErrors errors)
    {
        int samplingX = part[1] >> 4;
        int samplingY = part[1] & 0xF;

        if (samplingX is < 1 or > JpgFormat.LargestSampling || samplingY is < 1 or > JpgFormat.LargestSampling)
        {
            throw errors.CreateDamaged("its header has an impossible number of samples");
        }

        return new JpgComponent(part[0], samplingX, samplingY, stepsIndex: part[2] & 3);
    }

    private static int DivideUp(int number, int divisor)
    {
        return (number + divisor - 1) / divisor;
    }
}
