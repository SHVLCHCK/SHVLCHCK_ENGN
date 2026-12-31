// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Videos.Decoders;
using Shvlchck.Videos.Mp4;

namespace Shvlchck.Videos;

/// <summary>Decodes a video on a thread of its own, a few pictures ahead of the one that is shown.</summary>
/// <remarks>All members are for one other thread, which shows the pictures. That thread never waits here.</remarks>
internal sealed class VideoStream : IPictureSource, IDisposable
{
    /// <summary>How many pictures are ready at most, which is a tenth of a second. Each of them has 3 MB.</summary>
    private const int MostPictures = 6;

    /// <summary>How often the decoder may neither take nor give anything, one time after the other.</summary>
    private const int MostFailures = 3;

    /// <summary>How long to wait for the end of the thread, which takes a few milliseconds.</summary>
    private static readonly TimeSpan LongestGoodbye = TimeSpan.FromSeconds(1);

    private readonly string name;
    private readonly byte[] file;
    private readonly Mp4File index;
    private readonly Thread thread;

    /// <summary>Protects everything below. Its two threads wake each other up with it.</summary>
    private readonly object access = new();

    private readonly Queue<VideoPicture> ready = [];
    private readonly Stack<VideoPicture> free = [];
    private VideoSound? sound;
    private Exception? failure;
    private bool hasDecodedAll;
    private bool isStopping;

    /// <summary>Reads the index of a video and starts to decode it.</summary>
    /// <param name="name">What error messages and tests call it.</param>
    /// <param name="file">The whole .mp4 file.</param>
    /// <exception cref="ShvlchckException">The file is damaged, or is another kind of video.</exception>
    public VideoStream(string name, byte[] file)
    {
        this.name = name;
        this.file = file;
        index = Mp4File.Read(file);
        ThrowIfSizeIsWrong(index.Pictures);

        for (int count = 0; count < MostPictures; count++)
        {
            free.Push(new VideoPicture(index.Pictures.Width, index.Pictures.Height));
        }

        thread = new Thread(Decode) { Name = "Video", IsBackground = true };
        thread.Start();
    }

    /// <summary>How long the video is, which is the longer one of its pictures and its sound.</summary>
    public double Seconds => Math.Max(index.Pictures.Seconds, index.Sound.Seconds);

    /// <summary>How large each picture is, in pixels.</summary>
    public ScreenSize PictureSize => new(index.Pictures.Width, index.Pictures.Height);

    /// <summary>How long one picture is shown.</summary>
    public double SecondsPerPicture => index.Pictures.Seconds / Math.Max(index.Pictures.Samples.Count, 1);

    /// <summary>The sound, or null as long as it is not decoded. It is always there before the first picture.</summary>
    public VideoSound? Sound
    {
        get
        {
            lock (access)
            {
                return sound;
            }
        }
    }

    /// <summary>Whether all pictures were taken.</summary>
    public bool IsFinished
    {
        get
        {
            lock (access)
            {
                return hasDecodedAll && ready.Count == 0;
            }
        }
    }

    /// <summary>Gives the next picture without taking it, or null when none is ready.</summary>
    /// <exception cref="InvalidOperationException">Decoding failed. The reason is inside.</exception>
    public VideoPicture? Peek()
    {
        lock (access)
        {
            if (ready.TryPeek(out VideoPicture? picture))
            {
                return picture;
            }

            return failure is null ? null : throw new InvalidOperationException(failure.Message, failure);
        }
    }

    /// <summary>Takes the picture that <see cref="Peek"/> gave. Give it back with <see cref="Return"/>.</summary>
    public VideoPicture Take()
    {
        lock (access)
        {
            return ready.Dequeue();
        }
    }

    /// <summary>Lets the decoder use the memory of a picture again.</summary>
    public void Return(VideoPicture picture)
    {
        lock (access)
        {
            free.Push(picture);
            Monitor.Pulse(access);
        }
    }

    public void Dispose()
    {
        lock (access)
        {
            isStopping = true;
            Monitor.Pulse(access);
        }

        // If a decoder should ever hang, the program goes on without it. The thread ends with the program.
        thread.Join(LongestGoodbye);
    }

    private static void ThrowIfSizeIsWrong(Mp4Track pictures)
    {
        const int LargestSide = 4096;

        if (pictures.Width is <= 0 or > LargestSide || pictures.Height is <= 0 or > LargestSide || (pictures.Width | pictures.Height) % 2 != 0)
        {
            throw Mp4Box.CreateError(
                $"Its pictures are {pictures.Width} by {pictures.Height}. Both must be even numbers up to {LargestSide}.");
        }
    }

    /// <summary>The whole work of the thread. An error waits for the other thread, because one that leaves a thread ends the program.</summary>
    private void Decode()
    {
        try
        {
            VideoSound decodedSound = new(name, SoundDecoder.Decode(file, index.Sound));

            lock (access)
            {
                sound = decodedSound;
            }

            DecodePictures();
        }
        catch (Exception exception)
        {
            lock (access)
            {
                failure = exception;
            }
        }
    }

    private void DecodePictures()
    {
        using PictureDecoder decoder = new();
        VideoPicture? target = WaitForFreePicture();

        foreach (Mp4Sample sample in index.Pictures.Samples)
        {
            decoder.Load(file.AsSpan(sample.Offset, sample.Length), sample.Start);
            PushAll(decoder, ref target);

            if (target is null)
            {
                return;
            }
        }

        while (target is not null && TakeInto(decoder, ref target))
        {
        }

        lock (access)
        {
            hasDecodedAll = true;
        }
    }

    /// <summary>Gives the decoder all of what was loaded, and takes the pictures that come out on the way.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <param name="target">Free memory. It becomes null when the video is stopped.</param>
    private void PushAll(PictureDecoder decoder, ref VideoPicture? target)
    {
        int failures = 0;
        bool isPushed = false;

        while (!isPushed && target is not null)
        {
            isPushed = decoder.Push();
            bool isTaken = TakeInto(decoder, ref target);

            // It can take nothing once, when it still has the end of the part before. After that, there is always room.
            failures = isPushed || isTaken ? 0 : failures + 1;

            if (failures > MostFailures)
            {
                throw Mp4Box.CreateError("Its pictures are damaged, so the decoder takes no more of them.");
            }
        }
    }

    /// <summary>Puts the next finished picture among those that are ready, and finds free memory for the one after it.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <param name="target">Free memory. It becomes null when the video is stopped.</param>
    private bool TakeInto(PictureDecoder decoder, ref VideoPicture? target)
    {
        if (!decoder.TryTake(target!, out long start))
        {
            return false;
        }

        target!.Seconds = (double)(start - index.Pictures.FirstShown) / index.Pictures.UnitsPerSecond;

        lock (access)
        {
            ready.Enqueue(target);
        }

        target = WaitForFreePicture();
        return true;
    }

    /// <summary>Waits until there is memory for one more picture, or gives null when the video is stopped.</summary>
    private VideoPicture? WaitForFreePicture()
    {
        lock (access)
        {
            while (free.Count == 0 && !isStopping)
            {
                Monitor.Wait(access);
            }

            return isStopping ? null : free.Pop();
        }
    }
}
