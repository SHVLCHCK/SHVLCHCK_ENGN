// 261229_code
// 261229_documentation
using Shvlchck.Cli.Manuals;
using Shvlchck.Graphics;

namespace Shvlchck.Cli.Tests.Manuals;

public sealed class PictureFileTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void APngSaysItsSize()
    {
        AssertPicture(new Image(300, 7).ToPng(), 300, 7, "image/png");
    }

    [Fact]
    public void AGifSaysItsSize()
    {
        AssertPicture([.. "GIF89a"u8, 0x2C, 0x01, 0x07, 0x00, 0, 0, 0], 300, 7, "image/gif");
    }

    /// <summary>The part with the size comes after another part, and a part with a table looks nearly the same.</summary>
    [Fact]
    public void AJpegSaysItsSize()
    {
        AssertPicture(
            [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 1, 2, 0xFF, 0xC4, 0x00, 0x03, 9, 0xFF, 0xC0, 0x00, 0x08, 8, 0x00, 0x07, 0x01, 0x2C, 3],
            300,
            7,
            "image/jpeg");
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04 })]
    [InlineData(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 })]
    public void AnythingElseIsNoPicture(byte[] content)
    {
        Assert.Null(PictureFile.Read(Write(content)));
    }

    private void AssertPicture(byte[] content, int width, int height, string contentType)
    {
        PictureFile picture = Assert.IsType<PictureFile>(PictureFile.Read(Write(content)));

        Assert.Equal((width, height, contentType), (picture.Width, picture.Height, picture.ContentType));
        Assert.Equal($"data:{contentType};base64,{Convert.ToBase64String(content)}", picture.ToAddress());
    }

    private string Write(byte[] content)
    {
        string path = folder.PathTo("picture");
        File.WriteAllBytes(path, content);
        return path;
    }
}
