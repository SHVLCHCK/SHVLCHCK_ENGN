// 261230_code
// 261230_documentation
using System.Buffers.Binary;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;
using Shvlchck.Videos.Mp4;

namespace Shvlchck.Videos.Tests;

public sealed class Mp4FileTests
{
    [Theory]
    [InlineData(IntroVideos.Full, 900, 752, 15.0, 720_896)]
    [InlineData(IntroVideos.Short, 240, 202, 4.0, 192_896)]
    public void TheIndexSaysWhatIsInTheVideo(string fileName, int pictureCount, int packetCount, double seconds, long heardSamples)
    {
        Mp4File video = Mp4File.Read(IntroVideos.Read(fileName));

        Assert.Equal((1920, 1080), (video.Pictures.Width, video.Pictures.Height));
        Assert.Equal(pictureCount, video.Pictures.Samples.Count);
        Assert.Equal(seconds, video.Pictures.Seconds, precision: 6);
        Assert.Equal((2, 48_000), (video.Sound.ChannelCount, video.Sound.UnitsPerSecond));
        Assert.Equal(packetCount, video.Sound.Samples.Count);
        Assert.Equal(312, video.Sound.FirstShown);
        Assert.Equal(heardSamples, video.Sound.Length - video.Sound.FirstShown);
    }

    [Fact]
    public void SamplesAreInsideTheFileAndDoNotOverlap()
    {
        byte[] file = IntroVideos.Read(IntroVideos.Short);
        Mp4File video = Mp4File.Read(file);
        int end = 0;

        foreach (Mp4Sample sample in video.Pictures.Samples.Concat(video.Sound.Samples).OrderBy(sample => sample.Offset))
        {
            Assert.True(sample.Offset >= end);
            end = sample.Offset + sample.Length;
        }

        Assert.True(end <= file.Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(6000)]
    [InlineData(1_000_000)]
    [InlineData(2_589_000)]
    public void AFileThatWasCutOffIsRefused(int length)
    {
        AssertIsRefused(IntroVideos.Read(IntroVideos.Short)[..length]);
    }

    [Theory]
    [InlineData("moov")]
    [InlineData("stbl")]
    [InlineData("stsz")]
    [InlineData("av01")]
    [InlineData("Opus")]
    public void AFileWithoutANecessaryPartIsRefused(string name)
    {
        byte[] file = IntroVideos.Read(IntroVideos.Short);
        "none"u8.CopyTo(file.AsSpan(FindLast(file, name)));
        AssertIsRefused(file);
    }

    [Theory]
    [InlineData("stsz", 8)]
    [InlineData("stco", 4)]
    [InlineData("stts", 4)]
    [InlineData("stts", 8)]
    [InlineData("stsc", 4)]
    [InlineData("elst", 4)]
    [InlineData("elst", 12)]
    [InlineData("mdhd", 12)]
    public void AnImpossibleNumberIsRefused(string box, int place)
    {
        byte[] file = IntroVideos.Read(IntroVideos.Short);
        BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(FindLast(file, box) + 4 + place), uint.MaxValue);
        AssertIsRefused(file);
    }

    [Fact]
    public void NoDamageOfTheIndexDoesMoreThanAnError()
    {
        byte[] original = IntroVideos.Read(IntroVideos.Short);
        int index = FindLast(original, "moov");
        Random random = new(113);

        for (int round = 0; round < 2000; round++)
        {
            byte[] file = [.. original];

            for (int count = 0; count < 3; count++)
            {
                file[random.Next(index, file.Length)] = (byte)random.Next(256);
            }

            try
            {
                Mp4File.Read(file);
            }
            catch (ShvlchckException exception)
            {
                Assert.Equal(VideoErrorCodes.UnreadableVideo, exception.Code);
            }
        }
    }

    private static void AssertIsRefused(byte[] file)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Mp4File.Read(file));
        Assert.Equal(VideoErrorCodes.UnreadableVideo, exception.Code);
    }

    /// <summary>The index is at the end of the engine's videos, so the last place with these letters is in it.</summary>
    private static int FindLast(byte[] file, string name)
    {
        return file.AsSpan().LastIndexOf(Encoding.ASCII.GetBytes(name));
    }
}
