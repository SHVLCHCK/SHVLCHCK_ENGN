// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.LevelPlans;
using Shvlchck.Menus;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>The page with the map: choosing a number with keys, a gamepad, typed digits and the mouse.</summary>
public sealed class NightPageTests
{
    private static readonly ScreenSize Screen = new(1280, 720);

    [Fact]
    public void UpAndDownChangeADigitAndLeftAndRightChooseIt()
    {
        NightPage page = Create(4711);
        Assert.Equal([0, 4, 7, 1, 1], page.Digits);

        page.Step(new MenuInput { IsUpPressed = true }, null);
        page.Step(new MenuInput { IsLeftPressed = true }, null);
        page.Step(new MenuInput { IsDownPressed = true }, null);
        page.Step(new MenuInput { IsDownPressed = true }, null);

        Assert.Equal(4792, page.Number);
        Assert.Equal(4792, page.Plan!.Number);
        page.Step(new MenuInput { IsRightPressed = true }, null);
        page.Step(new MenuInput { IsRightPressed = true }, null);
        Assert.Equal(0, page.SelectedDigit);
    }

    [Fact]
    public void ATypedNumberComesInFromTheRight()
    {
        NightPage page = Create(9999);

        foreach (int digit in new[] { 0, 4, 7, 1, 1 })
        {
            page.Step(default, digit);
        }

        Assert.Equal(4711, page.Number);
    }

    [Fact]
    public void OnlyANumberWithANightCanBePlayed()
    {
        NightPage page = Create(1);
        Assert.Equal(1, page.Step(new MenuInput { IsSelectPressed = true }, null).NightToPlay);

        page.Step(new MenuInput { IsDownPressed = true }, null);

        Assert.Equal((0, null), (page.Number, page.Plan));
        Assert.Null(page.Step(new MenuInput { IsSelectPressed = true }, null).NightToPlay);
        Assert.False(page.Step(new MenuInput { IsSelectPressed = true }, null).IsLeaving);
    }

    [Fact]
    public void TheMouseChangesDigitsAndPressesTheButtons()
    {
        NightPage page = Create(4711);
        MenuBox hundreds = page.GetDigitBox(2);

        page.Step(Click(new Vector2(hundreds.Center.X, hundreds.Top + 5f)), null);
        Assert.Equal((4811, 2), (page.Number, page.SelectedDigit));
        page.Step(Click(new Vector2(hundreds.Center.X, hundreds.Bottom - 5f)), null);
        page.Step(Click(new Vector2(hundreds.Center.X, hundreds.Bottom - 5f)), null);
        Assert.Equal(4611, page.Number);

        Assert.Equal(4611, page.Step(Click(page.GetButton(0).Center), null).NightToPlay);
        Assert.True(page.Step(Click(page.GetButton(1).Center), null).IsLeaving);
    }

    [Fact]
    public void InAPauseItOnlyShowsTheNightThatGoesOn()
    {
        NightPage page = Create(4711, SavedNight.Begin(4711));

        NightPageResponse response = page.Step(new MenuInput { IsUpPressed = true }, 5);
        Assert.Equal((4711, false, null), (page.Number, response.IsLeaving, response.NightToPlay));

        response = page.Step(new MenuInput { IsSelectPressed = true }, null);
        Assert.Equal((true, null), (response.IsLeaving, response.NightToPlay));
    }

    /// <summary>No sign may cover another one, and everything has to be on the page.</summary>
    [Fact]
    public void EveryPlaceHasItsOwnSpotOnTheMap()
    {
        using GameData data = TestRoom.OpenGame();
        NightPageLook look = data.Read(NightLookFile.FileName, NightLookFile.Format).Page;
        MenuBox area = new(look.Map[0], look.Map[1], look.Map[2], look.Map[3]);
        LevelPlan plan = TestRoom.LoadTunnels(data).MakePlan(4711);
        LevelPlanMap map = new(plan);
        Vector2[] spots = [.. plan.Places.Select(place => new Vector2(area.Left, area.Top) + (map.Find(place) * new Vector2(area.Width, area.Height)))];

        for (int first = 0; first < spots.Length; first++)
        {
            Assert.InRange(spots[first].X, area.Left + (look.SignSize / 2f), area.Right - (look.SignSize / 2f));
            Assert.InRange(spots[first].Y, area.Top + (look.SignSize / 2f), area.Bottom - (look.SignSize / 2f));

            for (int second = first + 1; second < spots.Length; second++)
            {
                Assert.True(Vector2.Distance(spots[first], spots[second]) > look.SignSize, $"Places {first} and {second} cover each other.");
            }
        }

        Assert.All(plan.Places, place => Assert.All(place.LeadsTo, next => Assert.True(spots[next].X > spots[place.Number].X)));
    }

    private static MenuInput Click(Vector2 place)
    {
        return new MenuInput { IsClickPressed = true, Pointer = place, ScreenSize = Screen };
    }

    private static NightPage Create(int number, SavedNight? current = null)
    {
        using GameData data = TestRoom.OpenGame();
        MenuStyle style = data.Read(MenusFile.FileName, MenusFile.Format).Style;
        return new NightPage(TestRoom.LoadTunnels(data), style, data.Read(NightLookFile.FileName, NightLookFile.Format).Page, number, current);
    }
}
