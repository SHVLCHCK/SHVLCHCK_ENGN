// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Core.Input;

namespace Shvlchck.Menus.Tests;

/// <summary>The page on which players choose their keys, and the file that keeps them.</summary>
public sealed class ControlsMenuTests : IDisposable
{
    private static readonly StepTime Time = new(0, 60);

    /// <summary>The lines are 40 high from 100 on: move, jump, shoot, pause, reset all, back.</summary>
    internal static readonly ControlsScreen Screen = new()
    {
        Heading = "Keys",
        HeadingTop = 10f,
        Actions =
        [
            new ChangeableAction { Action = "move-left", Text = "Move left" },
            new ChangeableAction { Action = "jump", Text = "Jump" },
            new ChangeableAction { Action = "shoot", Text = "Shoot" },
            new ChangeableAction { Action = "pause", Text = "Pause" },
        ],
        ListTop = 100f,
        VisibleLines = 4,
        RowHeight = 40f,
        RowWidth = 500f,
        NameWidth = 100f,
        ResetWidth = 100f,
        MessageTop = 300f,
        WarningColor = Color.White,
        Texts = new ControlsTexts
        {
            Keyboard = "Keyboard",
            Mouse = "Mouse",
            Gamepad = "Gamepad",
            Reset = "Reset",
            ResetAll = "Reset all",
            Back = "Back",
            Press = "Press for {action}, {seconds}",
            UsedTwice = "{control} also does {action}",
            UsedElsewhere = "{control} also does something else",
            NeededInMenus = "{control} is needed",
        },
    };

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter warnings = new();
    private readonly ChosenControls controls = CreateControls();
    private readonly InputState input;
    private readonly ControlsKeeper keeper;
    private readonly ControlsMenu menu;

    public ControlsMenuTests()
    {
        input = new InputState(controls.ActionNames);
        keeper = Open(controls);
        menu = new ControlsMenu(keeper, TestMenus.Style);
    }

    private string FilePath => folder.PathTo("controls.json");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ANewKeyTakesThePlaceOfTheOldOnesOfItsDevice()
    {
        ChooseOnPage(line: 1, InputControl.KeyJ);

        Assert.Equal([InputControl.KeyJ, InputControl.GamepadSouth], controls.GetControls("jump"));
        Assert.False(menu.IsListening);

        ChooseOnPage(line: 0, InputControl.GamepadWest);
        Assert.Equal([InputControl.KeyA, InputControl.KeyLeft, InputControl.GamepadWest], controls.GetControls("move-left"));
    }

    [Fact]
    public void AMouseButtonCanBeAddedToAnActionWithoutOne()
    {
        ChooseOnPage(line: 1, InputControl.MouseRight);

        Assert.Equal([InputControl.KeySpace, InputControl.GamepadSouth, InputControl.MouseRight], controls.GetControls("jump"));
    }

    [Fact]
    public void AnActionThatSteersGoesOnToSteerWithAnotherStick()
    {
        ChooseOnPage(line: 0, InputControl.GamepadRightStickLeft);

        Assert.Contains(InputControl.GamepadRightStickSteerLeft, controls.GetControls("move-left"));
    }

    [Fact]
    public void ChoicesAreStillThereAfterARestart()
    {
        ChooseOnPage(line: 1, InputControl.KeyJ);
        ChooseOnPage(line: 2, InputControl.GamepadNorth);

        ChosenControls afterRestart = CreateControls();
        Open(afterRestart);

        Assert.Equal(controls.GetControls("jump"), afterRestart.GetControls("jump"));
        Assert.Equal(controls.GetControls("shoot"), afterRestart.GetControls("shoot"));
        Assert.False(afterRestart.IsChanged("move-left"));
        Assert.Empty(warnings.ToString());
    }

    [Fact]
    public void TheFileHasOnlyWhatThePlayerChanged()
    {
        ChooseOnPage(line: 1, InputControl.KeyJ);

        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{ "formatVersion": 1, "actions": { "jump": { "keyboard": ["keyJ"] } } }"""),
            JsonNode.Parse(File.ReadAllText(FilePath))));
    }

    [Fact]
    public void OneActionCanBeReset()
    {
        ChooseOnPage(line: 1, InputControl.KeyJ);
        ChooseOnPage(line: 2, InputControl.KeyK);
        Go(line: 1);

        Press("menu-right");
        Assert.True(menu.IsResetSelected);
        Press("menu-select");

        Assert.False(controls.IsChanged("jump"));
        Assert.True(controls.IsChanged("shoot"));
        Assert.False(menu.IsResetSelected);
        Assert.False(menu.IsListening);
        ChosenControls afterRestart = CreateControls();
        Open(afterRestart);
        Assert.False(afterRestart.IsChanged("jump"));
    }

    [Fact]
    public void AnUnchangedActionHasNothingToReset()
    {
        Press("menu-right");

        Assert.False(menu.IsResetSelected);
    }

    [Fact]
    public void AllActionsCanBeReset()
    {
        ChooseOnPage(line: 1, InputControl.KeyJ);
        ChooseOnPage(line: 2, InputControl.KeyK);

        Go(line: 4);
        Press("menu-select");

        Assert.All(controls.ActionNames, action => Assert.False(controls.IsChanged(action)));
        ChosenControls afterRestart = CreateControls();
        Open(afterRestart);
        Assert.All(afterRestart.ActionNames, action => Assert.False(afterRestart.IsChanged(action)));
    }

    [Fact]
    public void AKeyThatDoesTwoThingsIsNamed()
    {
        Assert.Null(menu.DescribeMessage(_ => true));

        ChooseOnPage(line: 1, InputControl.KeyF);
        Assert.Equal("F also does Shoot", menu.DescribeMessage(_ => true));

        Go(line: 2);
        Assert.Equal("F also does Jump", menu.DescribeMessage(_ => true));
        Assert.Equal(new DoubleUse(InputControl.KeyF, "jump"), keeper.FindDoubleUse("shoot"));
    }

    [Fact]
    public void AKeyOfAnActionThatIsNotOnThePageIsSaidToo()
    {
        ChooseOnPage(line: 1, InputControl.KeyM);

        Assert.Equal("M also does something else", menu.DescribeMessage(_ => true));
    }

    [Fact]
    public void KeysOfMenusAndWhatTheGameItselfUsesTwiceAreNoDoubleUse()
    {
        // The left mouse button shoots and digs in the game's own input.json.
        Assert.Null(keeper.FindDoubleUse("shoot"));

        ChooseOnPage(line: 1, InputControl.KeyEnter);
        Assert.Null(keeper.FindDoubleUse("jump"));
    }

    [Theory]
    [InlineData(InputControl.KeyEnter)]
    [InlineData(InputControl.KeyUp)]
    [InlineData(InputControl.MouseLeft)]
    [InlineData(InputControl.GamepadSouth)]
    public void PausingCannotTakeAKeyThatMenusNeed(InputControl needed)
    {
        Go(line: 3);
        Press("menu-select");
        PressControl(needed);

        Assert.True(menu.IsListening);
        Assert.False(controls.IsChanged("pause"));
        Assert.EndsWith("is needed", menu.DescribeMessage(_ => true));

        PressControl(InputControl.KeyO);
        Assert.False(menu.IsListening);
        Assert.Equal([InputControl.KeyO, InputControl.GamepadStart], controls.GetControls("pause"));
    }

    [Fact]
    public void PausingCanKeepAKeyThatItHadFromTheBeginning()
    {
        // Start pauses and chooses in the game's own input.json.
        Assert.True(keeper.Choose("pause", InputControl.GamepadStart));
    }

    [Fact]
    public void EscapeWaitingAndAnotherWindowChangeNothing()
    {
        Go(line: 1);
        Press("menu-select");
        PressControl(InputControl.KeyEscape);
        Assert.False(menu.IsListening);

        Press("menu-select");
        Assert.True(menu.IsListening);
        Assert.Equal("Press for Jump, 8", menu.DescribeMessage(_ => true));

        for (int step = 0; step < 481; step++)
        {
            Step();
        }

        Assert.False(menu.IsListening);

        Press("menu-select");
        input.Advance(new float[controls.ActionNames.Count], null, TestMenus.ScreenSize, wasFocusLost: true);
        menu.Step(Time, input);
        Assert.False(menu.IsListening);
        Assert.False(controls.IsChanged("jump"));
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void ThePageAsksForAKeyInEveryStepAndStopsWhenItIsLeft()
    {
        Go(line: 1);
        Press("menu-select");
        Assert.True(controls.TakeListening());
        Assert.False(controls.TakeListening());

        Step();
        Assert.True(controls.TakeListening());

        PressControl(InputControl.KeyJ);
        Assert.False(controls.TakeListening());
    }

    [Fact]
    public void ThePageCanBeLeftInThreeWays()
    {
        Assert.True(Press("menu-back").IsLeaving);
        Assert.True(Press("pause").IsLeaving);

        Go(line: 5);
        Assert.True(Press("menu-select").IsLeaving);
        Assert.False(Press("menu-up").IsLeaving);
    }

    [Fact]
    public void TheMouseChoosesALineAndItsResetButton()
    {
        // The page is 600 wide and the lines 500, so they begin at 50, and the reset buttons at 450.
        Click(new Vector2(100f, 150f));
        Assert.True(menu.IsListening);
        PressControl(InputControl.KeyJ);

        Click(new Vector2(500f, 150f));
        Assert.False(controls.IsChanged("jump"));
        Assert.False(menu.IsListening);

        Click(new Vector2(10f, 150f));
        Assert.False(menu.IsListening);
    }

    [Fact]
    public void TheWheelScrollsAndStopsAtBothEnds()
    {
        TurnWheel(1f);
        Assert.Equal(0, menu.SelectedIndex);

        for (int turn = 0; turn < 9; turn++)
        {
            TurnWheel(-1f);
        }

        Assert.Equal(5, menu.SelectedIndex);
        Assert.Equal(2, menu.Lines.FirstVisible);
        Assert.Equal(100f, menu.GetRow(2).Top);
    }

    [Theory]
    [InlineData("not JSON")]
    [InlineData("""{ "formatVersion": 1 }""")]
    [InlineData("""{ "formatVersion": 99, "actions": {} }""")]
    public void ABrokenFileCountsAsNone(string content)
    {
        File.WriteAllText(FilePath, content);

        ChosenControls fresh = CreateControls();
        Open(fresh);

        Assert.All(fresh.ActionNames, action => Assert.False(fresh.IsChanged(action)));
        Assert.NotEmpty(warnings.ToString());
    }

    [Fact]
    public void WhatDoesNotFitTheGameIsLeftOutAndTheRestCounts()
    {
        File.WriteAllText(
            FilePath,
            """
            {
              "formatVersion": 1,
              "actions": {
                "fly": { "keyboard": ["keyF"] },
                "dig": { "keyboard": ["keyQ"] },
                "menu-select": { "keyboard": ["keyQ"] },
                "jump": { "keyboard": ["keyWarp", "keyJ", "keyJ", "gamepadEast"], "mouse": [], "gamepad": ["gamepadWarp"] },
                "pause": { "keyboard": ["keyEnter"], "gamepad": ["gamepadBack"] }
              }
            }
            """);

        ChosenControls fresh = CreateControls();
        Open(fresh);

        Assert.Equal([InputControl.KeyJ, InputControl.GamepadSouth], fresh.GetControls("jump"));
        Assert.Equal([InputControl.KeyP, InputControl.GamepadBack], fresh.GetControls("pause"));
        Assert.False(fresh.IsChanged("dig"));
        Assert.False(fresh.IsChanged("menu-select"));
        Assert.Empty(warnings.ToString());
    }

    [Theory]
    [InlineData("menu-select", "which all menus need")]
    [InlineData("fly", "which is not in input.json")]
    [InlineData("jump", "twice")]
    public void AMistakeInThePageIsExplained(string action, string expected)
    {
        ControlsScreen wrong = Screen with
        {
            Actions = [new ChangeableAction { Action = "jump", Text = "Jump" }, new ChangeableAction { Action = action, Text = "?" }],
        };

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Open(controls, wrong));

        Assert.Contains("SHV6001", error.Message);
        Assert.Contains(expected, error.Message);
        Assert.Throws<ShvlchckException>(() => Open(controls, Screen with { Actions = [] }));
    }

    [Fact]
    public void OnlyActionsOfThePageCanBeChanged()
    {
        Assert.Throws<ShvlchckException>(() => keeper.Choose("menu-select", InputControl.KeyQ));
        Assert.Throws<ShvlchckException>(() => keeper.Reset("dig"));
    }

    [Fact]
    public void TheStateSaysWhatIsSelectedAndChosen()
    {
        ChooseOnPage(line: 1, InputControl.KeyJ);
        Press("menu-select");

        GameState state = new();
        menu.ReportState(state);

        JsonNode node = JsonNode.Parse(state.ToJson())!;
        Assert.Equal("jump", (string?)node["selectedMenuItem"]);
        Assert.True((bool?)node["isListening"]);
        Assert.Equal("keyJ, gamepadSouth", (string?)node["controls"]!["jump"]);
    }

    private static ChosenControls CreateControls()
    {
        return new ChosenControls(new InputFile
        {
            Actions = new Dictionary<string, IReadOnlyList<InputControl>>
            {
                ["move-left"] = [InputControl.KeyA, InputControl.KeyLeft, InputControl.GamepadLeftStickSteerLeft],
                ["jump"] = [InputControl.KeySpace, InputControl.GamepadSouth],
                ["shoot"] = [InputControl.KeyF, InputControl.MouseLeft],
                ["dig"] = [InputControl.MouseLeft],
                ["map"] = [InputControl.KeyM],
                ["pause"] = [InputControl.KeyP, InputControl.GamepadStart],
                ["menu-up"] = [InputControl.KeyUp],
                ["menu-down"] = [InputControl.KeyDown],
                ["menu-left"] = [InputControl.KeyLeft],
                ["menu-right"] = [InputControl.KeyRight],
                ["menu-select"] = [InputControl.KeyEnter, InputControl.GamepadSouth, InputControl.GamepadStart],
                ["menu-back"] = [InputControl.KeyEscape],
                ["menu-click"] = [InputControl.MouseLeft],
            },
        });
    }

    private ControlsKeeper Open(ChosenControls target, ControlsScreen? screen = null)
    {
        return new ControlsKeeper(new SafePlayerFiles(PlayerFiles.InFolder(folder.FullPath), warnings), target, screen ?? Screen);
    }

    private void ChooseOnPage(int line, InputControl control)
    {
        Go(line);
        Press("menu-select");
        Assert.True(menu.IsListening);
        PressControl(control);
    }

    private void Go(int line)
    {
        while (menu.SelectedIndex != line)
        {
            Press("menu-down");
        }
    }

    /// <summary>Presses an action for one step and lets it go in the next.</summary>
    private ControlsMenuResponse Press(string action)
    {
        ControlsMenuResponse response = Step(action);
        Step();
        return response;
    }

    private ControlsMenuResponse Step(string? action = null)
    {
        float[] strengths = [.. controls.ActionNames.Select(name => name == action ? 1f : 0f)];
        input.Advance(strengths, input.MousePosition, TestMenus.ScreenSize);
        return menu.Step(Time, input);
    }

    private void PressControl(InputControl control)
    {
        Advance(new ToolInput { PressedControl = control });
    }

    private void TurnWheel(float turn)
    {
        Advance(new ToolInput { WheelTurn = new Vector2(0f, turn) });
    }

    private void Advance(ToolInput toolInput)
    {
        input.Advance(new float[controls.ActionNames.Count], input.MousePosition, TestMenus.ScreenSize, toolInput: toolInput);
        menu.Step(Time, input);
    }

    private void Click(Vector2 place)
    {
        float[] strengths = [.. controls.ActionNames.Select(name => name == "menu-click" ? 1f : 0f)];
        input.Advance(strengths, place, TestMenus.ScreenSize);
        menu.Step(Time, input);
        input.Advance(new float[strengths.Length], place, TestMenus.ScreenSize);
        menu.Step(Time, input);
    }
}
