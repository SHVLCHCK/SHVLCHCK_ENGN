// 270102_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>
/// Leads from one menu to the next and back: it makes the menu of each screen, and remembers which one opened a page. A game inherits
/// from it, and says which menu a screen has and what its lines do.
/// </summary>
/// <remarks>
/// It knows nothing about pictures, sounds or windows. After each step, the game looks at <see cref="MenuSounds"/>,
/// <see cref="RequestedFolder"/>, <see cref="AreLicensesRequested"/> and <see cref="IsQuitRequested"/>, and does what they say.
/// </remarks>
/// <typeparam name="TScreen">Everything that the player can see, such as the title screen, the game itself and each page.</typeparam>
/// <typeparam name="TAction">What the lines of the game's menus do.</typeparam>
public abstract class MenuFlow<TScreen, TAction>
    where TScreen : struct, Enum
    where TAction : struct, Enum
{
    private readonly PlayerPages pages;

    /// <summary>The screen that opened a page, and the selected line of its menu. Both show again after the page.</summary>
    private (TScreen Screen, int SelectedIndex) beforePage;

    private bool isReadingManual;

    /// <summary>Creates the flow. It shows nothing before <see cref="Begin"/>.</summary>
    /// <param name="pages">The pages that every game has.</param>
    protected MenuFlow(PlayerPages pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        this.pages = pages;
    }

    /// <summary>Gets what keeps the settings.</summary>
    public SettingsKeeper Settings => pages.Settings;

    /// <summary>Gets what the player sees.</summary>
    public TScreen Screen { get; private set; }

    /// <summary>Gets the menu on the screen, or null on a screen without one, such as the game itself or a page.</summary>
    public Menu<TAction>? Menu { get; private set; }

    /// <summary>Gets the page for settings while it is open, or null.</summary>
    public SettingsMenu? SettingsPage { get; private set; }

    /// <summary>Gets or sets what the menus did in the last step, for their sounds.</summary>
    public (bool HasMoved, bool HasChosen) MenuSounds { get; protected set; }

    /// <summary>Gets the folder with the player's files when the player asked to see it in the last step, or null.</summary>
    public string? RequestedFolder { get; private set; }

    /// <summary>Gets or sets whether the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; protected set; }

    /// <summary>Gets or sets whether the player wants to leave the game.</summary>
    public bool IsQuitRequested { get; protected set; }

    /// <summary>Lets the player use the page for settings for one step. Without an open page, it does nothing.</summary>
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
        MenuSounds = (response.HasMoved, response.HasChosen);

        if (response.IsLeaving)
        {
            GoBack();
        }
    }

    /// <summary>Shows the menu again that opened the manual. Without an open manual, it does nothing.</summary>
    public void CloseManual()
    {
        if (isReadingManual)
        {
            GoBack();
        }
    }

    /// <summary>Finds the menu of a screen.</summary>
    /// <param name="screen">The screen.</param>
    /// <returns>The menu, or null for a screen without one.</returns>
    protected abstract MenuScreen<TAction>? FindMenu(TScreen screen);

    /// <summary>
    /// Checks the menus of all screens and the page for settings, and shows the first screen. Call it at the end of the constructor, so
    /// that a mistake in a menu stops the game at the start, and not when the player gets there.
    /// </summary>
    /// <param name="firstScreen">The first screen.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    protected void Begin(TScreen firstScreen)
    {
        foreach (TScreen screen in Enum.GetValues<TScreen>())
        {
            CheckMenu(FindMenu(screen));
        }

        _ = pages.CreateSettingsMenu();
        Open(firstScreen);
    }

    /// <summary>Checks a menu that a screen has only sometimes. Call it for each of them at the start.</summary>
    /// <param name="menu">The menu, or null for none.</param>
    /// <exception cref="ShvlchckException">Thrown when the menu has a mistake, such as no lines.</exception>
    protected void CheckMenu(MenuScreen<TAction>? menu)
    {
        _ = CreateMenu(menu);
    }

    /// <summary>Forgets what the player asked for, and the sounds. Call it at the beginning of each step.</summary>
    protected void ForgetRequests()
    {
        MenuSounds = default;
        RequestedFolder = null;
        AreLicensesRequested = false;
    }

    /// <summary>Lets the player use the menu on the screen for one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <returns>What the line does that the player chose, or null.</returns>
    protected TAction? StepMenu(in MenuInput input)
    {
        if (Menu is null)
        {
            return null;
        }

        MenuResponse<TAction> response = Menu.Step(input);
        MenuSounds = (response.HasMoved, response.Chosen is not null);
        return response.Chosen;
    }

    /// <summary>Shows a screen, with its menu if it has one.</summary>
    /// <param name="screen">The screen.</param>
    protected virtual void Open(TScreen screen)
    {
        // A menu saves while nothing is held down, so a change can still be waiting when the player leaves it.
        Settings.Save();
        SettingsPage = null;
        isReadingManual = false;
        Screen = screen;
        Menu = CreateMenu(FindMenu(screen));
    }

    /// <summary>Shows a page, and remembers the screen before it with its selected line, for <see cref="GoBack"/>.</summary>
    /// <param name="page">The screen of the page.</param>
    protected void OpenPage(TScreen page)
    {
        beforePage = (Screen, Menu?.SelectedIndex ?? 0);
        Open(page);
    }

    /// <summary>Opens the page for settings. Call <see cref="StepSettingsPage"/> in each step while it is open.</summary>
    /// <param name="page">The screen of the page.</param>
    protected void OpenSettings(TScreen page)
    {
        OpenPage(page);
        SettingsPage = pages.CreateSettingsMenu();
    }

    /// <summary>Opens the page with the manual. The game draws and steps its <see cref="ManualMenu"/> until <see cref="CloseManual"/>.</summary>
    /// <param name="page">The screen of the page.</param>
    protected void OpenManual(TScreen page)
    {
        OpenPage(page);
        isReadingManual = true;
    }

    /// <summary>Shows the screen again that opened the page, with the same line selected.</summary>
    protected void GoBack()
    {
        Open(beforePage.Screen);
        Menu?.Select(beforePage.SelectedIndex);
    }

    private Menu<TAction>? CreateMenu(MenuScreen<TAction>? menu)
    {
        // A menu keeps the text size that it was made with, and the player can only change it on the page for settings.
        return menu is null ? null : new Menu<TAction>(menu, pages.Menus.Style.WithTextSize(Settings.Current.TextSize), Settings);
    }
}
