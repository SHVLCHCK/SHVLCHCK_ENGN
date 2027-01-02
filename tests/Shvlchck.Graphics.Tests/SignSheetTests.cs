// 270102_code
// 270102_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

[Collection(GraphicsCard.CollectionName)]
public sealed class SignSheetTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const string Square = "M 20 20 L 80 20 L 80 80 L 20 80 Z";

    private readonly TemporaryFolder folder = new();

    public override void Dispose()
    {
        folder.Dispose();
        base.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((SignsFile.Format.CreateSchema(), "schemas/signs.schema.json"));
    }

    [Theory]
    [InlineData("M 20 20 L 80 20 L 80 80 L 20 80 Z")]
    [InlineData("M 20 20 H 80 V 80 H 20 Z")]
    [InlineData("M20,20 80,20 80,80 20,80Z")]
    [InlineData("M 20 20 Q 50 20 80 20 L 80 80 C 60 80 40 80 20 80 Z")]
    public void AnOutlineIsDrawnInItsColor(string outline)
    {
        using SignSheet signs = Load($$"""{ "sign": { "shapes": ["{{outline}}"] } }""", Device);

        Frame.Draw(signs.CreateSprite("sign", Size) with { Tint = Orange });
        Image picture = Draw();

        PictureAssert.AssertColor(Orange, picture, Middle, Middle);
        PictureAssert.AssertColor(Orange, picture, 16, 16);
        PictureAssert.AssertColor(Color.Black, picture, 8, 8);
    }

    [Fact]
    public void AHoleIsEmptyAndAnInlayFillsAPartOfItAgain()
    {
        using SignSheet signs = Load(
            """{ "sign": { "shapes": ["M 0 0 H 100 V 100 H 0 Z"], "holes": ["M 20 20 H 80 V 80 H 20 Z"], "inlays": ["M 40 40 H 60 V 60 H 40 Z"] } }""", Device);

        Frame.Draw(signs.CreateSprite("sign", Size));
        Image picture = Draw();

        PictureAssert.AssertColor(Color.White, picture, 6, Middle);
        PictureAssert.AssertColor(Color.Black, picture, 19, Middle);
        PictureAssert.AssertColor(Color.White, picture, Middle, Middle);
    }

    [Theory]
    [InlineData("L 20 20", "begins with M")]
    [InlineData("M 20 20 A 5 5", "'A'")]
    [InlineData("M 20 20 L 80 Z", "number is missing")]
    [InlineData("", "empty")]
    public void AWrongOutlineIsExplained(string outline, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Load($$"""{ "sign": { "shapes": ["{{outline}}"] } }"""));

        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
        Assert.Contains("sign", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANameThatDoesNotExistIsExplained()
    {
        using SignSheet signs = Load($$"""{ "flame": { "shapes": ["{{Square}}"] } }""");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => signs.FindRegion("flam"));

        Assert.Equal(GraphicsErrorCodes.WrongSign, exception.Code);
        Assert.Contains("flame", exception.Message, StringComparison.Ordinal);
        Assert.True(signs.Has("flame"));
        Assert.False(signs.Has("flam"));
    }

    private SignSheet Load(string signs, GraphicsDevice? graphics = null)
    {
        File.WriteAllText(Path.Combine(folder.FullPath, "signs.json"), $$"""{ "formatVersion": 1, "signs": {{signs}} }""");
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return SignSheet.Load(data, "signs.json", graphics);
    }
}
