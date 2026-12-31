// 261230_code
// 261230_documentation
using System.Diagnostics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;
using Shvlchck.Videos.Mp4;

namespace Shvlchck.Videos.Tests;

/// <summary>Decodes the real videos with the real decoders.</summary>
public sealed class VideoStreamTests
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(60);

    public VideoStreamTests()
    {
        IntroVideos.UseDecodersOrSkip();
    }

    [Theory]
    [InlineData(IntroVideos.Full, 900, 720_896)]
    [InlineData(IntroVideos.Short, 240, 192_896)]
    public void AllPicturesAndSamplesComeOut(string fileName, int pictureCount, int samplesPerChannel)
    {
        using VideoStream video = new(fileName, IntroVideos.Read(fileName));
        List<double> times = [];

        while (TakeNext(video) is VideoPicture picture)
        {
            times.Add(picture.Seconds);
            video.Return(picture);
        }

        Assert.Equal(pictureCount, times.Count);
        Assert.All(times.Index(), entry => Assert.Equal(entry.Index / 60.0, entry.Item, precision: 9));
        Assert.Equal(1.0 / 60.0, video.SecondsPerPicture, precision: 9);
        Assert.Equal((double)samplesPerChannel / 48_000, video.Sound!.Seconds, precision: 9);
        Assert.Equal(video.Sound.Seconds, video.Seconds, precision: 9);
    }

    [Fact]
    public void TheSoundIsHeardInTheVideo()
    {
        using VideoStream video = new("short", IntroVideos.Read(IntroVideos.Short));
        TakeNext(video);
        VideoSound sound = video.Sound!;
        float loudest = 0f;

        while (sound.PlayedSeconds < sound.Seconds)
        {
            ReadOnlySpan<float> samples = sound.NextSamples;

            foreach (float sample in samples)
            {
                loudest = Math.Max(loudest, Math.Abs(sample));
            }

            sound.MoveOn(samples.Length / 2);
        }

        Assert.InRange(loudest, 0.05f, 1.5f);

        // After the end it goes on in silence, because the pictures can be longer.
        Assert.False(sound.NextSamples.ContainsAnyExcept(0f));
    }

    [Fact]
    public void DecodingIsFasterThanTheVideo()
    {
        long start = Stopwatch.GetTimestamp();
        using VideoStream video = new("short", IntroVideos.Read(IntroVideos.Short));

        while (TakeNext(video) is VideoPicture picture)
        {
            video.Return(picture);
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"4 seconds took {Stopwatch.GetElapsedTime(start).TotalSeconds:0.00}.");
        Assert.True(Stopwatch.GetElapsedTime(start).TotalSeconds < video.Seconds);
    }

    [Fact]
    public void AVideoCanBeStoppedAtAnyTime()
    {
        byte[] file = IntroVideos.Read(IntroVideos.Short);

        for (int pictureCount = 0; pictureCount < 12; pictureCount++)
        {
            using VideoStream video = new("short", file);

            for (int count = 0; count < pictureCount; count++)
            {
                // Nothing is given back, so the decoder can be waiting for free memory when it is stopped.
                Assert.True(count >= 6 || TakeNext(video) is not null);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DamagedContentsNeverDoMoreThanAnError(bool isPicture)
    {
        byte[] original = IntroVideos.Read(IntroVideos.Short);
        Mp4File index = Mp4File.Read(original);
        Random random = new(113);

        for (int round = 0; round < 12; round++)
        {
            byte[] file = [.. original];

            foreach (Mp4Sample sample in (isPicture ? index.Pictures : index.Sound).Samples)
            {
                if (random.Next(4) == 0)
                {
                    random.NextBytes(file.AsSpan(sample.Offset, sample.Length));
                }
            }

            using VideoStream video = new("damaged", file);

            try
            {
                while (TakeNext(video) is VideoPicture picture)
                {
                    video.Return(picture);
                }
            }
            catch (InvalidOperationException exception)
            {
                Assert.Equal(VideoErrorCodes.UnreadableVideo, Assert.IsType<ShvlchckException>(exception.InnerException).Code);
            }
        }
    }

    /// <summary>Waits for the next picture, or gives null after the last one.</summary>
    private static VideoPicture? TakeNext(VideoStream video)
    {
        long start = Stopwatch.GetTimestamp();

        while (!video.IsFinished)
        {
            if (video.Peek() is not null)
            {
                return video.Take();
            }

            Assert.True(Stopwatch.GetElapsedTime(start) < LongestWait, "No picture came.");
            Thread.Sleep(1);
        }

        return null;
    }
}
