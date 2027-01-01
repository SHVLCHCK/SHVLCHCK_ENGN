// 270101_code
// 270101_documentation
using Shvlchck.Manuals;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Panels.Tests;

/// <summary>What our editors share: the bar at the top with the manual, and cards with pictures.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ProgramTests : IDisposable
{
    private readonly TestTool tool;
    private readonly List<ShownCard> cards = [];
    private ProgramBar? bar;
    private bool wantsLicenses;
    private int cardCount;
    private CardSizes sizes;
    private string? clicked;

    public ProgramTests()
    {
        tool = new TestTool(Describe);
        string starter = Path.Combine(SavedSchema.FindRepository(), "games/Starter/src/data");
        ManualPanel manual = new(GameManual.OpenAnyway(FolderManual.Read(starter)), tool.Graphics);
        bar = new ProgramBar(["First", "Second"], [75, 100, 150], manual);
        tool.Play("wait 2 steps");
    }

    public void Dispose()
    {
        tool.Dispose();
    }

    [Fact]
    public void TheBarBeginsWithTheFirstPageAtTheUsualSize()
    {
        Assert.Equal((0, 100, false), (bar!.Page, bar.Zoom, bar.IsManualOpen));
    }

    [Fact]
    public void WithoutTheUsualSizeItBeginsWithTheFirstOne()
    {
        Assert.Equal(150, new ProgramBar(["Only"], [150, 200], bar!.Manual).Zoom);
    }

    [Fact]
    public void APageThatDoesNotExistCannotBeOpened()
    {
        bar!.Page = 1;
        Assert.Throws<ArgumentOutOfRangeException>(() => bar.Page = 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => bar.Page = -1);
        Assert.Equal(1, bar.Page);
    }

    [Fact]
    public void TheBarWorksWithTheKeyboard()
    {
        Assert.True(tool.Screen.GiveKeyboardTo("pages"));
        tool.PressKeys("right");
        Assert.Equal(1, bar!.Page);

        Assert.True(tool.Screen.GiveKeyboardTo("Size##zoom"));
        tool.PressKeys("enter", "down", "enter");
        Assert.Equal(150, bar.Zoom);
    }

    [Fact]
    public void TheButtonsOpenTheManualAndAskForTheLicenses()
    {
        tool.Click("Licenses");
        Assert.True(wantsLicenses);

        tool.Click("Manual");
        Assert.True(bar!.IsManualOpen);

        tool.PressKeys("escape");
        Assert.False(bar.IsManualOpen);

        bar.OpenOrCloseManual();
        Assert.True(bar.IsManualOpen);
        bar.OpenOrCloseManual();
        Assert.False(bar.IsManualOpen);
    }

    [Fact]
    public void CardsFillTheWidthAndBeginANewRow()
    {
        ShowCards(5);

        Assert.True(sizes.Columns > 1);
        Assert.Equal(cards[0].Control.Area.Top, cards[1].Control.Area.Top);
        Assert.Equal(cards[0].Control.Area.Left, cards[sizes.Columns].Control.Area.Left);
        Assert.True(cards[sizes.Columns].Control.Area.Top >= cards[0].Control.Area.Bottom);
        Assert.All(cards, card => Assert.True(card.Picture.Bottom <= card.Texts.Top && card.Texts.Bottom <= card.Control.Area.Bottom));
    }

    [Fact]
    public void ACardSaysWhetherItIsInSight()
    {
        ShowCards(60);

        Assert.True(cards[0].IsVisible);
        Assert.False(cards[^1].IsVisible);

        Assert.True(tool.Screen.GiveKeyboardTo("Card 59"));
        tool.Play("wait 2 steps");
        Assert.False(cards[0].IsVisible);
        Assert.True(cards[^1].IsVisible);
    }

    [Fact]
    public void ACardWorksLikeAButton()
    {
        ShowCards(3);
        tool.Click("Card 1");
        Assert.Equal("Card 1", clicked);

        Assert.True(tool.Screen.GiveKeyboardTo("Card 2"));
        tool.PressKeys("enter");
        Assert.Equal("Card 2", clicked);
    }

    /// <summary>Editors run for hours, so a library that nobody touches must not make the runtime clean up.</summary>
    [Fact]
    public void TheBarAndTheCardsMakeNoGarbage()
    {
        string[] names = [.. Enumerable.Range(0, 20).Select(index => $"Card {index}")];
        using TestTool still = new(screen =>
        {
            screen.TopBar(bar!);
            screen.BeginArea("cards", AreaSide.Rest);
            CardSizes measured = screen.MeasureCards(150f, 0.6f);

            for (int index = 0; index < names.Length; index++)
            {
                screen.Card(names[index], "A note", index, measured, isChosen: index == 1);
            }

            screen.EndArea();
        });
        still.Play("wait 60 steps");

        GarbageCheck.AssertMakesNone(() => still.RunStillSteps(60));
    }

    private void ShowCards(int count)
    {
        cardCount = count;
        tool.Play("wait 2 steps");
    }

    private void Describe(ToolScreen screen)
    {
        if (bar is null)
        {
            return;
        }

        if (bar.IsManualOpen)
        {
            screen.ManualPage(bar);
            return;
        }

        wantsLicenses |= screen.TopBar(bar);

        screen.BeginArea("cards", AreaSide.Rest);
        sizes = screen.MeasureCards(150f, 0.6f);
        cards.Clear();

        for (int index = 0; index < cardCount; index++)
        {
            cards.Add(screen.Card($"Card {index}", "A note", index, sizes, isChosen: index == 1));
            clicked = cards[index].Control.WasClicked ? $"Card {index}" : clicked;
        }

        screen.EndArea();
    }
}
