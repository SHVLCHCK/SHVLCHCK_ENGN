// 261226_code
// 261226_documentation
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Menus;

namespace Shvlchck.Games.Roadworks;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Driving,
    Paused,
}

/// <summary>Leads from driving into the pause menu and back. It knows nothing about cars, keys or pictures.</summary>
internal sealed class GameFlow
{
    private MenusFile menus;

    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, SettingsKeeper settings)
    {
        this.menus = menus;
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(menus);
    }

    public SettingsKeeper Settings { get; }

    /// <summary>The menu on the screen, or null while driving.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    public GameScreen Screen => Menu is null ? GameScreen.Driving : GameScreen.Paused;

    /// <summary>True when the player asked in the menu for the car to be put back.</summary>
    public bool IsPutBackRequested { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Uses menus that were read again. An open menu begins at its first line.</summary>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake.</exception>
    public void UseMenus(MenusFile newMenus)
    {
        Menu<MenuAction> newMenu = CreateMenu(newMenus);
        menus = newMenus;
        Menu = Menu is null ? null : newMenu;
    }

    /// <summary>Plays one step of the menu, or opens it.</summary>
    /// <returns>True when the car drives in this step. A button that closes the menu does nothing else.</returns>
    public bool Step(in MenuInput input)
    {
        IsPutBackRequested = false;
        AreLicensesRequested = false;

        if (Menu is not null)
        {
            StepMenu(Menu, input);
            return false;
        }

        if (input.IsPausePressed || input.WasFocusLost)
        {
            Menu = CreateMenu(menus);
            return false;
        }

        return true;
    }

    private void StepMenu(Menu<MenuAction> menu, in MenuInput input)
    {
        if (input.IsPausePressed || input.IsBackPressed)
        {
            Close();
            return;
        }

        switch (menu.Step(input).Chosen)
        {
            case MenuAction.Continue:
                Close();
                break;

            case MenuAction.PutBack:
                IsPutBackRequested = true;
                Close();
                break;

            case MenuAction.Licenses:
                AreLicensesRequested = true;
                break;

            case MenuAction.Quit:
                IsQuitRequested = true;
                break;
        }
    }

    private void Close()
    {
        // A menu saves while nothing is held down, so a change can still be waiting when the player leaves it.
        Settings.Save();
        Menu = null;
    }

    private Menu<MenuAction> CreateMenu(MenusFile file)
    {
        return new Menu<MenuAction>(file.Paused, file.Style, Settings);
    }
}
