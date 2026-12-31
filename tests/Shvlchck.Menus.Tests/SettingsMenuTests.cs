// 261230_code
// 261229_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Core.Input;

namespace Shvlchck.Menus.Tests;

/// <summary>The page on which players change their settings. Everything is in folders of the test.</summary>
public sealed class SettingsMenuTests : IDisposable
{
    private static readonly StepTime Time = new(0, 60);

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter warnings = new();
    private readonly ChosenControls controls = CreateControls();
    private readonly InputState input;
    private readonly PlayerFiles player;
    private readonly SettingsKeeper settings;
    private readonly SettingsMenu menu;

    public SettingsMenuTests()
    {
        input = new InputState(controls.ActionNames);
        Directory.CreateDirectory(ProgramFolder);
        player = PlayerFiles.InFolders(OwnFolder, ProgramFolder);
        settings = OpenSettings(player);
        menu = CreateMenu(TestSettingsPage.Screen);
    }

    private string OwnFolder => folder.PathTo("own");

    private string ProgramFolder => folder.PathTo("program");

    private string DataFolder => Path.Combine(ProgramFolder, "data");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheKeysGoThroughAllLinesAndSkipTheHeadings()
    {
        List<string> names = [menu.SelectedName];

        while (Press("menu-down").HasMoved && menu.SelectedName != names[0])
        {
            names.Add(menu.SelectedName);
        }

        Assert.Equal(
            [
                "mainVolume", "effectsVolume", "musicVolume", "voicesVolume", "silentInBackground", "voices", "fullScreen", "calm", "textSize",
                "textSpeed", "keys", "vibration", "difficulty", "saveFolder", "portable", "originalSettings", "back",
            ],
            names);
        Assert.DoesNotContain(menu.Rows, row => row.Text == "Nothing");

        Press("menu-up");
        Assert.Equal("back", menu.SelectedName);
    }

    [Fact]
    public void TheHeadingAboveALineShowsWithIt()
    {
        menu.Select("calm");
        Press("menu-up");
        Assert.Equal("fullScreen", menu.SelectedName);

        Assert.True(menu.Rows[menu.Lines.FirstVisible].IsHeading || menu.Lines.FirstVisible < menu.Lines.Selected);
        Assert.Contains("Picture", ShownTexts());
    }

    [Theory]
    [InlineData("mainVolume", 90)]
    [InlineData("effectsVolume", 60)]
    [InlineData("musicVolume", 30)]
    [InlineData("voicesVolume", 50)]
    [InlineData("vibration", 80)]
    public void TheKeysLowerAndRaiseANumber(string name, int lowered)
    {
        menu.Select(name);
        int before = ReadNumber(name);

        Assert.True(Press("menu-left").HasMoved);
        Assert.Equal(name == "mainVolume" ? before - 20 : lowered, ReadNumber(name));

        for (int press = 0; press < 9; press++)
        {
            Press("menu-right");
        }

        Assert.Equal(100, ReadNumber(name));
        Assert.False(Press("menu-right").HasMoved);
        Assert.False(Press("menu-select").HasChosen);
    }

    [Fact]
    public void ALineIsSwitchedWithEveryKeyAndSavedAtOnce()
    {
        menu.Select("silentInBackground");
        Assert.True(Press("menu-select").HasChosen);
        Assert.True(OpenSettings(player).Current.IsSilentInBackground);

        Assert.True(Press("menu-left").HasMoved);
        Assert.False(Press("menu-left").HasMoved);
        Assert.False(OpenSettings(player).Current.IsSilentInBackground);

        menu.Select("calm");
        Press("menu-right");
        menu.Select("fullScreen");
        Press("menu-select");
        Assert.Equal((true, true), (settings.Current.IsCalm, settings.Current.IsFullScreen));
        Assert.Equal("On", menu.GetValue(menu.Lines.Selected));
    }

    [Fact]
    public void AChoiceStopsAtBothEndsAndEnterGoesAround()
    {
        menu.Select("difficulty");
        Assert.Equal("[normal]", menu.GetValue(menu.Lines.Selected));

        Press("menu-right");
        Assert.False(Press("menu-right").HasMoved);
        Assert.Equal("hard", settings.GetChoice("difficulty"));
        Assert.Equal("hard", OpenSettings(player).GetChoice("difficulty"));

        Press("menu-select");
        Assert.Equal("easy", settings.GetChoice("difficulty"));

        menu.Select("voices");
        Press("menu-right");
        menu.Select("textSpeed");
        Press("menu-left");
        Assert.Equal((VoicesSetting.OnlyMurmurs, ReadingSpeed.Slow), (settings.Current.Voices, settings.Current.TextSpeed));
    }

    [Fact]
    public void ThePageGrowsAtOnceWithTheTextSize()
    {
        float normalHeight = menu.GetRow("textSize").Height;
        menu.Select("textSize");
        Press("menu-right");
        Press("menu-right");

        Assert.Equal(ReadingSize.Largest, settings.Current.TextSize);
        Assert.Equal(normalHeight * 1.5f, menu.GetRow("textSize").Height);
        Assert.Equal(TestMenus.Style.Item.LineHeight * 1.5f, menu.Style.Item.LineHeight);
        Assert.Equal("textSize", menu.SelectedName);
        Assert.Equal(3, menu.Lines.ShownCount);

        // All lines can still be reached, and each one is inside the list.
        for (int line = 0; line < 20; line++)
        {
            Press("menu-down");
            MenuBox row = menu.GetRow(menu.SelectedName);
            Assert.InRange(row.Top, 60f, 260f - row.Height + 0.01f);
        }
    }

    [Fact]
    public void TheMouseSelectsClicksAndDragsAndTheRestIsSavedWhenTheButtonIsUp()
    {
        MenuBox slider = menu.GetSlider("effectsVolume");
        Vector2 middle = slider.Center;
        Advance(middle, isDown: true);
        Assert.Equal(("effectsVolume", 50), (menu.SelectedName, settings.Current.EffectsVolume));
        Assert.Equal(80, OpenSettings(player).Current.EffectsVolume);

        Advance(new Vector2(slider.Right + 500f, 390f), isDown: true);
        Assert.Equal(("effectsVolume", 100), (menu.SelectedName, settings.Current.EffectsVolume));

        Advance(new Vector2(slider.Left, middle.Y), isDown: true);
        Advance(new Vector2(slider.Left, middle.Y), isDown: false);
        Assert.Equal(0, OpenSettings(player).Current.EffectsVolume);

        // A heading cannot be clicked.
        menu.Select("fullScreen");
        MenuBox heading = menu.GetRow(menu.Lines.Selected - 1);
        Click(heading.Center);
        Assert.Equal(("fullScreen", false), (menu.SelectedName, settings.Current.IsFullScreen));

        Click(menu.GetRow("fullScreen").Center);
        Assert.True(settings.Current.IsFullScreen);
    }

    [Fact]
    public void TheWheelScrollsAndStopsAtBothEnds()
    {
        TurnWheel(1f);
        Assert.Equal("mainVolume", menu.SelectedName);

        for (int turn = 0; turn < 30; turn++)
        {
            TurnWheel(-1f);
        }

        Assert.Equal("back", menu.SelectedName);
    }

    [Fact]
    public void ThePageForKeysOpensInsideAndComesBack()
    {
        menu.Select("keys");
        Assert.True(Press("menu-select").HasChosen);
        Assert.NotNull(menu.KeysPage);

        Press("menu-select");
        Advance(new ToolInput { PressedControl = InputControl.KeyJ });
        Assert.Equal([InputControl.KeyJ], controls.GetControls("jump"));

        Assert.False(Press("menu-back").IsLeaving);
        Assert.Null(menu.KeysPage);
        Assert.Equal("keys", menu.SelectedName);
    }

    [Fact]
    public void ThePageCanBeLeftInThreeWays()
    {
        Assert.True(Press("menu-back").IsLeaving);
        Assert.True(Press("pause").IsLeaving);
        menu.Select("back");
        Assert.True(Press("menu-select").IsLeaving);
        Assert.False(Press("menu-up").IsLeaving);
    }

    [Fact]
    public void TheOriginalSettingsAskFirst()
    {
        settings.Current = settings.Current with { MusicVolume = 0, IsCalm = true };
        controls.Change("jump", ControlDevice.Keyboard, [InputControl.KeyJ]);
        menu.Select("originalSettings");

        Press("menu-select");
        Assert.Equal(("Everything?", "no"), (menu.Question, menu.SelectedName));
        Assert.False(Press("menu-back").IsLeaving);
        Assert.Null(menu.Question);

        Press("menu-select");
        Press("menu-select");
        Assert.Equal((0, "originalSettings"), (settings.Current.MusicVolume, menu.SelectedName));

        Press("menu-select");
        Press("menu-down");
        Assert.Equal("yes", menu.SelectedName);
        Press("menu-select");

        Assert.Equal(TestSettingsPage.NewPlayer.MusicVolume, OpenSettings(player).Current.MusicVolume);
        Assert.Null(settings.Current.IsCalm);
        Assert.False(controls.IsChanged("jump"));
        Assert.Equal(("Done", false), menu.FindMessage());

        Press("menu-up");
        Assert.NotEqual("Done", menu.FindMessage()?.Text);
    }

    [Fact]
    public void TheGameBecomesPortableWithOneClickAndEndsItAgain()
    {
        settings.Current = settings.Current with { MusicVolume = 10 };
        settings.Save();
        Click(ShowRow("portable").Center);

        Assert.True(player.IsPortable);
        Assert.True(File.Exists(Path.Combine(DataFolder, "config", "settings.json")));
        Assert.Equal(($"Started: {DataFolder}", false), menu.FindMessage());
        Assert.Contains("Stop being portable", ShownTexts());

        // From now on, changes are kept beside the game.
        menu.Select("musicVolume");
        Press("menu-right");
        Assert.Equal(30, OpenSettings(PlayerFiles.InFolder(Path.Combine(DataFolder, "config"))).Current.MusicVolume);

        // The own folder still has the older settings, so the page asks.
        menu.Select("portable");
        Assert.Equal(("Copies back", false), menu.FindMessage());
        Press("menu-select");
        Assert.Equal("Replace?", menu.Question);
        Press("menu-down");
        Press("menu-select");

        Assert.False(player.IsPortable);
        Assert.Equal(($"Stopped: {OwnFolder}, {Path.GetFileName(player.ArchivePath)}", false), menu.FindMessage());
        Assert.True(File.Exists(player.ArchivePath));
        Assert.False(Directory.Exists(DataFolder));
        Assert.Equal(30, OpenSettings(PlayerFiles.InFolder(OwnFolder)).Current.MusicVolume);
        Assert.Contains("Make portable", ShownTexts());
    }

    [Fact]
    public void AGameThatCannotBePortableSaysWhy()
    {
        PlayerFiles ownOnly = PlayerFiles.InFolder(OwnFolder);
        SettingsMenu page = new(OpenSettings(ownOnly), TestSettingsPage.Screen, TestMenus.Style, ownOnly, CreateKeeper());
        page.Select("portable");

        Assert.False(page.IsAvailable(page.Lines.Selected));
        Assert.True(page.FindMessage()?.IsWarning);

        input.Advance(Strengths("menu-select"), null, TestMenus.ScreenSize);
        Assert.False(page.Step(Time, input).HasChosen);
        Assert.False(ownOnly.IsPortable);
    }

    [Fact]
    public void ThePageNamesTheFolderAndOnlyTheGameOpensIt()
    {
        menu.Select("saveFolder");
        Assert.Equal(($"Files: {OwnFolder}", false), menu.FindMessage());
        Assert.Equal(OwnFolder, Press("menu-select").FolderToShow);
        Assert.Null(Step().FolderToShow);

        menu.Select("calm");
        Assert.Equal(("Nothing shakes.", false), menu.FindMessage());
        menu.Select("fullScreen");
        Assert.Null(menu.FindMessage());
    }

    [Fact]
    public void TheStateSaysWhatIsSelectedAndAsked()
    {
        menu.Select("originalSettings");
        Press("menu-select");
        GameState state = new();
        menu.ReportState(state);

        JsonNode node = JsonNode.Parse(state.ToJson())!;
        Assert.Equal(("no", "Everything?", false), (
            (string?)node["selectedMenuItem"], (string?)node["question"], (bool?)node["isPortable"]));
    }

    /// <summary>Every line alone, to be sure that none of them needs another one.</summary>
    [Fact]
    public void EveryLineWorksAlone()
    {
        foreach (SettingsLine line in TestSettingsPage.Screen.Lines)
        {
            SettingsMenu page = CreateMenu(TestSettingsPage.WithLines(line));
            Assert.Equal(3, page.Rows.Count);
            Assert.NotEqual("back", page.SelectedName);
            page.Select("back");
        }
    }

    [Fact]
    public void MistakesInThePageAreExplained()
    {
        SettingsLine volume = TestSettingsPage.Line("Music", SettingsLineKind.MusicVolume);
        AssertMistake("more than once", volume, volume);
        AssertMistake("either a 'setting' or a 'name'", volume with { Name = "music" });
        AssertMistake("either a 'setting' or a 'name'", volume with { Setting = null });
        AssertMistake("cannot have 'choices'", volume with { Choices = [new SettingsChoice { Id = "a", Text = "A" }] });
        AssertMistake("at least 2 'choices'", TestSettingsPage.Line("Size", SettingsLineKind.TextSize, "large"));
        AssertMistake("'huge', which does not exist", TestSettingsPage.Line("Size", SettingsLineKind.TextSize, "large", "huge"));
        AssertMistake("'large' twice", TestSettingsPage.Line("Size", SettingsLineKind.TextSize, "large", "large"));
        AssertMistake("has no \"speed\"", TestSettingsPage.Line("Speed", SettingsLineKind.TextSize, "a", "b") with { Setting = null, Name = "speed" });
        AssertMistake("no lines");

        SettingsScreen withoutTexts = TestSettingsPage.Screen with
        {
            Texts = new SettingsTexts { Back = "Back", Yes = "Yes", No = "No" },
        };
        Assert.Contains("'saveFolder' in 'texts'", Assert.Throws<ShvlchckException>(() => CreateMenu(withoutTexts)).Message);

        Assert.Contains("PlayerFiles", Assert.Throws<ShvlchckException>(
            () => new SettingsMenu(settings, TestSettingsPage.Screen, TestMenus.Style, player: null, CreateKeeper())).Message);
        Assert.Contains("ControlsKeeper", Assert.Throws<ShvlchckException>(
            () => new SettingsMenu(settings, TestSettingsPage.Screen, TestMenus.Style, player)).Message);
    }

    [Fact]
    public void WhatDoesNotFitTheNewPlayerIsFound()
    {
        Assert.Empty(SettingsScreenCheck.FindMistakes(TestSettingsPage.Screen, TestSettingsPage.NewPlayer));
        Assert.Contains("'choices' in settings.json does not say", Assert.Single(
            SettingsScreenCheck.FindMistakes(TestSettingsPage.Screen, TestMenus.NewPlayer)));

        PlayerSettings wrong = TestSettingsPage.NewPlayer with { Choices = new Dictionary<string, string> { ["difficulty"] = "nightmare" } };
        Assert.Contains("'nightmare'", Assert.Single(SettingsScreenCheck.FindMistakes(TestSettingsPage.Screen, wrong)));
    }

    private static ChosenControls CreateControls()
    {
        return new ChosenControls(new InputFile
        {
            Actions = new Dictionary<string, IReadOnlyList<InputControl>>
            {
                ["jump"] = [InputControl.KeySpace],
                ["pause"] = [InputControl.KeyP],
                ["menu-up"] = [InputControl.KeyUp],
                ["menu-down"] = [InputControl.KeyDown],
                ["menu-left"] = [InputControl.KeyLeft],
                ["menu-right"] = [InputControl.KeyRight],
                ["menu-select"] = [InputControl.KeyEnter],
                ["menu-back"] = [InputControl.KeyEscape],
                ["menu-click"] = [InputControl.MouseLeft],
            },
        });
    }

    private SettingsKeeper OpenSettings(PlayerFiles files)
    {
        return new SettingsKeeper(new SafePlayerFiles(files, warnings), TestSettingsPage.NewPlayer, TestSettingsPage.Screen);
    }

    private ControlsKeeper CreateKeeper()
    {
        return new ControlsKeeper(new SafePlayerFiles(player, warnings), controls, ControlsMenuTests.Screen with
        {
            Actions = [new ChangeableAction { Action = "jump", Text = "Jump" }],
        });
    }

    private SettingsMenu CreateMenu(SettingsScreen screen)
    {
        return new SettingsMenu(settings, screen, TestMenus.Style, player, CreateKeeper());
    }

    private void AssertMistake(string expected, params SettingsLine[] lines)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => CreateMenu(TestSettingsPage.WithLines(lines)));
        Assert.Contains("SHV6001", error.Message);
        Assert.Contains(expected, error.Message);
    }

    private int ReadNumber(string name)
    {
        return menu.GetNumber(menu.Rows.ToList().FindIndex(row => row.Name == name))!.Value;
    }

    private IEnumerable<string> ShownTexts()
    {
        return Enumerable.Range(menu.Lines.FirstVisible, menu.Lines.ShownCount).Select(menu.GetText);
    }

    /// <summary>Scrolls until a line shows, and selects another one, so that only a click can choose it.</summary>
    private MenuBox ShowRow(string name)
    {
        menu.Select(name);
        Press("menu-up");
        return menu.GetRow(name);
    }

    private float[] Strengths(string? action)
    {
        return [.. controls.ActionNames.Select(name => name == action ? 1f : 0f)];
    }

    /// <summary>Presses an action for one step and lets it go in the next.</summary>
    private SettingsMenuResponse Press(string action)
    {
        SettingsMenuResponse response = Step(action);
        Step();
        return response;
    }

    private SettingsMenuResponse Step(string? action = null)
    {
        input.Advance(Strengths(action), input.MousePosition, TestMenus.ScreenSize);
        return menu.Step(Time, input);
    }

    private void Advance(Vector2 place, bool isDown)
    {
        input.Advance(Strengths(isDown ? "menu-click" : null), place, TestMenus.ScreenSize);
        menu.Step(Time, input);
    }

    private void Click(Vector2 place)
    {
        Advance(place, isDown: true);
        Advance(place, isDown: false);
    }

    private void TurnWheel(float turn)
    {
        Advance(new ToolInput { WheelTurn = new Vector2(0f, turn) });
    }

    private void Advance(ToolInput toolInput)
    {
        input.Advance(Strengths(null), input.MousePosition, TestMenus.ScreenSize, toolInput: toolInput);
        menu.Step(Time, input);
    }
}
