// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Files;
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

    /// <summary>The screen from which the player went to the guests.</summary>
    private GameScreen screenBefore;

    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, IReadOnlyList<Guest> guests, SettingsKeeper settings)
    {
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        ThrowIfWrong(menus, guests);
        this.menus = menus;
        this.guests = guests;
    }

    public SettingsKeeper Settings { get; }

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
    public void ShowWinner(Side side, int honeyInFront, int honeyAtBack)
    {
        winner = side;
        nearHoney = honeyInFront;
        farHoney = honeyAtBack;
        Open(GameScreen.DuelOver);
    }

    /// <summary>Goes back to a duel, such as to one that began anew.</summary>
    public void ShowDuel()
    {
        Open(GameScreen.Playing);
    }

    /// <summary>The text below the heading of the menu, with the honey in it.</summary>
    public string? GetNote()
    {
        return Menu?.Screen.Note is string note ? DuelTexts.Fill(note, ("near", nearHoney), ("far", farHoney)) : null;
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
            GameScreen.DuelOver => CreateMenu(winner == Side.Near ? menus.NearWon : menus.FarWon, menus),
            _ => null,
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
        _ = CreateMenu(file.NearWon, file);
        _ = CreateMenu(file.FarWon, file);
    }
}
