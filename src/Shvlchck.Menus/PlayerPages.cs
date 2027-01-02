// 270102_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;

namespace Shvlchck.Menus;

/// <summary>The pages that every game has: settings, keys and buttons, and the manual, with what the player chose on them.</summary>
public sealed class PlayerPages
{
    private readonly GameData data;
    private readonly PlayerFiles playerFiles;
    private readonly SettingsScreen settingsScreen;
    private readonly GameManual? manual;
    private readonly ManualScreen? manualScreen;

    private PlayerPages(GameData data, GameMenus menus, PlayerFiles playerFiles, ChosenControls controls)
    {
        this.data = data;
        this.playerFiles = playerFiles;
        Menus = menus;

        // A damaged file or a full disk must not keep the player from playing.
        Files = new SafePlayerFiles(playerFiles);
        settingsScreen = data.Read(SettingsScreen.FileName, SettingsScreen.Format);
        Settings = new SettingsKeeper(Files, data.Read(PlayerSettings.FileName, PlayerSettings.Format), settingsScreen);

        // The keys that the player chose count from the first step on.
        Keys = new ControlsKeeper(Files, controls, menus.Keys);

        // A mistake in the manual stops the game at the start, and not when the window is open already.
        if (data.ReadGameFile().ShowsManual == true)
        {
            manual = GameManual.Open(data);
            manualScreen = data.Read(ManualScreen.FileName, ManualScreen.Format);
        }
    }

    /// <summary>Gets the player's files, for everything that the game keeps. A damaged one counts as none.</summary>
    public SafePlayerFiles Files { get; }

    /// <summary>Gets what keeps the player's settings.</summary>
    public SettingsKeeper Settings { get; }

    /// <summary>Gets what keeps the keys and buttons that the player chose.</summary>
    public ControlsKeeper Keys { get; }

    /// <summary>Gets the texts, places and colors of the menus.</summary>
    internal GameMenus Menus { get; }

    /// <summary>
    /// Reads the pages and what the player chose on them. The game's data needs <c>settings-page.json</c> and <c>settings.json</c>.
    /// </summary>
    /// <param name="data">The game's data.</param>
    /// <param name="menus">The file with the menus of the game.</param>
    /// <param name="playerFiles">The player's files, which a game gets as <c>start.PlayerFiles</c>.</param>
    /// <param name="controls">The controls of the game, which a game gets as <c>start.Controls</c>.</param>
    /// <returns>The pages.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake. The message says how to correct it.</exception>
    public static PlayerPages Load(GameData data, GameMenus menus, PlayerFiles playerFiles, ChosenControls controls)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(menus);
        ArgumentNullException.ThrowIfNull(playerFiles);
        ArgumentNullException.ThrowIfNull(controls);
        return new PlayerPages(data, menus, playerFiles, controls);
    }

    /// <summary>Creates the page for settings, with the one for keys and buttons. Its first line is selected.</summary>
    /// <returns>The page.</returns>
    /// <exception cref="ShvlchckException">Thrown when the page has a mistake, such as a line without choices.</exception>
    public SettingsMenu CreateSettingsMenu()
    {
        return new SettingsMenu(Settings, settingsScreen, Menus.Style, playerFiles, Keys);
    }

    /// <summary>
    /// Loads the page with the manual. Its texts and places are in <c>manual-page.json</c> of the game's data, and <c>game.json</c> needs
    /// <c>"showsManual": true</c>.
    /// </summary>
    /// <param name="graphics">The graphics card, which gets the letters and pictures of the page.</param>
    /// <returns>The page, which shows the list of all pages.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake, or when the font lacks a character.</exception>
    public ManualMenu LoadManualMenu(GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ManualScreen screen = manualScreen ?? data.Read(ManualScreen.FileName, ManualScreen.Format);
        Font font = Menus.Style.Look is null ? Font.Load(data, screen.Font, graphics) : Font.LoadSharp(data, screen.Font, graphics);
        return new ManualMenu(manual ?? GameManual.Open(data), screen, Menus.Style, font, graphics, Settings, Keys);
    }
}
