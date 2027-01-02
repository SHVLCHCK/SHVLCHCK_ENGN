// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Menus.Tests;

/// <summary>The way from one menu to the next, and the pages that every game has. The data and the manual are those of Starter.</summary>
public sealed class MenuFlowTests : IDisposable
{
    private static readonly StepTime Time = new(0, 60);
    private static readonly MenuInput Down = new() { IsDownPressed = true };
    private static readonly MenuInput Select = new() { IsSelectPressed = true };

    private readonly GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games/Starter/src/data"));
    private readonly PlayerFiles player = PlayerFiles.InMemory();
    private readonly InputState input;
    private readonly TestFlow flow;

    public MenuFlowTests()
    {
        ChosenControls controls = new(data.ReadInputFile());
        input = new InputState(controls.ActionNames);
        flow = new TestFlow(LoadPages(controls));
    }

    public void Dispose()
    {
        data.Dispose();
    }

    [Fact]
    public void AScreenShowsItsMenuOrNone()
    {
        Assert.Equal((TestPlace.Title, "Title"), (flow.Screen, flow.Menu?.Screen.Heading));

        flow.Show(TestPlace.Playing);
        Assert.Equal((TestPlace.Playing, null), (flow.Screen, flow.Menu));
    }

    [Fact]
    public void AfterAPageTheSameLineIsSelected()
    {
        flow.Step(Down);
        flow.Step(Down);
        flow.ShowPage(TestPlace.Other);
        Assert.Null(flow.Menu);

        flow.LeavePage();
        Assert.Equal((TestPlace.Title, 2), (flow.Screen, flow.Menu?.SelectedIndex));
    }

    [Fact]
    public void APageThatOpensFromTheGameGoesBackToIt()
    {
        flow.Show(TestPlace.Playing);
        flow.ShowPage(TestPlace.Other);
        flow.LeavePage();

        Assert.Equal((TestPlace.Playing, null), (flow.Screen, flow.Menu));
    }

    [Fact]
    public void TheMenuSaysWhatWasChosenAndWhichSoundsBelongToIt()
    {
        Assert.Null(flow.Step(Down));
        Assert.Equal((true, false), flow.MenuSounds);

        flow.Step(Down);
        flow.Step(Down);
        Assert.Equal(TestAction.Quit, flow.Step(Select));
        Assert.Equal((false, true), flow.MenuSounds);

        flow.Forget();
        Assert.Equal((false, false), flow.MenuSounds);
    }

    [Fact]
    public void WithoutAMenuNothingIsChosen()
    {
        flow.Show(TestPlace.Playing);

        Assert.Null(flow.Step(Select));
    }

    /// <summary>Otherwise a game is silent on the one page that every game has.</summary>
    [Fact]
    public void ThePageForSettingsSaysWhatIsHeard()
    {
        flow.ShowSettings(TestPlace.Settings);

        StepSettings("menu-down");
        Assert.Equal((true, false), flow.MenuSounds);

        StepSettings("menu-back");
        Assert.Equal((false, false), flow.MenuSounds);
    }

    [Fact]
    public void ThePageForSettingsClosesByItself()
    {
        flow.Step(Down);
        flow.ShowSettings(TestPlace.Settings);
        Assert.Equal((TestPlace.Settings, true), (flow.Screen, flow.SettingsPage is not null));

        StepSettings("menu-back");
        Assert.Equal((TestPlace.Title, 1, true), (flow.Screen, flow.Menu?.SelectedIndex, flow.SettingsPage is null));
    }

    [Fact]
    public void AMenuHasTheTextSizeThatThePlayerChose()
    {
        float normal = flow.Menu!.Style.Item.LineHeight;
        flow.Settings.Current = flow.Settings.Current with { TextSize = ReadingSize.Largest };
        flow.Show(TestPlace.Title);

        Assert.True(flow.Menu!.Style.Item.LineHeight > normal);
    }

    [Fact]
    public void OnlyAnOpenManualIsClosed()
    {
        flow.CloseManual();
        Assert.Equal(TestPlace.Title, flow.Screen);

        flow.ShowManual(TestPlace.Other);
        flow.CloseManual();
        Assert.Equal(TestPlace.Title, flow.Screen);

        flow.Show(TestPlace.Playing);
        flow.CloseManual();
        Assert.Equal(TestPlace.Playing, flow.Screen);
    }

    [Fact]
    public void AMistakeInAMenuStopsTheGameAtTheStart()
    {
        ChosenControls controls = new(data.ReadInputFile());
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => new TestFlow(LoadPages(controls), pausedItems: []));

        Assert.StartsWith("SHV6001: The menu \"Paused\"", error.Message);
    }

    /// <summary>The choices of the player come from the files that the pages got, and go back into them.</summary>
    [Fact]
    public void ThePagesKeepWhatThePlayerChose()
    {
        ChosenControls controls = new(data.ReadInputFile());
        PlayerPages pages = LoadPages(controls);
        pages.Settings.Current = pages.Settings.Current with { MusicVolume = 7 };
        pages.Settings.Save();

        Assert.Equal(7, LoadPages(controls).Settings.Current.MusicVolume);
        Assert.Equal(PlayerFileProblem.None, pages.Files.Problem);
    }

    private PlayerPages LoadPages(ChosenControls controls)
    {
        TestGameMenus menus = new()
        {
            Style = TestMenus.Style,
            Keys = ControlsMenuTests.Screen with { Actions = [new ChangeableAction { Action = "move-left", Text = "Left" }] },
            PlayerFiles = new PlayerFileTexts { Unreadable = "Damaged", NotSaved = "Not saved", Top = 10f, Style = TestMenus.Style.Note },
        };
        return PlayerPages.Load(data, menus, player, controls);
    }

    private void StepSettings(string action)
    {
        float[] strengths = [.. input.ActionNames.Select(name => name == action ? 1f : 0f)];
        input.Advance(strengths, null, TestMenus.ScreenSize);
        flow.StepSettingsPage(Time, input);
    }

    private enum TestPlace
    {
        Title,
        Playing,
        Paused,
        Settings,
        Other,
    }

    private sealed record TestGameMenus : GameMenus;

    private sealed class TestFlow : MenuFlow<TestPlace, TestAction>
    {
        private readonly IReadOnlyList<MenuItem<TestAction>> pausedItems;

        public TestFlow(PlayerPages pages, IReadOnlyList<MenuItem<TestAction>>? pausedItems = null)
            : base(pages)
        {
            this.pausedItems = pausedItems ?? TestMenus.Screen.Items;
            Begin(TestPlace.Title);
        }

        public TestAction? Step(MenuInput input)
        {
            return StepMenu(input);
        }

        public void Forget()
        {
            ForgetRequests();
        }

        public void Show(TestPlace screen)
        {
            Open(screen);
        }

        public void ShowPage(TestPlace page)
        {
            OpenPage(page);
        }

        public void ShowSettings(TestPlace page)
        {
            OpenSettings(page);
        }

        public void ShowManual(TestPlace page)
        {
            OpenManual(page);
        }

        public void LeavePage()
        {
            GoBack();
        }

        protected override MenuScreen<TestAction>? FindMenu(TestPlace screen)
        {
            return screen switch
            {
                TestPlace.Title => TestMenus.Screen with { Heading = "Title" },
                TestPlace.Paused => TestMenus.Screen with { Heading = "Paused", Items = pausedItems },
                _ => null,
            };
        }
    }
}
