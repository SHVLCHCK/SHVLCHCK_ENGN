// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Texts;
using Shvlchck.Menus;

namespace Shvlchck.Games.CallASpade;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Playing,
    Paused,
    ChoosingGuest,
    DuelOver,
}

/// <summary>Leads from a duel into the menus and back. It knows nothing about keys, pictures or the rules.</summary>
internal sealed class GameFlow
{
    private MenusFile menus;
    private IReadOnlyList<Guest> guests;
    private Side winner;
    private int nearHoney;
    private int farHoney;
    private bool wasAgainstComputer;

    /// <summary>The screen from which the player went to the guests.</summary>
    private GameScreen screenBefore;

    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, IReadOnlyList<Guest> guests, SettingsKeeper settings, ComputerLevel level)
    {
        Level = level;
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        ThrowIfWrong(menus, guests);
        this.menus = menus;
        this.guests = guests;
    }

    public SettingsKeeper Settings { get; }

    /// <summary>How well the computer plays. The player changes it in the pause menu.</summary>
    public ComputerLevel Level { get; private set; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null while playing.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>True when the player asked in the last step for a new duel.</summary>
    public bool IsNewDuelRequested { get; private set; }

    /// <summary>The place of the guest that was chosen in the last step, or null for the same as before.</summary>
    public int? ChosenGuest { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Uses menus that were read again. An open menu begins at its first line.</summary>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake. Nothing has changed then.</exception>
    public void UseMenus(MenusFile newMenus, IReadOnlyList<Guest> newGuests)
    {
        ThrowIfWrong(newMenus, newGuests);
        menus = newMenus;
        guests = newGuests;
        Menu = CreateMenu();
    }

    /// <summary>Plays one step of the menu, or opens the pause menu.</summary>
    /// <returns>True when the duel goes on in this step. A button that closes the menu does nothing else.</returns>
    public bool Step(in MenuInput input)
    {
        IsNewDuelRequested = false;
        ChosenGuest = null;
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

    /// <summary>Opens the pause menu, such as for a button on the screen.</summary>
    public void Pause()
    {
        Open(GameScreen.Paused);
    }

    /// <summary>Shows who has won.</summary>
    /// <param name="side">Who has won.</param>
    /// <param name="honeyInFront">The honey of the player in front.</param>
    /// <param name="honeyAtBack">The honey of the other one.</param>
    /// <param name="isAgainstComputer">True when the computer played, and not one person for both sides.</param>
    public void ShowWinner(Side side, int honeyInFront, int honeyAtBack, bool isAgainstComputer)
    {
        winner = side;
        nearHoney = honeyInFront;
        farHoney = honeyAtBack;
        wasAgainstComputer = isAgainstComputer;
        Open(GameScreen.DuelOver);
    }

    /// <summary>Goes back to a duel, such as to one that began anew.</summary>
    public void ShowDuel()
    {
        Open(GameScreen.Playing);
    }

    /// <summary>The text below the heading of the menu, with the honey and the level in it.</summary>
    public string? GetNote()
    {
        return Menu?.Screen.Note is string note
            ? DuelTexts.Fill(note, ("near", nearHoney), ("far", farHoney), ("level", menus.Levels.GetName(Level)))
            : null;
    }

    private static MenuScreen<MenuAction> AddGuests(MenuScreen<MenuAction> screen, IReadOnlyList<Guest> guests)
    {
        return screen with
        {
            Items = [.. guests.Select(guest => new MenuItem<MenuAction> { Text = guest.MenuText, Action = MenuAction.Guest }), .. screen.Items],
        };
    }

    private void StepMenu(Menu<MenuAction> menu, in MenuInput input)
    {
        bool isBack = input.IsPausePressed || input.IsBackPressed;

        if (Screen == GameScreen.Paused && isBack)
        {
            ShowDuel();
            return;
        }

        if (Screen == GameScreen.ChoosingGuest && isBack)
        {
            Open(screenBefore);
            return;
        }

        Do(menu.Step(input).Chosen, menu.SelectedIndex);
    }

    private void Do(MenuAction? action, int line)
    {
        switch (action)
        {
            case MenuAction.Continue:
                ShowDuel();
                break;

            case MenuAction.PlayAgain:
                IsNewDuelRequested = true;
                ShowDuel();
                break;

            case MenuAction.ChooseGuest:
                screenBefore = Screen;
                Open(GameScreen.ChoosingGuest);
                break;

            case MenuAction.Guest:
                IsNewDuelRequested = true;
                ChosenGuest = line;
                ShowDuel();
                break;

            case MenuAction.ChangeLevel:
                Level = Level == ComputerLevel.Hard ? ComputerLevel.Easy : Level + 1;
                break;

            case MenuAction.Back:
                Open(screenBefore);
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
            GameScreen.ChoosingGuest => CreateMenu(AddGuests(menus.ChooseGuest, guests), menus),
            GameScreen.DuelOver => CreateMenu(GetResult(), menus),
            _ => null,
        };
    }

    private MenuScreen<MenuAction> GetResult()
    {
        return (winner, wasAgainstComputer) switch
        {
            (Side.Near, true) => menus.Won,
            (_, true) => menus.Lost,
            (Side.Near, false) => menus.NearWon,
            _ => menus.FarWon,
        };
    }

    private Menu<MenuAction> CreateMenu(MenuScreen<MenuAction> screen, MenusFile file)
    {
        return new Menu<MenuAction>(screen, file.Style, Settings);
    }

    private void ThrowIfWrong(MenusFile file, IReadOnlyList<Guest> newGuests)
    {
        _ = CreateMenu(file.Paused, file);
        _ = CreateMenu(AddGuests(file.ChooseGuest, newGuests), file);
        _ = CreateMenu(file.Won, file);
        _ = CreateMenu(file.Lost, file);
        _ = CreateMenu(file.NearWon, file);
        _ = CreateMenu(file.FarWon, file);
    }
}
