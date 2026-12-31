// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Menus.Tests;

/// <summary>The page with the best results, with all lists and after a game. At the size of these tests, a pixel is one unit of the menus.</summary>
public sealed class ResultsMenuTests
{
    private static readonly ScreenSize Size = new((int)TestMenus.Style.DesignWidth, (int)TestMenus.Style.DesignHeight);

    /// <summary>The lines are 40 high from 150 on, and 3 of them show.</summary>
    private static readonly ResultsScreen Screen = new()
    {
        Heading = "Results",
        HeadingTop = 10f,
        NameTop = 100f,
        ListTop = 150f,
        VisibleLines = 3,
        RowHeight = 40f,
        RowWidth = 500f,
        PlaceWidth = 60f,
        MessageTop = 280f,
        ButtonTop = 330f,
        NewColor = Color.White,
        Texts = new ResultsTexts
        {
            Place = "{place}.",
            Empty = "None yet",
            Back = "Back",
            GoOn = "Go on",
            NewBest = "{value} is the best",
            NewPlace = "Number {place}",
            NoPlace = "{value} is not enough",
        },
    };

    private static readonly ResultsList Easy = CreateList("Easy", 5);
    private static readonly ResultsList Hard = CreateList("Hard", 2);
    private static readonly ResultsList Empty = CreateList("Never played", 0);

    [Fact]
    public void LeftAndRightGoAroundAllLists()
    {
        ResultsMenu menu = new(Screen, TestMenus.Style, [Easy, Hard, Empty]);
        List<string> names = [];

        for (int press = 0; press < 3; press++)
        {
            Assert.True(Step(menu, new MenuInput { IsRightPressed = true }).HasMoved);
            names.Add(menu.List.Name);
        }

        Assert.Equal(["Hard", "Never played", "Easy"], names);
        Step(menu, new MenuInput { IsLeftPressed = true });
        Assert.Equal(2, menu.Shown);
        Assert.False(Step(menu, new MenuInput { IsDownPressed = true }).HasMoved);
    }

    [Fact]
    public void ALongListScrollsWithKeysAndWheelAndStopsAtItsEnds()
    {
        ResultsMenu menu = new(Screen, TestMenus.Style, [Easy, Hard]);

        Assert.False(Step(menu, new MenuInput { IsUpPressed = true }).HasMoved);
        Assert.True(Step(menu, new MenuInput { IsDownPressed = true }).HasMoved);
        Assert.Equal(1, menu.Lines.FirstVisible);
        Assert.True(Step(menu, default, wheelTurn: -1f).HasMoved);
        Assert.False(Step(menu, default, wheelTurn: -1f).HasMoved);
        Assert.Equal(2, menu.Lines.FirstVisible);
        Assert.True(Step(menu, default, wheelTurn: 1f).HasMoved);
        Assert.Equal(1, menu.Lines.FirstVisible);

        // Another list begins at its top.
        Step(menu, new MenuInput { IsRightPressed = true });
        Assert.Equal(0, menu.Lines.FirstVisible);
    }

    [Fact]
    public void TheMouseReachesTheArrowsAndTheButton()
    {
        ResultsMenu menu = new(Screen, TestMenus.Style, [Easy, Hard]);

        Assert.False(Click(menu, menu.GetArrow(isNext: true).Center).IsLeaving);
        Assert.Equal(1, menu.Shown);
        Click(menu, menu.GetArrow(isNext: false).Center);
        Assert.Equal(0, menu.Shown);
        Assert.Equal(default, Click(menu, menu.GetRow(0).Center));
        Assert.False(Step(menu, new MenuInput { Pointer = menu.Button.Center, HasMouseMoved = true }).IsLeaving);
        Assert.True(Click(menu, menu.Button.Center).IsLeaving);
    }

    [Fact]
    public void SelectBackAndPauseLeaveThePage()
    {
        MenuInput[] ways = [new() { IsSelectPressed = true }, new() { IsBackPressed = true }, new() { IsPausePressed = true }];

        Assert.All(ways, way => Assert.True(Step(new ResultsMenu(Screen, TestMenus.Style, [Easy]), way).IsLeaving));
    }

    [Theory]
    [InlineData(0, "7 points is the best", 0)]
    [InlineData(1, "Number 2", 0)]
    [InlineData(4, "Number 5", 2)]
    [InlineData(null, "7 points is not enough", 0)]
    public void AfterAGameTheNewPlaceIsMarkedAndInView(int? place, string message, int firstVisible)
    {
        ResultsMenu menu = ResultsMenu.AfterGame(Screen, TestMenus.Style, Easy, "7 points", place);

        Assert.Equal((message, "Go on", firstVisible), (menu.Message, menu.ButtonText, menu.Lines.FirstVisible));
        Assert.Equal(place is null ? [] : [place.Value], Enumerable.Range(0, 5).Where(menu.IsNew));
        Assert.False(Step(menu, new MenuInput { IsRightPressed = true }).HasMoved);
        Assert.Equal(place is null ? 1 : Math.Min(firstVisible + 1, 2), ScrollDown(menu));
    }

    [Fact]
    public void WithLargerTextFewerLinesShowAndNothingOverlaps()
    {
        ResultsMenu menu = new(Screen, TestMenus.Style, [Easy], ReadingSize.Largest);

        Assert.InRange(menu.Lines.VisibleLines, 1, 2);
        Assert.True(menu.GetRow(menu.Lines.VisibleLines - 1).Bottom <= Screen.MessageTop);
        Assert.True(menu.Button.Bottom <= TestMenus.Style.DesignHeight);
    }

    [Fact]
    public void PartsThatDoNotFitAreReported()
    {
        ResultsScreen[] wrong = [Screen with { ListTop = 110f }, Screen with { VisibleLines = 9 }, Screen with { ButtonTop = 9000f }];

        Assert.All(wrong, screen =>
            Assert.Equal("SHV6001", Assert.Throws<ShvlchckException>(() => new ResultsMenu(screen, TestMenus.Style, [Easy])).Code));
        Assert.Throws<ArgumentException>(() => new ResultsMenu(Screen, TestMenus.Style, []));
    }

    [Fact]
    public void TheStateReportSaysWhichListShows()
    {
        GameState state = new();

        ResultsMenu.AfterGame(Screen, TestMenus.Style, Hard, "5", place: 1).ReportState(state);

        Assert.Contains("\"resultsList\": \"Hard\"", state.ToJson(), StringComparison.Ordinal);
        Assert.Contains("\"message\": \"Number 2\"", state.ToJson(), StringComparison.Ordinal);
    }

    private static int ScrollDown(ResultsMenu menu)
    {
        Step(menu, new MenuInput { IsDownPressed = true });
        return menu.Lines.FirstVisible;
    }

    private static ResultsList CreateList(string name, int count)
    {
        return new ResultsList(name, [.. Enumerable.Range(0, count).Select(index => new ResultLine($"{100 - index}", $"Level {index}"))]);
    }

    private static ResultsMenuResponse Click(ResultsMenu menu, Vector2 place)
    {
        return Step(menu, new MenuInput { Pointer = place, IsClickPressed = true });
    }

    private static ResultsMenuResponse Step(ResultsMenu menu, MenuInput input, float wheelTurn = 0f)
    {
        return menu.Step(input with { ScreenSize = Size }, wheelTurn);
    }
}
