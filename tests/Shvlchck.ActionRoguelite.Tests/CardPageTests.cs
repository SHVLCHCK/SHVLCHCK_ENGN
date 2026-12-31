// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Menus;

namespace Shvlchck.ActionRoguelite.Tests;

public sealed class CardPageTests
{
    private readonly MenuStyle style;
    private readonly CardsLook look;

    public CardPageTests()
    {
        using GameData data = TestRoom.OpenGame();
        style = data.Read(MenusFile.FileName, MenusFile.Format).Style;
        look = data.Read(UpgradeLookFile.FileName, UpgradeLookFile.Format).Cards;
    }

    [Fact]
    public void KeysGoAroundAndTakeTheSelectedCard()
    {
        CardPage page = Open(3);
        Assert.Equal(1, page.Selected);
        page.Step(new MenuInput { IsRightPressed = true });
        page.Step(new MenuInput { IsRightPressed = true });
        Assert.Equal((0, true), (page.Selected, page.HasSelectionChanged));
        page.Step(new MenuInput { IsLeftPressed = true });
        Assert.Equal(2, page.Step(new MenuInput { IsSelectPressed = true }));
    }

    /// <summary>Whoever still swings when the page opens must not take a card by mistake.</summary>
    [Fact]
    public void APressRightAfterItOpensTakesNothing()
    {
        CardPage page = new(new UpgradeChoice(["a", "b", "c"], IsFromChest: false), style, look, TestRoom.StepsPerSecond);
        Assert.Null(page.Step(new MenuInput { IsSelectPressed = true }));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryCardCanBeClickedAndAllFitOnTheScreen(int count)
    {
        for (int card = 0; card < count; card++)
        {
            CardPage page = Open(count);
            MenuBox box = page.GetCard(card);
            Assert.InRange(box.Left, 0f, style.DesignWidth - box.Width);
            Assert.InRange(box.Top, 0f, style.DesignHeight - box.Height);
            ScreenSize screen = new((int)style.DesignWidth, (int)style.DesignHeight);
            Vector2 middle = new(box.Left + (box.Width / 2f), box.Top + (box.Height / 2f));
            Assert.Equal(card, page.Step(new MenuInput { IsClickPressed = true, Pointer = middle, ScreenSize = screen }));
        }
    }

    [Fact]
    public void AMouseThatLiesStillLeavesTheSelectionToTheKeys()
    {
        CardPage page = Open(3);
        MenuBox box = page.GetCard(0);
        MenuInput still = new()
        {
            Pointer = new Vector2(box.Left + 20f, box.Top + 60f), ScreenSize = new ScreenSize((int)style.DesignWidth, (int)style.DesignHeight),
        };
        page.Step(still);
        Assert.Equal(0, page.Selected);
        page.Step(still with { IsRightPressed = true });
        page.Step(still);
        Assert.Equal(1, page.Selected);
    }

    private CardPage Open(int count)
    {
        CardPage page = new(new UpgradeChoice([.. Enumerable.Range(0, count).Select(card => $"card {card}")], IsFromChest: false), style, look, TestRoom.StepsPerSecond);

        while (!page.CanChoose)
        {
            page.Step(default);
        }

        return page;
    }
}
