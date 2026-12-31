// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Story;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.InventoryViews;
using Shvlchck.LevelPlans;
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

    /// <summary>The menu after she beat the Landlord and climbed up.</summary>
    NightWon,

    /// <summary>The menu after she was beaten.</summary>
    NightBeaten,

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

    /// <summary>She walks in the village, or talks there.</summary>
    Village,

    /// <summary>The menu at the well.</summary>
    Well,

    /// <summary>The pause menu in the village.</summary>
    VillagePaused,
}

/// <summary>What the player wants in the village in one step.</summary>
/// <param name="Steering">Where the player steers. Y points away from the viewer.</param>
/// <param name="IsUsing">Whether the player wants to use what she stands near.</param>
/// <param name="Clicked">The place on the ground that the player clicked, or null.</param>
/// <param name="Talk">What the player does while somebody talks.</param>
internal readonly record struct VillageWish(Vector2 Steering, bool IsUsing, Vector2? Clicked = null, ConversationInput Talk = default);

/// <summary>Leads from the title screen into the tunnels and back. It knows nothing about pictures or sounds, or which key does what.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly Func<NightRun, bool, NightPage> createNightPage;
    private readonly Func<SettingsMenu> createSettingsPage;
    private readonly Func<UpgradeChoice, CardPage> createCardPage;
    private readonly Func<IBagHolder, BagPage> createBagPage;
    private readonly Func<bool, VillageVisit> createVillage;
    private readonly Func<VillageVisit, ConversationBox> createTalk;

    /// <summary>The screen that the bag was opened from.</summary>
    private GameScreen beforeBag;
    private readonly NightWords words;
    private readonly Storyteller story;
    private bool isSomethingRising;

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
    /// <param name="createVillage">Creates a walk through the village. It gets whether she comes because she was beaten.</param>
    /// <param name="createTalk">Creates the box of who she stands near in a walk through the village.</param>
    /// <param name="story">Chooses the pages of the story that are due.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(
        MenusFile menus,
        NightRun run,
        NightWords words,
        Func<NightRun, bool, NightPage> createNightPage,
        SettingsKeeper settings,
        Func<SettingsMenu> createSettingsPage,
        Func<UpgradeChoice, CardPage> createCardPage,
        Func<IBagHolder, BagPage> createBagPage,
        Func<bool, VillageVisit> createVillage,
        Func<VillageVisit, ConversationBox> createTalk,
        Storyteller story)
    {
        this.story = story;
        this.createVillage = createVillage;
        this.createTalk = createTalk;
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
        _ = CreateMenu(GameScreen.NightWon);
        _ = CreateMenu(GameScreen.NightBeaten);
        _ = CreateMenu(GameScreen.Well);
        _ = CreateMenu(GameScreen.VillagePaused);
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

    /// <summary>The walk through the village while she is there, also while a menu or page lies over it, or null.</summary>
    public VillageVisit? Village { get; private set; }

    /// <summary>What somebody says to her, or null.</summary>
    public ConversationBox? Talk { get; private set; }

    /// <summary>The pages of the story that she reads now in the village, or null.</summary>
    public StoryReading? Reading { get; private set; }

    /// <summary>What the last step in the village asks the game to do.</summary>
    public VillageRequest VillageRequest { get; private set; }

    /// <summary>Whether she took a card in the last step.</summary>
    public bool HasJustChosen => ChosenUpgrade is not null;

    /// <summary>The upgrade of the card that she took in the last step, or null.</summary>
    public string? ChosenUpgrade { get; private set; }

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
    /// <param name="isSwapping">Whether the player wants other upgrades than the three on the cards.</param>
    /// <returns>True when time went by in the room.</returns>
    public bool Step(in RoomWish wish, in MenuInput input, bool isOpeningBag = false, bool isSwapping = false)
    {
        ForgetRequests();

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
            StepCards(CardPage, input, isSwapping);
            return false;
        }

        if (isOpeningBag && Run.CanOpenBag)
        {
            OpenBag(Run);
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
            // She reads first what the night brought. Beaten, she wakes beside the well after that.
            Open(Run.WasBeaten ? GameScreen.NightBeaten : Run.Visit.Hall?.IsOver == true ? GameScreen.NightWon : GameScreen.NightOver);
        }

        return true;
    }

    /// <summary>Plays one step in the village. Call it instead of <see cref="Step"/> while the screen is the village.</summary>
    /// <param name="wish">What the player wants in the village.</param>
    /// <param name="input">What the player does in the menus.</param>
    /// <param name="isOpeningBag">Whether the player wants to open the bag and the chest.</param>
    /// <param name="isTurningPage">Whether the player pressed something that turns a page of the story.</param>
    public void StepVillage(in VillageWish wish, in MenuInput input, bool isOpeningBag = false, bool isTurningPage = false)
    {
        ForgetRequests();

        if (Screen != GameScreen.Village || Village is null)
        {
            return;
        }

        if (Reading is not null && !input.WasFocusLost)
        {
            // While she reads, the village waits. The button that leaves all pages does not pause.
            Reading.Step(isTurningPage, input.IsPausePressed || input.IsBackPressed);
            Reading = Reading.IsOver ? null : Reading;
        }
        else if (input.IsPausePressed || input.WasFocusLost)
        {
            Open(GameScreen.VillagePaused);
        }
        else if (Talk is not null)
        {
            Talk.Step(wish.Talk);
            Talk = Talk.IsOver ? null : Talk;
        }
        else if (isOpeningBag)
        {
            OpenBag(Village.Stay);
        }
        else
        {
            VillageRequest = Village.Step(wish.Steering, wish.IsUsing, wish.Clicked);
            DoVillageRequest(Village);

            // The pages come when the new building stands, and not while it still rises.
            if (isSomethingRising && Village.RisenShare >= 1f)
            {
                isSomethingRising = false;
                Reading = story.FindDue(Village.Stay.State);
            }
        }
    }

    private void DoVillageRequest(VillageVisit village)
    {
        switch (VillageRequest)
        {
            case VillageRequest.Well:
                Open(GameScreen.Well);
                break;

            case VillageRequest.Chest:
                OpenBag(village.Stay);
                break;

            case VillageRequest.Talk:
                Talk = createTalk(village);
                break;

            case VillageRequest.Built:
                isSomethingRising = true;
                break;
        }
    }

    private void ForgetRequests()
    {
        AreLicensesRequested = false;
        ChosenUpgrade = null;
        VillageRequest = VillageRequest.None;
    }

    private void OpenBag(IBagHolder holder)
    {
        beforeBag = Screen;
        Open(GameScreen.Bag);
        BagPage = createBagPage(holder);
    }

    private void EnterVillage(bool wokeUp)
    {
        Village = createVillage(wokeUp);
        Talk = null;
        isSomethingRising = false;
        Reading = story.FindDue(Village.Stay.State);
        Open(GameScreen.Village);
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
    public void StepBag(in InventoryInput input)
    {
        if (BagPage?.Step(input) == true)
        {
            (BagPage.Holder as VillageStay)?.Store();
            BagPage = null;
            Open(beforeBag);
        }
    }

    private void StepCards(CardPage page, in MenuInput input, bool isSwapping)
    {
        // A click on the button must not take the card above it.
        if (Run.CanSwap && ((isSwapping && page.CanChoose) || page.IsClickOnSwap(input)))
        {
            Run.Swap();
            ShowCards();
        }
        else if (page.Step(input) is int card)
        {
            ChosenUpgrade = Run.Choice!.Names[card];
            Run.Choose(card);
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

        if (Screen is GameScreen.Well or GameScreen.VillagePaused && (input.IsPausePressed || input.IsBackPressed))
        {
            Open(GameScreen.Village);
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
                    EnterVillage(wokeUp: false);
                }
                else
                {
                    Open(GameScreen.Saved);
                }

                break;

            case MenuAction.Continue:
                Open(Screen == GameScreen.VillagePaused ? GameScreen.Village : GameScreen.Playing);
                break;

            case MenuAction.Village:
                if (Screen == GameScreen.Saved)
                {
                    Run.GiveUp();
                }

                if (Village is null)
                {
                    EnterVillage(wokeUp: Screen == GameScreen.NightBeaten);
                }
                else
                {
                    Open(GameScreen.Village);
                }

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

    /// <summary>Begins at once in one room, to try it.</summary>
    /// <param name="room">The name of its file without the ending. With <c>@2</c> behind it, it is as on the second level.</param>
    public void TryRoom(string room)
    {
        string[] parts = room.Split('@');
        string roomName = parts[0];
        int level = 1;

        if (parts.Length > 2 || (parts.Length == 2 && !(int.TryParse(parts[1], CultureInfo.InvariantCulture, out level) && level is >= 1 and <= 9)))
        {
            throw DataMistake.In("rooms", $"'{room}' does not name a room. Write only its name, such as 'wide-hall', or also the level, such as 'wide-hall@3'.");
        }

        if (!Run.HasRoom(roomName))
        {
            throw DataMistake.In("rooms", $"There is no room '{roomName}'. Its name is that of its file without the ending, such as 'landlords-hall'.");
        }

        Run.TryRoom(roomName, level: level - 1);
        Open(GameScreen.Playing);
    }

    private void Open(GameScreen screen)
    {
        // A menu saves while nothing is held down, so a change can still be waiting when the player leaves it.
        Settings.Save();
        ShowCards();

        // The village is left for the title screen and for the tunnels.
        if (screen is GameScreen.Title or GameScreen.Playing)
        {
            Village = null;
            Talk = null;
            Reading = null;
        }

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
            GameScreen.NightWon => menus.NightWon,
            GameScreen.NightBeaten => menus.NightBeaten,
            GameScreen.Well => menus.Well,
            GameScreen.VillagePaused => menus.VillagePaused,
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

    /// <summary>Names what is still missing in the village.</summary>
    private string FindMissing()
    {
        Village.VillageState state = Run.Save.ReadVillage();
        string[] missing = [.. Run.VillageRules.Buildings.Where(building => !state.IsHome(building.Name)).Select(building => building.Lost)];
        return missing.Length == 0 ? Run.VillageRules.File.Texts.NothingMissing : string.Join(", ", missing);
    }

    /// <summary>Puts the numbers of the night into a text of a menu.</summary>
    private string Fill(string text, GameScreen screen)
    {
        (SavedNight night, NightTally tally) = screen == GameScreen.Saved && Run.FindSaved() is SavedNight saved
            ? (saved, saved.Tally)
            : (Run.Night, Run.Tally);
        LevelPlanPlace place = Run.FindPlace(night);
        return words.Fill(text, place, night.Number, tally)
            .Replace("{reached}", words.Fill(words.FindPlace(place), place, night.Number, tally), StringComparison.Ordinal)
            .Replace("{missing}", screen is GameScreen.NightOver or GameScreen.NightWon or GameScreen.NightBeaten ? FindMissing() : "", StringComparison.Ordinal)
            .Replace("{bricks}", (Run.IsOver ? Run.BroughtHome : Run.Bricks).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{kept}", Run.KeptBricks.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
