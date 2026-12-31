// 261230_code
// 261230_documentation
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Videos.Decoders;

namespace Shvlchck.Videos.Tests;

/// <summary>Compares the declarations with the header files of dav1d 1.6, because a wrong place would read somebody else's memory.</summary>
public sealed class DecoderLayoutTests
{
    [Fact]
    public void DataHasTheLayoutOfDav1d()
    {
        Assert.Equal(72, Marshal.SizeOf<Dav1dData>());
        Assert.Equal(24, (int)Marshal.OffsetOf<Dav1dData>(nameof(Dav1dData.Notes)));
        Assert.Equal(48, Marshal.SizeOf<Dav1dNotes>());
    }

    [Fact]
    public void PicturesHaveTheLayoutOfDav1d()
    {
        Assert.Equal(16, (int)Marshal.OffsetOf<Dav1dPicture>(nameof(Dav1dPicture.Brightness)));
        Assert.Equal(40, (int)Marshal.OffsetOf<Dav1dPicture>(nameof(Dav1dPicture.BrightnessStride)));
        Assert.Equal(56, (int)Marshal.OffsetOf<Dav1dPicture>(nameof(Dav1dPicture.Width)));
        Assert.Equal(72, (int)Marshal.OffsetOf<Dav1dPicture>(nameof(Dav1dPicture.Notes)));

        // The real ones have 272 and at most 144 bytes. dav1d writes all of them.
        Assert.True(Marshal.SizeOf<Dav1dPicture>() >= 272);
        Assert.True(Marshal.SizeOf<Dav1dSettings>() >= 144);
    }

    [Fact]
    public void MissingDecodersSayHowToGetThem()
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => DecoderFolder.Use(Path.Combine(AppContext.BaseDirectory, "none")));
        Assert.Equal(VideoErrorCodes.DecodersMissing, exception.Code);
        Assert.Contains("decoders", exception.Message, StringComparison.Ordinal);
    }
}
