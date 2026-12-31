// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus.Tests;

/// <summary>The page with what is open and what is done. At the size of these tests, a pixel is one unit of the menus.</summary>
public sealed class QuestsMenuTests
{
    private static readonly ScreenSize Size = new((int)TestMenus.Style.DesignWidth, (int)TestMenus.Style.DesignHeight);

    /// <summary>The lines are 40 high from 100 on, and 4 of them show.</summary>
    private static readonly QuestsScreen Screen = new()
    {
        Heading = "Quests",
        HeadingTop = 10f,
        ListTop = 100f,
        VisibleLines = 4,
        RowHeight = 40f,
        RowWidth = 500f,
        ButtonTop = 330f,
        DoneColor = Color.White,
        Texts = new QuestsTexts { Open = "To do", Done = "Done", Empty = "Nothing yet", Back = "Back" },
    };

    private static readonly QuestLine[] Quests =
    [
        new("Old", "It is over.", IsDone: true),
        new("Bread", "Bring the bread."),
        new("Key", "Find the key."),
    ];

    [Fact]
    public void WhatIsOpenComesBeforeWhatIsDone()
    {
        QuestsMenu menu = Create(Quests);

        Assert.Equal(
            ["To do", "Bread", "Bring the bread.", "Key", "Find the key.", "Done", "Old", "It is over."],
            menu.Rows.Select(row => row.Text));
        Assert.Equal([false, false, false, false, false, true, true, true], menu.Rows.Select(row => row.IsDone));
    }

    [Fact]
    public void KeysAndWheelScrollAndStopAtTheEnds()
    {
        QuestsMenu menu = Create(Quests);

        Assert.False(Step(menu, new MenuInput { IsUpPressed = true }).HasMoved);
        Assert.True(Step(menu, new MenuInput { IsDownPressed = true }).HasMoved);
        Assert.Equal(1, menu.Lines.FirstVisible);
        Assert.True(Step(menu, default, wheelTurn: -1f).HasMoved);
        Assert.Equal(2, menu.Lines.FirstVisible);

        for (int press = 0; press < 8; press++)
        {
            Step(menu, new MenuInput { IsDownPressed = true });
        }

        Assert.Equal(4, menu.Lines.FirstVisible);
        Assert.True(Step(menu, default, wheelTurn: 1f).HasMoved);
        Assert.Equal(3, menu.Lines.FirstVisible);
    }

    [Fact]
    public void SelectBackPauseAndTheButtonLeaveThePage()
    {
        MenuInput[] ways =
        [
            new() { IsSelectPressed = true },
            new() { IsBackPressed = true },
            new() { IsPausePressed = true },
            new() { IsClickPressed = true, Pointer = Create(Quests).Button.Center },
        ];

        Assert.All(ways, way => Assert.True(Step(Create(Quests), way).IsLeaving));
        Assert.False(Step(Create(Quests), new MenuInput { IsClickPressed = true, Pointer = new Vector2(1f, 1f) }).IsLeaving);
    }

    [Fact]
    public void WithLargerTextFewerLinesShowAndNothingOverlaps()
    {
        QuestsMenu menu = Create(Quests, ReadingSize.Largest);

        Assert.InRange(menu.Lines.VisibleLines, 1, 3);
        Assert.True(menu.GetRow(menu.Lines.VisibleLines - 1).Bottom <= Screen.ButtonTop);
        Assert.True(menu.Button.Bottom <= TestMenus.Style.DesignHeight);
    }

    [Fact]
    public void APageThatDoesNotFitIsReported()
    {
        QuestsScreen[] wrong = [Screen with { VisibleLines = 9 }, Screen with { ButtonTop = 9000f }];

        Assert.All(wrong, screen => Assert.Equal(
            "SHV6001",
            Assert.Throws<ShvlchckException>(() => new QuestsMenu(screen, TestMenus.Style, LoadFont(), Quests)).Code));
    }

    [Fact]
    public void ASentenceThatDoesNotFitOrHasNoLettersIsNamed()
    {
        Font font = LoadFont();

        Assert.Null(QuestsMenu.FindMistake(Screen, TestMenus.Style, font, "Bring the bread."));
        Assert.Contains("letters", QuestsMenu.FindMistake(Screen, TestMenus.Style, font, "中"), StringComparison.Ordinal);
        string longSentence = string.Join(' ', Enumerable.Repeat("Bring the bread.", 20));
        Assert.Contains("Make it shorter", QuestsMenu.FindMistake(Screen, TestMenus.Style, font, longSentence), StringComparison.Ordinal);
    }

    [Fact]
    public void TheStateReportSaysHowManyLinesThereAre()
    {
        GameState state = new();

        Create([]).ReportState(state);

        Assert.Contains("\"questLines\": 0", state.ToJson(), StringComparison.Ordinal);
    }

    private static QuestsMenu Create(IReadOnlyList<QuestLine> quests, ReadingSize? textSize = null)
    {
        return new QuestsMenu(Screen, TestMenus.Style, LoadFont(), quests, textSize);
    }

    private static Font LoadFont()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(AppContext.BaseDirectory, "Data"));
        return Font.Load(data, TestMenus.Style.Font, graphics: null);
    }

    private static QuestsMenuResponse Step(QuestsMenu menu, MenuInput input, float wheelTurn = 0f)
    {
        return menu.Step(input with { ScreenSize = Size }, wheelTurn);
    }
}
