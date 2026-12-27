// 261227_code
// 261227_documentation
using System.Globalization;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Menus;

namespace Shvlchck.Games.TurnedEarth;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Playing,
    Paused,
    BattleOver,
}

/// <summary>Leads from a battle into the menus and back. It knows nothing about keys, pictures or the rules.</summary>
internal sealed class GameFlow
{
    private MenusFile menus;
    private Side winner;
    private int rounds;
    private string reason = "";

    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, SettingsKeeper settings, ComputerLevel level)
    {
        Level = level;
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        ThrowIfWrong(menus);
        this.menus = menus;
    }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>How well the computer plays. A change counts from its next turn on.</summary>
    public ComputerLevel Level { get; private set; }

    /// <summary>The menu on the screen, or null while playing.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>True when the player asked in the last step for the battle to begin again.</summary>
    public bool IsNewBattleRequested { get; private set; }

    /// <summary>True when the player asked in the last step for the next battle.</summary>
    public bool IsNextBattleRequested { get; private set; }

    /// <summary>The name of the battle, for the menus.</summary>
    public string BattleTitle { get; set; } = "";

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Uses menus that were read again. An open menu begins at its first line.</summary>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake. Nothing has changed then.</exception>
    public void UseMenus(MenusFile newMenus)
    {
        ThrowIfWrong(newMenus);
        menus = newMenus;
        Menu = CreateMenu();
    }

    /// <summary>Plays one step of the menu, or opens the pause menu.</summary>
    /// <returns>True when the battle goes on in this step. A button that closes the menu does nothing else.</returns>
    public bool Step(in MenuInput input)
    {
        IsNewBattleRequested = false;
        IsNextBattleRequested = false;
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

        return true;
    }

    /// <summary>Shows who has won.</summary>
    /// <param name="side">The winner.</param>
    /// <param name="roundCount">How many rounds it took.</param>
    /// <param name="why">Why the battle is over, or <see cref="BattleEnd.None"/> when nothing is to be said.</param>
    /// <param name="protectedName">The name of whoever had to stay, for the text.</param>
    /// <param name="lastRound">The last round of the battle, for the text.</param>
    /// <param name="more">A sentence more, or null.</param>
    public void ShowWinner(
        Side side, int roundCount, BattleEnd why = BattleEnd.None, string protectedName = "", int lastRound = 0, string? more = null)
    {
        reason = menus.Endings.GetText(why)
            .Replace("{who}", protectedName, StringComparison.Ordinal)
            .Replace("{last}", lastRound.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        reason = more is null ? reason : $"{reason} {more}";
        winner = side;
        rounds = roundCount;
        Open(GameScreen.BattleOver);
    }

    /// <summary>Goes back to a battle, such as to one that began anew.</summary>
    public void ShowBattle()
    {
        Open(GameScreen.Playing);
    }

    /// <summary>The text below the heading of the menu, with the number of rounds and the level in it.</summary>
    public string? GetNote()
    {
        return Menu?.Screen.Note?
            .Replace("{rounds}", rounds.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{level}", menus.Levels.GetName(Level), StringComparison.Ordinal)
            .Replace("{battle}", BattleTitle, StringComparison.Ordinal)
            .Replace("{reason}", reason, StringComparison.Ordinal)
            .Trim('\n');
    }

    private void StepMenu(Menu<MenuAction> menu, in MenuInput input)
    {
        if (Screen == GameScreen.Paused && (input.IsPausePressed || input.IsBackPressed))
        {
            ShowBattle();
            return;
        }

        switch (menu.Step(input).Chosen)
        {
            case MenuAction.Continue:
                ShowBattle();
                break;

            case MenuAction.BeginAgain:
                IsNewBattleRequested = true;
                ShowBattle();
                break;

            case MenuAction.NextBattle:
                IsNextBattleRequested = true;
                ShowBattle();
                break;

            case MenuAction.ChangeLevel:
                Level = Level == ComputerLevel.Hard ? ComputerLevel.Easy : Level + 1;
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
        Menu = CreateMenu();
    }

    private Menu<MenuAction>? CreateMenu()
    {
        return Screen switch
        {
            GameScreen.Paused => CreateMenu(menus.Paused, menus),
            GameScreen.BattleOver => CreateMenu(winner == Side.Villagers ? menus.VillagersWon : menus.RaidersWon, menus),
            _ => null,
        };
    }

    private Menu<MenuAction> CreateMenu(MenuScreen<MenuAction> screen, MenusFile file)
    {
        return new Menu<MenuAction>(screen, file.Style, Settings);
    }

    private void ThrowIfWrong(MenusFile file)
    {
        _ = CreateMenu(file.Paused, file);
        _ = CreateMenu(file.VillagersWon, file);
        _ = CreateMenu(file.RaidersWon, file);
    }
}
