// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,

    /// <summary>One of the corners.</summary>
    Playing,

    Paused,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,

    /// <summary>The page with the best results, from the title screen or after a round in a corner.</summary>
    Results,

    /// <summary>The page with what is open and done in the lane.</summary>
    Quests,
}

/// <summary>Leads from the title screen into a corner and back. It knows nothing about pictures, sounds or what happens in a corner.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly Func<SettingsMenu> createSettingsPage;
    private readonly Func<ResultsMenu> createResultsPage;
    private readonly Func<QuestsMenu> createQuestsPage;

    /// <summary>The screen that opened a page, and the selected line of its menu. Both show again after it.</summary>
    private (GameScreen Screen, int SelectedIndex) beforePage;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="settings">What keeps the settings.</param>
    /// <param name="createSettingsPage">Creates the page for settings.</param>
    /// <param name="createResultsPage">Creates the page with the best results.</param>
    /// <param name="createQuestsPage">Creates the page with the quests of the corner where the player is.</param>
    /// <param name="firstCorner">The corner to begin in, or null for the title screen.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(
        MenusFile menus,
        SettingsKeeper settings,
        Func<SettingsMenu> createSettingsPage,
        Func<ResultsMenu> createResultsPage,
        Func<QuestsMenu> createQuestsPage,
        CornerEntry? firstCorner)
    {
        this.menus = menus;
        this.createSettingsPage = createSettingsPage;
        this.createResultsPage = createResultsPage;
        this.createQuestsPage = createQuestsPage;
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(GameScreen.Paused);
        _ = createSettingsPage();
        _ = createResultsPage();
        _ = createQuestsPage();
        _ = CreateMenu(menus.PausedInLane);
        _ = CreateMenu(menus.PausedFromLane);
        Open(GameScreen.Title);

        if (firstCorner is not null)
        {
            Enter(firstCorner);
        }
    }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null while playing and on a page.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>The page for settings while it is open, or null.</summary>
    public SettingsMenu? SettingsPage { get; private set; }

    /// <summary>The page with results while it is open, or null.</summary>
    public ResultsMenu? ResultsPage { get; private set; }

    /// <summary>The page with the quests while it is open, or null.</summary>
    public QuestsMenu? QuestsPage { get; private set; }

    /// <summary>Whether the corner was entered from the lane, so that the player can go back there.</summary>
    public bool IsFromLane { get; private set; }

    /// <summary>True when the player asked to start the story of the lane again in the last step.</summary>
    public bool IsStoryRestartRequested { get; private set; }

    /// <summary>The corner where the player is, or null on the title screen.</summary>
    public CornerEntry? Corner { get; private set; }

    /// <summary>How often a corner began. With a new number, the corner has to be made anew.</summary>
    public int VisitNumber { get; private set; }

    /// <summary>What the menu did in the last step, for its sounds.</summary>
    public (bool HasMoved, bool HasChosen) MenuSounds { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    /// <summary>The folder with the player's files when the player asked to see it in the last step, or null.</summary>
    public string? RequestedFolder { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <returns>Whether the corner goes on too. A button press never does something in a menu and in the corner.</returns>
    public bool Step(StepTime time, InputState input)
    {
        AreLicensesRequested = false;
        RequestedFolder = null;
        IsStoryRestartRequested = false;
        MenuSounds = default;

        if (SettingsPage is not null)
        {
            StepSettingsPage(SettingsPage, time, input);
            return false;
        }

        if (ResultsPage is not null)
        {
            StepResultsPage(ResultsPage, input);
            return false;
        }

        if (QuestsPage is not null)
        {
            StepQuestsPage(QuestsPage, input);
            return false;
        }

        MenuInput menuInput = MenuInput.Read(input);

        if (Menu is not null)
        {
            StepMenu(Menu, menuInput);
            return false;
        }

        if (Screen == GameScreen.Playing && (menuInput.IsPausePressed || menuInput.WasFocusLost))
        {
            Open(GameScreen.Paused);
            return false;
        }

        return Screen == GameScreen.Playing;
    }

    /// <summary>Goes from the lane into a corner, from where the player can come back.</summary>
    public void EnterFromLane(CornerEntry corner)
    {
        Enter(corner);
        IsFromLane = true;
    }

    /// <summary>Comes back to the lane.</summary>
    public void ReturnToLane()
    {
        Enter(FindLane());
    }

    /// <summary>Shows the page with the quests over the corner, which goes on after it.</summary>
    public void ShowQuests()
    {
        beforePage = (GameScreen.Playing, 0);
        Open(GameScreen.Quests);
        QuestsPage = createQuestsPage();
    }

    /// <summary>Shows the menu again that opened the manual.</summary>
    public void CloseManual()
    {
        if (Screen == GameScreen.Manual)
        {
            GoBackToMenu();
        }
    }

    /// <summary>Shows the new place in a list over the corner, which goes on after it.</summary>
    public void ShowResult(ResultsMenu page)
    {
        beforePage = (GameScreen.Playing, 0);
        Open(GameScreen.Results);
        ResultsPage = page;
    }

    private void StepResultsPage(ResultsMenu page, InputState input)
    {
        ResultsMenuResponse response = page.Step(input);
        MenuSounds = (response.HasMoved, response.IsLeaving);

        if (response.IsLeaving)
        {
            ResultsPage = null;
            GoBackToMenu();
        }
    }

    private void StepQuestsPage(QuestsMenu page, InputState input)
    {
        QuestsMenuResponse response = page.Step(input);
        MenuSounds = (response.HasMoved, response.IsLeaving);

        if (response.IsLeaving)
        {
            QuestsPage = null;
            GoBackToMenu();
        }
    }

    private void StepSettingsPage(SettingsMenu page, StepTime time, InputState input)
    {
        SettingsMenuResponse response = page.Step(time, input);
        RequestedFolder = response.FolderToShow;

        if (response.IsLeaving)
        {
            SettingsPage = null;
            GoBackToMenu();
        }
    }

    private void StepMenu(Menu<MenuAction> menu, in MenuInput input)
    {
        if (Screen == GameScreen.Paused && (input.IsPausePressed || input.IsBackPressed))
        {
            Open(GameScreen.Playing);
            return;
        }

        int before = menu.SelectedIndex;
        MenuAction? chosen = menu.Step(input).Chosen;
        MenuSounds = (menu.SelectedIndex != before, chosen is not null);

        if (chosen is MenuAction action)
        {
            Do(action);
        }
    }

    private void Do(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Again:
                Enter(Corner!);
                break;

            case MenuAction.Title:
                Corner = null;
                Open(GameScreen.Title);
                break;

            case MenuAction.Manual:
                OpenPage(GameScreen.Manual);
                break;

            case MenuAction.Results:
                OpenPage(GameScreen.Results);
                ResultsPage = createResultsPage();
                break;

            case MenuAction.Quests:
                OpenPage(GameScreen.Quests);
                QuestsPage = createQuestsPage();
                break;

            case MenuAction.StartStory:
                IsStoryRestartRequested = true;
                ReturnToLane();
                break;

            case MenuAction.BackToLane:
                ReturnToLane();
                break;

            case MenuAction.Settings:
                OpenPage(GameScreen.Settings);
                SettingsPage = createSettingsPage();
                break;

            case MenuAction.Licenses:
                AreLicensesRequested = true;
                break;

            case MenuAction.Quit:
                IsQuitRequested = true;
                break;

            default:
                Enter(CornerList.Find(action) ?? throw new InvalidOperationException($"No corner belongs to {action}."));
                break;
        }
    }

    private static CornerEntry FindLane()
    {
        return CornerList.Find(MenuAction.Lane) ?? throw new InvalidOperationException("There is no lane.");
    }

    private void Enter(CornerEntry corner)
    {
        Corner = corner;
        IsFromLane = false;
        VisitNumber++;
        Open(GameScreen.Playing);
    }

    private void Open(GameScreen screen)
    {
        // A menu saves while nothing is held down, so a change can still be waiting when the player leaves it.
        Settings.Save();
        Screen = screen;
        Menu = CreateMenu(screen);
    }

    /// <summary>Remembers the selected line, so that it is selected when the player comes back.</summary>
    private void OpenPage(GameScreen page)
    {
        beforePage = (Screen, Menu!.SelectedIndex);
        Open(page);
    }

    private void GoBackToMenu()
    {
        Open(beforePage.Screen);
        Menu?.Select(beforePage.SelectedIndex);
    }

    private Menu<MenuAction>? CreateMenu(GameScreen screen)
    {
        MenuScreen<MenuAction>? menuScreen = screen switch
        {
            GameScreen.Title => menus.Title,
            GameScreen.Paused => Corner?.Action == MenuAction.Lane ? menus.PausedInLane : IsFromLane ? menus.PausedFromLane : menus.Paused,
            _ => null,
        };
        return menuScreen is null ? null : CreateMenu(menuScreen);
    }

    private Menu<MenuAction> CreateMenu(MenuScreen<MenuAction> screen)
    {
        // A menu keeps the text size that it was made with, and the player can only change it on the page for settings.
        return new Menu<MenuAction>(screen, menus.Style.WithTextSize(Settings.Current.TextSize), Settings);
    }
}
