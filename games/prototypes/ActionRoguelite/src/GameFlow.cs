// 261231_code
// 261231_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,
    Playing,
    Paused,

    /// <summary>The question whether the saved night goes on.</summary>
    Saved,

    /// <summary>The menu after she climbed a rope.</summary>
    NightOver,

    /// <summary>The page with the map of a night.</summary>
    Night,

    /// <summary>The page that lists what she has with her.</summary>
    Belongings,

    /// <summary>The page with the bag, the storage chest and what she wears.</summary>
    Bag,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,
}

/// <summary>Leads from the title screen into the tunnels and back. It knows nothing about pictures or sounds, or which key does what.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly Func<NightRun, bool, NightPage> createNightPage;
    private readonly Func<SettingsMenu> createSettingsPage;
    private readonly Func<UpgradeChoice, CardPage> createCardPage;
    private readonly Func<NightRun, BagPage> createBagPage;
    private readonly NightWords words;

    /// <summary>The menu that opened a page, and its selected line. Both show again after it.</summary>
    private (GameScreen Screen, int SelectedIndex) beforePage;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="run">The night in the tunnels.</param>
    /// <param name="words">Puts the numbers of the night into the texts of the menus.</param>
    /// <param name="createNightPage">Creates the page with the map. It gets whether the page belongs to a pause.</param>
    /// <param name="settings">What keeps the settings.</param>
    /// <param name="createSettingsPage">Creates the page for settings.</param>
    /// <param name="createCardPage">Creates the page with the cards for an offer.</param>
    /// <param name="createBagPage">Creates the page with the bag.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(
        MenusFile menus,
        NightRun run,
        NightWords words,
        Func<NightRun, bool, NightPage> createNightPage,
        SettingsKeeper settings,
        Func<SettingsMenu> createSettingsPage,
        Func<UpgradeChoice, CardPage> createCardPage,
        Func<NightRun, BagPage> createBagPage)
    {
        this.menus = menus;
        this.words = words;
        this.createNightPage = createNightPage;
        this.createSettingsPage = createSettingsPage;
        this.createCardPage = createCardPage;
        this.createBagPage = createBagPage;
        Settings = settings;
        Run = run;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(GameScreen.Paused);
        _ = CreateMenu(GameScreen.Saved);
        _ = CreateMenu(GameScreen.NightOver);
        _ = createNightPage(run, false);
        _ = createSettingsPage();
        Open(GameScreen.Title);
    }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null while playing and on the pages.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>The page for settings while it is open, or null.</summary>
    public SettingsMenu? SettingsPage { get; private set; }

    /// <summary>The page with the map while it is open, or null.</summary>
    public NightPage? NightPage { get; private set; }

    /// <summary>The page with the cards while she can choose an upgrade, or null. A pause can lie on top of it.</summary>
    public CardPage? CardPage { get; private set; }

    /// <summary>The page with the bag while it is open, or null.</summary>
    public BagPage? BagPage { get; private set; }

    /// <summary>Whether she took a card in the last step.</summary>
    public bool HasJustChosen { get; private set; }

    /// <summary>The night in the tunnels.</summary>
    public NightRun Run { get; }

    /// <summary>What happens in the room.</summary>
    public RoomVisit Visit => Run.Visit;

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    /// <summary>The folder with the player's files when the player asked to see it in the last step, or null.</summary>
    public string? RequestedFolder { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Plays one step. It steps either the menu or the room, so that one button press never does both.</summary>
    /// <param name="wish">What the player wants in the room.</param>
    /// <param name="input">What the player does in the menus.</param>
    /// <param name="isOpeningBag">Whether the player wants to open the bag.</param>
    /// <returns>True when time went by in the room.</returns>
    public bool Step(in RoomWish wish, in MenuInput input, bool isOpeningBag = false)
    {
        AreLicensesRequested = false;
        HasJustChosen = false;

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

        if (CardPage is not null)
        {
            StepCards(CardPage, input);
            return false;
        }

        if (isOpeningBag && Run.CanOpenBag)
        {
            Open(GameScreen.Bag);
            BagPage = createBagPage(Run);
            return false;
        }

        Run.Step(wish);

        if (isOpeningBag)
        {
            Run.Visit.RefuseBag();
        }

        ShowCards();

        if (Run.IsOver)
        {
            Open(GameScreen.NightOver);
        }

        return true;
    }

    /// <summary>Lets the player look at what she has. Call it instead of <see cref="Step"/> while the page is open.</summary>
    /// <param name="input">What the player does.</param>
    public void StepBelongings(in MenuInput input)
    {
        if (Screen == GameScreen.Belongings && (input.IsBackPressed || input.IsPausePressed || input.IsSelectPressed || input.IsClickPressed))
        {
            GoBackToMenu();
        }
    }

    /// <summary>Lets the player use the page with the bag for one step. Call it instead of <see cref="Step"/> while the page is open.</summary>
    /// <param name="input">What the player does.</param>
    public void StepBag(in BagInput input)
    {
        if (BagPage?.Step(input) == true)
        {
            BagPage = null;
            Open(GameScreen.Playing);
        }
    }

    private void StepCards(CardPage page, in MenuInput input)
    {
        if (page.Step(input) is int card)
        {
            Run.Choose(card);
            HasJustChosen = true;
            ShowCards();
        }
    }

    /// <summary>The cards belong to one offer. When the night changes, they go with it.</summary>
    private void ShowCards()
    {
        if (CardPage?.Choice != Run.Choice)
        {
            CardPage = Run.Choice is UpgradeChoice choice ? createCardPage(choice) : null;
        }
    }

    /// <summary>Lets the player use the page with the map for one step. Call it instead of <see cref="Step"/> while the page is open.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="typedDigit">A digit that the player typed, or null.</param>
    public void StepNightPage(in MenuInput input, int? typedDigit)
    {
        if (NightPage is null)
        {
            return;
        }

        NightPageResponse response = NightPage.Step(input, typedDigit);

        if (response.NightToPlay is int number)
        {
            NightPage = null;
            Run.Begin(number);
            Open(GameScreen.Playing);
        }
        else if (response.IsLeaving)
        {
            NightPage = null;
            GoBackToMenu();
        }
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

        if (Screen == GameScreen.Saved && input.IsBackPressed)
        {
            Open(GameScreen.Title);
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
                if (Run.FindSaved() is null)
                {
                    Run.BeginNew();
                    Open(GameScreen.Playing);
                }
                else
                {
                    Open(GameScreen.Saved);
                }

                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.GoOn:
                Run.GoOn();
                Open(GameScreen.Playing);
                break;

            case MenuAction.NewNight:
                Run.BeginNew();
                Open(GameScreen.Playing);
                break;

            case MenuAction.SameNight:
                Run.Begin(Run.Night.Number);
                Open(GameScreen.Playing);
                break;

            case MenuAction.ChooseNight:
                OpenPage(GameScreen.Night);
                NightPage = createNightPage(Run, false);
                break;

            case MenuAction.ShowNight:
                OpenPage(GameScreen.Night);
                NightPage = createNightPage(Run, true);
                break;

            case MenuAction.Belongings:
                OpenPage(GameScreen.Belongings);
                break;

            case MenuAction.Title:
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
        ShowCards();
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
            GameScreen.Saved => menus.Saved,
            GameScreen.NightOver => menus.NightOver,
            _ => null,
        };

        if (menuScreen is null)
        {
            return null;
        }

        // A menu keeps the text size that it was made with, and the player can only change it on the page for settings.
        MenuStyle style = menus.Style.WithTextSize(Settings.Current.TextSize);
        return new Menu<MenuAction>(
            menuScreen with { Heading = Fill(menuScreen.Heading, screen), Note = menuScreen.Note is string note ? Fill(note, screen) : null }, style, Settings);
    }

    /// <summary>Puts the numbers of the night into a text of a menu.</summary>
    private string Fill(string text, GameScreen screen)
    {
        (SavedNight night, NightTally tally) = screen == GameScreen.Saved && Run.FindSaved() is SavedNight saved
            ? (saved, saved.Tally)
            : (Run.Night, Run.Tally);
        return words.Fill(text, Run.FindPlace(night), night.Number, tally)
            .Replace("{bricks}", (Run.IsOver ? Run.BroughtHome : Run.Bricks).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{kept}", Run.KeptBricks.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
