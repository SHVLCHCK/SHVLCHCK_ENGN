// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>One of the one or three parts of which a picture is put together: its brightness, or one of two parts for the color.</summary>
/// <param name="id">The number with which the file names it.</param>
/// <param name="samplingX">How many blocks it has from left to right in each unit of the file.</param>
/// <param name="samplingY">How many blocks it has from top to bottom in each unit of the file.</param>
/// <param name="stepsIndex">Which table says how large the steps of its numbers are.</param>
internal sealed class JpgComponent(byte id, int samplingX, int samplingY, int stepsIndex)
{
    public byte Id { get; } = id;

    public int SamplingX { get; } = samplingX;

    public int SamplingY { get; } = samplingY;

    public int StepsIndex { get; } = stepsIndex;

    /// <summary>Gets how many samples it really has from left to right. The rest of a row only fills the last blocks.</summary>
    public int Width { get; private set; }

    public int Height { get; private set; }

    public int SamplesPerRow { get; private set; }

    public byte[] Samples { get; private set; } = [];

    /// <summary>Gets or sets whether its samples were in the file.</summary>
    public bool IsRead { get; set; }

    /// <summary>Gets or sets the table for the first number of each block.</summary>
    public JpgCodeTable? FirstCodes { get; set; }

    /// <summary>Gets or sets the table for the other numbers of each block.</summary>
    public JpgCodeTable? OtherCodes { get; set; }

    /// <summary>Gets or sets the first number of the block before, because the file only has the difference.</summary>
    public int FirstNumberBefore { get; set; }

    /// <summary>Makes room for the samples.</summary>
    public void MakeRoom(JpgFrame frame)
    {
        Width = DivideUp(frame.Width * SamplingX, frame.LargestSamplingX);
        Height = DivideUp(frame.Height * SamplingY, frame.LargestSamplingY);
        SamplesPerRow = frame.UnitsX * SamplingX * JpgFormat.BlockSize;
        Samples = new byte[SamplesPerRow * frame.UnitsY * SamplingY * JpgFormat.BlockSize];
    }

    public Span<byte> GetBlock(int blockX, int blockY)
    {
        return Samples.AsSpan(((blockY * SamplesPerRow) + blockX) * JpgFormat.BlockSize);
    }

    /// <summary>Gives a row of samples. Above the first and below the last one, it is that one again.</summary>
    public ReadOnlySpan<byte> GetRow(int row)
    {
        return Samples.AsSpan(Math.Clamp(row, 0, Height - 1) * SamplesPerRow, Width);
    }

    private static int DivideUp(int number, int divisor)
    {
        return (number + divisor - 1) / divisor;
    }
}
