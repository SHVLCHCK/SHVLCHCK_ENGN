// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardFaces.Tests;

/// <summary>What a card face knows without a graphics card: which parts it has, and whether its texts fit.</summary>
public sealed class CardPainterTests : IDisposable
{
    private readonly TestFaces files = new();

    public void Dispose()
    {
        files.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((CardFacesFile.Format.CreateSchema(), "schemas/card-faces.schema.json"));
    }

    [Fact]
    public void ALongTextGetsSmallerLettersUntilItFits()
    {
        using CardPainter painter = files.Load();
        CardFace little = painter.Create("large", Write("Draw a card."));
        CardFace much = painter.Create("large", Write(string.Concat(Enumerable.Repeat("Whenever you draw a card, heal one. ", 6))));

        Assert.Equal(8f, little.FindLineHeight(CardTextSource.Rules));
        Assert.InRange(much.FindLineHeight(CardTextSource.Rules)!.Value, 4f, 7.9f);
        Assert.Empty(much.TooLongTexts);
    }

    [Fact]
    public void ATextThatCannotFitIsFound()
    {
        using CardPainter painter = files.Load();

        CardFace face = painter.Create("large", Write(string.Concat(Enumerable.Repeat("Whenever you draw a card, heal one. ", 60))));

        Assert.NotEmpty(face.TooLongTexts);
    }

    [Fact]
    public void ATextThatACardDoesNotHaveTakesNoPlace()
    {
        using CardPainter painter = files.Load();

        Assert.Null(painter.Create("large", Write("Draw a card.")).FindLineHeight(CardTextSource.Flavor));
        Assert.Null(painter.Create("small", new CardFaceContent("Wave") { Group = "sea" }).FindLineHeight(CardTextSource.Health));
    }

    [Theory]
    [InlineData("\"look\": \"plate\"", "\"look\": \"plat\"", "plate")]
    [InlineData("\"look\": \"plate\", \"color\": \"plain\"", "\"look\": \"plate\", \"color\": \"plane\"", "plain")]
    [InlineData("\"picture\": {}", "\"picture\": {}, \"relief\": { \"look\": \"plate\", \"color\": \"plain\" }", "exactly one")]
    [InlineData("\"size\": 14, \"leastSize\": 6", "\"size\": 14, \"leastSize\": 16", "leastSize")]
    [InlineData("\"blocks\": [{ \"source\": \"title\", \"color\": \"white\" }]", "\"blocks\": []", "blocks")]
    [InlineData("\"look\": \"crest\", \"color\": \"white\", \"sign\": \"crest\"", "\"look\": \"crest\", \"color\": \"white\"", "needs a sign")]
    public void AMistakeInTheFileIsExplained(string replaced, string by, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => files.Load(graphics: null, replaced, by));

        Assert.Equal(CardFaceErrorCodes.WrongFaces, exception.Code);
        Assert.Contains("faces.json", exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFaceThatDoesNotExistIsExplained()
    {
        using CardPainter painter = files.Load();

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => painter.Create("smal", new CardFaceContent("Wave") { Group = "sea" }));

        Assert.Contains("small", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFrontIsSeenFromAboveAndTheBackAfterTurningOver()
    {
        Vector3 viewer = new(0f, 10f, 0f);
        Pose lying = new(Vector3.Zero, Quaternion.Identity, Scale: 1f);

        Assert.True(CardPainter.IsFrontSeen(lying, viewer));
        Assert.False(CardPainter.IsFrontSeen(lying.TurnOver(), viewer));
        Assert.True(CardPainter.IsFrontSeen(CardPainter.StandUp(Vector3.Zero), new Vector3(0f, 0f, 10f)));
    }

    private static CardFaceContent Write(string rules)
    {
        return new CardFaceContent("Wave") { Group = "sea", Rules = rules };
    }
}
