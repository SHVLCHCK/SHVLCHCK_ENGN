// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,
    Playing,
    Paused,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,
}

/// <summary>Leads from the title screen into the room and back. It knows nothing about pictures or sounds, or which key does what.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly Func<RoomVisit> createVisit;
    private readonly Func<SettingsMenu> createSettingsPage;

    /// <summary>The menu that opened the page for settings or the manual, and its selected line. Both show again after it.</summary>
    private (GameScreen Screen, int SelectedIndex) beforePage;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="createVisit">Puts her at the beginning of the room.</param>
    /// <param name="settings">What keeps the settings.</param>
    /// <param name="createSettingsPage">Creates the page for settings.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, Func<RoomVisit> createVisit, SettingsKeeper settings, Func<SettingsMenu> createSettingsPage)
    {
        this.menus = menus;
        this.createVisit = createVisit;
        this.createSettingsPage = createSettingsPage;
        Settings = settings;
        Visit = createVisit();

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(GameScreen.Paused);
        _ = createSettingsPage();
        Open(GameScreen.Title);
    }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null while playing, on the page for settings and in the manual.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>The page for settings while it is open, or null.</summary>
    public SettingsMenu? SettingsPage { get; private set; }

    /// <summary>What happens in the room.</summary>
    public RoomVisit Visit { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    /// <summary>The folder with the player's files when the player asked to see it in the last step, or null.</summary>
    public string? RequestedFolder { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Plays one step. It steps either the menu or the room, so that one button press never does both.</summary>
    /// <param name="direction">Where the player steers. Each part is from -1 to 1, and Y points away from the viewer.</param>
    /// <param name="isSwinging">Whether the player wants to swing the tool.</param>
    /// <param name="isChangingTool">Whether the player wants the next tool.</param>
    /// <param name="input">What the player does in the menus.</param>
    /// <returns>True when time went by in the room.</returns>
    public bool Step(Vector2 direction, bool isSwinging, bool isChangingTool, in MenuInput input)
    {
        AreLicensesRequested = false;

        if (Menu is not null)
        {
            StepMenu(Menu, input);
            return false;
        }

        if (input.IsPausePressed || input.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return false;
        }

        Visit.Step(direction, isSwinging, isChangingTool);
        return true;
    }

    /// <summary>Lets the player use the page for settings for one step. Call it instead of <see cref="Step"/> while the page is open.</summary>
    /// <param name="time">How long the step is.</param>
    /// <param name="input">What the player does. The page also needs a key that was pressed.</param>
    public void StepSettingsPage(StepTime time, InputState input)
    {
        if (SettingsPage is null)
        {
            return;
        }

        SettingsMenuResponse response = SettingsPage.Step(time, input);
        RequestedFolder = response.FolderToShow;

        if (response.IsLeaving)
        {
            SettingsPage = null;
            GoBackToMenu();
        }
    }

    /// <summary>Shows the menu again that opened the manual. She stays where she is.</summary>
    public void CloseManual()
    {
        if (Screen == GameScreen.Manual)
        {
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

        if (menu.Step(input).Chosen is MenuAction action)
        {
            Do(action);
        }
    }

    private void Do(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Play:
                Visit = createVisit();
                Open(GameScreen.Playing);
                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Title:
                Visit = createVisit();
                Open(GameScreen.Title);
                break;

            case MenuAction.Manual:
                OpenPage(GameScreen.Manual);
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
        }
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
            GameScreen.Paused => menus.Paused,
            _ => null,
        };

        // A menu keeps the text size that it was made with, and the player can only change it on the page for settings.
        MenuStyle style = menus.Style.WithTextSize(Settings.Current.TextSize);
        return menuScreen is null ? null : new Menu<MenuAction>(menuScreen, style, Settings);
    }
}
