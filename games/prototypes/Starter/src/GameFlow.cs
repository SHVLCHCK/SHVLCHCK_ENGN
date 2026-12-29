// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Starter;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,
    Playing,
    Paused,
    Result,

    /// <summary>The page on which players choose their keys and buttons.</summary>
    Keys,
}

/// <summary>Leads from the title screen into a round and back. It knows nothing about pictures or sounds, or which key does what.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly RulesFile rules;
    private readonly ControlsKeeper controls;

    /// <summary>The menu that opened the page for keys, which shows again after it.</summary>
    private (GameScreen Screen, Menu<MenuAction>? Menu) beforeKeys;

    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, RulesFile rules, SettingsKeeper settings, ControlsKeeper controls)
    {
        this.menus = menus;
        this.rules = rules;
        this.controls = controls;
        Settings = settings;
        Match = new Match(rules);

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(GameScreen.Paused);
        _ = CreateMenu(GameScreen.Result);
        Open(GameScreen.Title);
    }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null while playing and on the page for keys.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>The page for keys and buttons while it is open, or null.</summary>
    public ControlsMenu? KeysPage { get; private set; }

    /// <summary>The round that is played now, or the one that ended last.</summary>
    public Match Match { get; private set; }

    /// <summary>True when the thing ran into an edge in the last step.</summary>
    public bool HasBumped { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Plays one step. It steps either the menu or the round, so that one button press never does both.</summary>
    /// <param name="direction">Where the player steers. Each part is from -1 to 1, and Y points up.</param>
    /// <param name="input">What the player does in the menus.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(Vector2 direction, in MenuInput input, float seconds)
    {
        HasBumped = false;
        AreLicensesRequested = false;

        if (Menu is null)
        {
            StepRound(direction, input, seconds);
        }
        else
        {
            StepMenu(Menu, input);
        }
    }

    /// <summary>Lets the player use the page for keys for one step. Call it instead of <see cref="Step"/> while the page is open.</summary>
    /// <param name="time">How long the step is.</param>
    /// <param name="input">What the player does. The page also needs the key that was pressed.</param>
    public void StepKeysPage(StepTime time, InputState input)
    {
        if (KeysPage is not null && KeysPage.Step(time, input).IsLeaving)
        {
            KeysPage = null;
            (Screen, Menu) = beforeKeys;
        }
    }

    /// <summary>The text below the heading of the menu, with the numbers of the round in it.</summary>
    public string? GetNote()
    {
        return Menu?.Screen.Note?.Replace("{bumps}", Match.Bumps.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void StepRound(Vector2 direction, in MenuInput input, float seconds)
    {
        if (input.IsPausePressed || input.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return;
        }

        Match.Step(direction, seconds);
        HasBumped = Match.HasBumped;

        if (Match.IsOver)
        {
            Open(GameScreen.Result);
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
                Match = new Match(rules);
                Open(GameScreen.Playing);
                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Title:
                Match = new Match(rules);
                Open(GameScreen.Title);
                break;

            case MenuAction.Keys:
                OpenKeysPage();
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

    /// <summary>Keeps the menu as it is, so that the same line is selected when the player comes back.</summary>
    private void OpenKeysPage()
    {
        Settings.Save();
        beforeKeys = (Screen, Menu);
        Screen = GameScreen.Keys;
        Menu = null;
        KeysPage = new ControlsMenu(controls, menus.Style);
    }

    private Menu<MenuAction>? CreateMenu(GameScreen screen)
    {
        MenuScreen<MenuAction>? menuScreen = screen switch
        {
            GameScreen.Title => menus.Title,
            GameScreen.Paused => menus.Paused,
            GameScreen.Result => menus.Result,
            _ => null,
        };
        return menuScreen is null ? null : new Menu<MenuAction>(menuScreen, menus.Style, Settings);
    }
}
