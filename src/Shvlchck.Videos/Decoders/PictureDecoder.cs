// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Videos.Mp4;

namespace Shvlchck.Videos.Decoders;

/// <summary>Turns AV1 into pictures.</summary>
/// <remarks>
/// It works on several pictures at the same time, so the first one comes out only after a few went in. For each compressed picture, call
/// <see cref="Load"/>, and then <see cref="Push"/> and <see cref="TryTake"/> in turns until all of it is pushed. At the end, call
/// <see cref="TryTake"/> until there are no more.
/// </remarks>
internal sealed unsafe class PictureDecoder : IDisposable
{
    /// <summary>With more threads, only the memory grows. A picture of the intro is far from filling them.</summary>
    private const int MostThreads = 8;

    private Dav1dContext* context;

    /// <summary>What was loaded and not taken by the decoder yet.</summary>
    private Dav1dData waiting;

    public PictureDecoder()
    {
        if (Dav1d.GetVersion() >> 16 != Dav1d.MajorVersion)
        {
            throw new ShvlchckException(
                VideoErrorCodes.DecodersMissing, "The library dav1d is a version that the engine was not made for. Download the decoders again.");
        }

        Dav1dSettings settings;
        Dav1d.FillInSettings(&settings);
        settings.ThreadCount = Math.Min(Environment.ProcessorCount, MostThreads);
        Dav1dContext* opened;
        ThrowIfFailed(Dav1d.Open(&opened, &settings));
        context = opened;
    }

    /// <summary>Copies one compressed picture for the decoder.</summary>
    /// <param name="bytes">The picture.</param>
    /// <param name="start">When it is shown, in any unit.</param>
    public void Load(ReadOnlySpan<byte> bytes, long start)
    {
        fixed (Dav1dData* data = &waiting)
        {
            byte* memory = Dav1d.CreateData(data, (nuint)bytes.Length);

            if (memory == null)
            {
                throw new InsufficientMemoryException("There is no memory left for a video.");
            }

            bytes.CopyTo(new Span<byte>(memory, bytes.Length));
            data->Notes.Start = start;
        }
    }

    /// <summary>Gives the decoder what was loaded.</summary>
    /// <returns>Whether it took all of it. If not, take a picture and call this again.</returns>
    public bool Push()
    {
        fixed (Dav1dData* data = &waiting)
        {
            int result = Dav1d.SendData(context, data);

            if (result != Dav1d.TryAgain)
            {
                ThrowIfFailed(result);
            }

            return data->Length == 0;
        }
    }

    /// <summary>Copies the next finished picture, if there is one.</summary>
    /// <param name="target">Where it goes.</param>
    /// <param name="start">What <see cref="Load"/> was told about this picture.</param>
    public bool TryTake(VideoPicture target, out long start)
    {
        Dav1dPicture picture = default;
        int result = Dav1d.GetPicture(context, &picture);
        start = picture.Notes.Start;

        if (result == Dav1d.TryAgain)
        {
            return false;
        }

        ThrowIfFailed(result);

        try
        {
            Copy(picture, target);
            return true;
        }
        finally
        {
            Dav1d.ReleasePicture(&picture);
        }
    }

    public void Dispose()
    {
        if (context == null)
        {
            return;
        }

        fixed (Dav1dData* data = &waiting)
        {
            Dav1d.ReleaseData(data);
        }

        fixed (Dav1dContext** closing = &context)
        {
            // This also sets it to null.
            Dav1d.Close(closing);
        }
    }

    private static void Copy(in Dav1dPicture picture, VideoPicture target)
    {
        if (picture.Width != target.Width
            || picture.Height != target.Height
            || picture.Layout != Dav1dLayout.HalfInBothDirections
            || picture.BitsPerValue != 8)
        {
            throw Mp4Box.CreateError("Its pictures are of another kind than the file says, or have more than 8 bits for each color.");
        }

        CopyRows(picture.Brightness, picture.BrightnessStride, target.Brightness, target.Width);
        CopyRows(picture.Blue, picture.ColorStride, target.Blue, target.Width / 2);
        CopyRows(picture.Red, picture.ColorStride, target.Red, target.Width / 2);
    }

    private static void CopyRows(byte* source, nint stride, Span<byte> target, int width)
    {
        for (; target.Length > 0; target = target[width..])
        {
            new ReadOnlySpan<byte>(source, width).CopyTo(target);
            source += stride;
        }
    }

    private static void ThrowIfFailed(int result)
    {
        if (result < 0)
        {
            throw Mp4Box.CreateError($"Its pictures are damaged (dav1d says {result}).");
        }
    }
}
