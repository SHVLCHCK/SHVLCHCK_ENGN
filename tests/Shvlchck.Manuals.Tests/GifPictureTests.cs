// 261229_code
// 261229_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Manuals.Tests;

public sealed class GifPictureTests
{
    /// <summary>Two by two pixels: red, green, blue and one that is not painted, and behind it a second picture.</summary>
    private static readonly byte[] Small =
    [
        .. "GIF89a"u8, 2, 0, 2, 0, 0x81, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0, 255, 9, 9, 9,
        0x21, 0xFF, 1, 7, 0,
        0x21, 0xF9, 4, 1, 5, 0, 3, 0,
        0x2C, 0, 0, 0, 0, 2, 0, 2, 0, 0, 2, 3, 0x44, 0x34, 0x05, 0,
        0x2C, 0, 0, 0, 0, 2, 0, 2, 0, 0, 2, 3, 0x44, 0x34, 0x05, 0,
        0x3B,
    ];

    [Fact]
    public void TheFirstPictureHasItsColors()
    {
        PicturePixels picture = GifPicture.Read(Small);

        Assert.Equal((2, 2), (picture.Width, picture.Height));
        Assert.Equal([255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 0, 0, 0, 0], picture.Values);
    }

    [Fact]
    public void OnlyTheFirstPictureIsKept()
    {
        byte[] kept = GifPicture.KeepFirst(Small);

        Assert.Equal(Small.Length - 5 - 16, kept.Length);
        Assert.Equal(GifPicture.Read(Small).Values, GifPicture.Read(kept).Values);
    }

    [Fact]
    public void ADamagedFileIsRefused()
    {
        for (int length = 0; length < Small.Length - 18; length++)
        {
            byte[] part = Small[..length];
            Assert.Throws<InvalidDataException>(() => GifPicture.Read(part));
        }
    }

    /// <summary>Real animations have thousands of codes, which the small one above does not try.</summary>
    [Fact]
    public void EveryAnimationOfTheManualsCanBeRead()
    {
        string[] paths = Directory.GetFiles(Path.Combine(SavedSchema.FindRepository(), "editors", "SFXEDTR", "docs"), "*.gif", SearchOption.AllDirectories);

        Assert.NotEmpty(paths);
        Assert.All(paths, path =>
        {
            byte[] kept = GifPicture.KeepFirst(File.ReadAllBytes(path));
            PicturePixels picture = GifPicture.Read(kept);
            Assert.True(kept.Length < new FileInfo(path).Length / 2);
            Assert.Equal(PictureFile.ReadSize(kept)!.Width, picture.Width);
            Assert.True(picture.Values.Where((_, index) => index % 4 == 3).All(alpha => alpha == 255), path);
        });
    }
}
