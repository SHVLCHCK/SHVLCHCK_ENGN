// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    /// <summary>The map with all spaces. The game begins here.</summary>
    Map,

    /// <summary>The menu that opens in the middle of the map.</summary>
    Main,

    /// <summary>One of the spaces.</summary>
    Playing,

    Paused,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,
}

/// <summary>Leads from the map into a space and back. It knows nothing about pictures or sounds, or about what happens in a space.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly Func<SettingsMenu> createSettingsPage;

    /// <summary>The menu that opened a page, and its selected line. Both show again after it.</summary>
    private (GameScreen Screen, int SelectedIndex) beforePage;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="map">The map with all spaces.</param>
    /// <param name="settings">What keeps the settings.</param>
    /// <param name="createSettingsPage">Creates the page for settings.</param>
    /// <param name="firstSpace">The space to begin in, or null for the map.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, MapMenu map, SettingsKeeper settings, Func<SettingsMenu> createSettingsPage, SpaceEntry? firstSpace)
    {
        this.menus = menus;
        this.createSettingsPage = createSettingsPage;
        Map = map;
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(GameScreen.Main);
        _ = CreateMenu(GameScreen.Paused);
        _ = createSettingsPage();
        Open(GameScreen.Map);

        if (firstSpace is not null)
        {
            Enter(firstSpace);
        }
    }

    public MapMenu Map { get; }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null on the map, in a space and on a page.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>The page for settings while it is open, or null.</summary>
    public SettingsMenu? SettingsPage { get; private set; }

    /// <summary>The space where the player is, or null on the map.</summary>
    public SpaceEntry? Space { get; private set; }

    /// <summary>Whether the keys for the map and the pause belong to the space now. The game says it before each step.</summary>
    public bool DoesSpaceKeepKeys { get; set; }

    /// <summary>How often a space began. With a new number, the space has to be made anew.</summary>
    public int VisitNumber { get; private set; }

    /// <summary>What the map or a menu did in the last step, for its sounds.</summary>
    public (bool HasMoved, bool HasChosen) MenuSounds { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    /// <summary>The folder with the player's files when the player asked to see it in the last step, or null.</summary>
    public string? RequestedFolder { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <returns>Whether the space goes on too. A button press never does something in a menu and in the space.</returns>
    public bool Step(StepTime time, InputState input)
    {
        AreLicensesRequested = false;
        RequestedFolder = null;
        MenuSounds = default;

        if (SettingsPage is not null)
        {
            StepSettingsPage(SettingsPage, time, input);
            return false;
        }

        MenuInput menuInput = MenuInput.Read(input);

        if (Menu is not null)
        {
            StepMenu(Menu, menuInput);
            return false;
        }

        if (Screen == GameScreen.Map)
        {
            StepMap(menuInput);
            return false;
        }

        return Screen == GameScreen.Playing && !IsLeavingSpace(input, menuInput);
    }

    /// <summary>Shows the menu again that opened the manual.</summary>
    public void CloseManual()
    {
        if (Screen == GameScreen.Manual)
        {
            GoBackToMenu();
        }
    }

    private bool IsLeavingSpace(InputState input, in MenuInput menuInput)
    {
        if (!DoesSpaceKeepKeys && input.WasPressed("back-to-map"))
        {
            Do(MenuAction.Map);
            return true;
        }

        if ((!DoesSpaceKeepKeys && menuInput.IsPausePressed) || menuInput.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return true;
        }

        return false;
    }

    private void StepMap(in MenuInput input)
    {
        if (input.IsBackPressed)
        {
            Open(GameScreen.Main);
            return;
        }

        MapResponse response = Map.Step(input);
        MenuSounds = (response.HasMoved, false);

        if (response.Chosen is not MapPlace chosen)
        {
            return;
        }

        if (chosen.Entry is null)
        {
            Open(GameScreen.Main);
            MenuSounds = (false, true);
        }
        else if (chosen.Entry.Entrance is SpaceEntry entrance)
        {
            Enter(entrance);
            MenuSounds = (false, true);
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
        if (input.IsBackPressed || (input.IsPausePressed && Screen == GameScreen.Paused))
        {
            Open(Space is null ? GameScreen.Map : GameScreen.Playing);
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
            case MenuAction.Map:
                Space = null;
                Open(GameScreen.Map);
                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Again:
                Enter(Space!);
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

            default:
                throw new InvalidOperationException($"No code does {action}.");
        }
    }

    private void Enter(SpaceEntry space)
    {
        Space = space;
        VisitNumber++;

        // The player comes back to the same place on the map.
        Map.Select(space.Name);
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
            GameScreen.Main => menus.Main,
            GameScreen.Paused => menus.Paused,
            _ => null,
        };

        // A menu keeps the text size that it was made with, and the player can only change it on the page for settings.
        return menuScreen is null
            ? null
            : new Menu<MenuAction>(menuScreen, menus.Style.WithTextSize(Settings.Current.TextSize), Settings);
    }
}
