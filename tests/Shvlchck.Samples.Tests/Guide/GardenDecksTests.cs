// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardCollections;
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about looking for cards and building decks.</summary>
public sealed class GardenDecksTests : IDisposable
{
    private readonly GuideGameData folder = new("card-match");
    private readonly PlayerFiles playerFiles = PlayerFiles.InMemory();
    private readonly GardenDecks page;

    public GardenDecksTests()
    {
        page = new GardenDecks(folder.Data, playerFiles);
        page.Step(Vector2.Zero);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePlayerFindsACard()
    {
        Assert.Equal((7, 4, 2), (page.Found.Count, page.Grid.Columns, page.Grid.RowCount));
        page.Look("creature", "swift");
        Assert.Equal("Angry Bee", Assert.Single(page.Found).Title);
    }

    [Fact]
    public void ADeckIsBuiltFilledAndFoundAgain()
    {
        page.BeginDeck("Busy Garden");
        page.Click(page.Grid.GetPose(1).Position);
        Assert.Equal((1, false), (page.Draft.CardCount, page.Draft.IsReady));
        Assert.Equal(new DeckMistake(DeckMistakeKind.TooFewCards, null, 1), Assert.Single(page.Draft.Mistakes));

        page.FillTheRest();
        Assert.True(page.Draft.IsReady);

        ShelfDeck again = new GardenDecks(folder.Data, playerFiles).Shelf.Decks[0];
        Assert.Equal(("Busy Garden 2", true, true), (again.Deck.Title, again.IsOwn, again.IsReady));

        // One press takes back everything that was filled in.
        Assert.True(page.Draft.Undo());
        Assert.Equal(1, page.Draft.CardCount);
    }
}
