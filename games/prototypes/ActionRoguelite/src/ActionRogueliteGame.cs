// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.FightViews;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Story;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Graphics;
using Shvlchck.InventoryViews;
using Shvlchck.Manuals;
using Shvlchck.MapRooms;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>A heroine in the tunnels below the ground. This class connects the rules and menus to the player and the picture.</summary>
internal sealed class ActionRogueliteGame : Game
{
    private static readonly string[] DigitActions = [.. Enumerable.Range(0, 10).Select(digit => $"digit-{digit}")];

    /// <summary>Texts can also name the keys of these actions, although players cannot choose them.</summary>
    private static readonly string[] FixedActions = ["menu-select", .. InventoryInput.Commands.Select(command => command.Action)];

    private readonly GameData data;
    private readonly LookFile look;
    private readonly RoomLookFile roomLook;
    private readonly NightLookFile nightLook;
    private readonly Tunnels tunnels;
    private readonly FightFiles fight;
    private readonly StoryFile story;
    private readonly LandlordSpeech landlordSpeech;
    private readonly RoomView view;
    private readonly MenusFile menus;
    private readonly SafePlayerFiles playerFiles;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keys;
    private readonly GameManual manual;
    private readonly ManualScreen manualScreen;
    private const float CardVolume = 0.5f;

    private readonly FightLookFile fightLook;
    private readonly UpgradeLookFile upgradeLook;
    private readonly BagLookFile bagLook;
    private readonly InventoryLookFile bagPageLook;
    private readonly HallLookFile hallLook;
    private Vector2? pointer;
    private Conversation? conversation;
    private ScreenSize screenSize;
    private Devices? devices;

    /// <param name="start">What the engine gives the game.</param>
    /// <param name="triedRoom">A room in which the game begins at once, with every tool and jar, or null for the title screen. Then no night and no village is read or saved.</param>
    public ActionRogueliteGame(GameStart start, string? triedRoom = null)
    {
        data = start.Data;
        look = data.Read(LookFile.FileName, LookFile.Format);
        roomLook = RoomLookFile.Load(data);
        nightLook = data.Read(NightLookFile.FileName, NightLookFile.Format);
        fight = FightFiles.Load(data);
        tunnels = Tunnels.Load(data, roomLook, fight.Enemies);
        fightLook = data.Read(FightLookFile.FileName, FightLookFile.Format);
        upgradeLook = data.Read(UpgradeLookFile.FileName, UpgradeLookFile.Format);
        bagLook = BagLookFile.Load(data);
        bagPageLook = InventoryLookFile.Load(data, BagLookFile.PageFileName, fight.Carrying.CreateGrids().Grids);
        hallLook = data.Read(HallLookFile.FileName, HallLookFile.Format);
        story = data.Read(StoryFile.FileName, StoryFile.Format);
        landlordSpeech = new LandlordSpeech(story.Hall);
        int stepsPerSecond = data.ReadGameFile().StepsPerSecond;
        menus = data.Read(MenusFile.FileName, MenusFile.Format);

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        SettingsScreen page = data.Read(SettingsScreen.FileName, SettingsScreen.Format);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format), page);

        // The keys that the player chose count from the first step on.
        controls = start.Controls;
        keys = new ControlsKeeper(playerFiles, controls, menus.Keys);
        manual = GameManual.Open(data);
        manualScreen = data.Read(ManualScreen.FileName, ManualScreen.Format);
        NightRun run = new(tunnels, fight, new NightSave(triedRoom is null ? start.PlayerFiles : PlayerFiles.InMemory()), start.Random, stepsPerSecond);
        Flow = new GameFlow(
            menus,
            run,
            new NightWords(nightLook, bagLook),
            (night, isInPause) => new NightPage(tunnels, menus.Style, nightLook.Page, night.Night.Number, isInPause ? night.Night : null),
            settings,
            () => new SettingsMenu(settings, page, menus.Style, start.PlayerFiles, keys),
            choice => new CardPage(choice, menus.Style, upgradeLook.Cards, stepsPerSecond),
            holder => new BagPage(holder, bagPageLook, bagLook),
            wokeUp => new VillageVisit(
                new VillageStay(fight, run.Save), fight.Heroine.Walk, fight.Village.Map, stepsPerSecond, wokeUp),
            CreateTalk,
            new Storyteller(story, fight.Village, run.Save));

        if (triedRoom is not null)
        {
            Flow.TryRoom(triedRoom);
        }

        view = new RoomView(data.Read(ViewsFile.FileName, ViewsFile.Format), LightsFile.Load(data, roomLook), run.Visit, FindPlaceLight());
    }

    /// <summary>The screens that lead through the game.</summary>
    public GameFlow Flow { get; }

    /// <summary>The camera and the light.</summary>
    public RoomView View => view;

    /// <summary>The page with the manual, which the player opens from a menu.</summary>
    public ManualMenu ManualPage => GetDevices().ManualPage;

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        GraphicsDevice graphics = gameDevices.Graphics;
        Font menuFont = Font.Load(data, menus.Style.Font, graphics);
        Font font = Font.Load(data, look.Font, graphics);
        MenuPainter menuPainter = new(menus.Style, menuFont, graphics);
        PlainShapes shapes = new(graphics);
        int mostSoftWalls = tunnels.Rooms.Max(room => room.SoftWalls.Count());
        VillageFile village = fight.Village.File;
        Font talkFont = Font.Load(data, village.Talk.Font, graphics);
        Room hall = tunnels.Rooms.First(room => room.File.Kind == RoomKinds.Hall);
        RoomPicture picture = new(
            roomLook, look, fightLook, nightLook, upgradeLook.Supply, bagLook, hallLook, hall, fight, mostSoftWalls, data, gameDevices, font);

        VillagePicture villagePicture = new(story, fight.Village, look, picture.Shelf, picture.Models, data, gameDevices);

        devices = new Devices(
            gameDevices.Window,
            gameDevices.Mixer,
            gameDevices.Vibration,
            picture,
            font,
            menuPainter,
            new NightPagePainter(nightLook, menuPainter, shapes, picture.Shelf),
            new NightOverlay(
                nightLook, bagLook, tunnels.File.Fade.Color, font, shapes, new BossBar(data, "boss-bar.json", graphics), hallLook.Title),
            new CardPainter(upgradeLook, fight, menus.Style, menuFont, shapes, picture.Shelf),
            new SupplyPainter(upgradeLook.Supply, fight.Heroine.Jars, fight.Carrying.Items[CarryingRules.Cake].Picture, font, shapes, picture.Shelf),
            CreateBagPainter(graphics, menuFont, shapes, picture.Shelf),
            new CarryingSounds(bagLook.Sounds, data, gameDevices.Mixer),
            Sound.Load(data, upgradeLook.Cards.SelectSound),
            Sound.Load(data, upgradeLook.Cards.ChooseSound),
            new ManualMenu(
                manual, manualScreen, menus.Style, Font.Load(data, manualScreen.Font, graphics), graphics, Flow.Settings, keys),
            villagePicture,
            new VillagePainter(village.Texts, nightLook, font, shapes),
            talkFont,
            new ConversationPainter(village.Talk, talkFont, graphics),
            Sound.Load(data, village.Sounds.Build),
            Sound.Load(data, village.Sounds.Refuse),
            new StoryPainter(story, nightLook, font, shapes),
            new GameAudio(data, gameDevices.Mixer, data.ReadGameFile().StepsPerSecond, story.Voices));
        devices.Window.IsFullScreen = Settings.IsFullScreen;
    }

    private BagPainter CreateBagPainter(GraphicsDevice graphics, Font font, PlainShapes shapes, PictureShelf shelf)
    {
        Dictionary<string, Texture> pictures = fight.Carrying.Items.ToDictionary(item => item.Key, item => shelf.Get(item.Value.Picture));
        return new BagPainter(bagLook, bagPageLook.Colors, new InventoryPainter(graphics, bagPageLook, font, pictures), font, shapes);
    }

    /// <summary>What shows the room, for tests.</summary>
    internal RoomPicture Picture => GetDevices().Picture;

    /// <summary>What shows the last heart and what waits for her, for tests.</summary>
    internal VisitShow VisitShow => Picture.VisitShow;

    /// <summary>Finds where a place of the village is in the window, for tests that click it.</summary>
    internal Vector2 FindVillagePixel(Vector2 place)
    {
        return GetDevices().VillagePicture.Camera.WorldToScreen(RoomShapes.ToWorld(place), screenSize)
            ?? throw new InvalidOperationException($"The place {place} is behind the camera.");
    }

    /// <summary>Finds the name of the light that the room has in which she is.</summary>
    private string FindPlaceLight()
    {
        return roomLook.FindLight(Flow.Run.Place.Level, Flow.Run.Place.Kind);
    }

    private ConversationBox CreateTalk(VillageVisit visit)
    {
        Villager villager = fight.Village.File.Villagers.First(villager => villager.Word == visit.Target.Name);
        StoryFacts facts = new(Flow.Run.Save, visit.Stay.State);
        conversation = new(fight.Village.Conversations[villager.Conversation], facts.Has, facts.Add);
        return new ConversationBox(conversation, fight.Village.File.Talk, GetDevices().TalkFont, data.ReadGameFile().StepsPerSecond);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Devices loaded = GetDevices();
        bool wasFullScreen = Settings.IsFullScreen;

        // A page and the rest are never stepped together, so that one button press does not do two things.
        if (Flow.Screen == GameScreen.Manual)
        {
            StepManual(loaded, time, input);
        }
        else if (Flow.SettingsPage is not null)
        {
            Flow.StepSettingsPage(time, input);
        }
        else if (Flow.NightPage is not null)
        {
            Flow.StepNightPage(MenuInput.Read(input), FindTypedDigit(input));
        }
        else if (Flow.Screen == GameScreen.Belongings)
        {
            Flow.StepBelongings(MenuInput.Read(input));
        }
        else if (Flow.BagPage is BagPage bag)
        {
            Flow.StepBag(InventoryInput.Read(input));
            loaded.CarryingSounds.Play(bag.Page.Deed);
        }
        else if (Flow.Screen == GameScreen.Village)
        {
            StepVillage(loaded, time, input);
        }
        else
        {
            StepFlow(loaded, time, input);
        }

        pointer = input.MousePosition;
        StepAudio(loaded, time);

        view.Show(Flow.Visit, FindPlaceLight());
        ApplySettings(loaded, wasFullScreen);
        DoRequests(loaded);
    }

    /// <summary>The music follows what happens, and whoever speaks murmurs.</summary>
    private void StepAudio(Devices loaded, StepTime time)
    {
        bool isInHall = Flow.Village is null && Flow.Screen == GameScreen.Playing;

        if (isInHall || Flow.Village is not null)
        {
            landlordSpeech.Step(Flow.Village is null ? Flow.Visit.Hall : null, time.StepSeconds);
        }

        (string? who, string? words) = (Flow.Talk, Flow.Reading) switch
        {
            (ConversationBox, _) => (conversation?.Line?.Who, conversation?.Line?.Says),
            (_, StoryReading reading) => (reading.Page.Who is null ? null : story.Hall.Name, reading.Page.Text),
            _ => isInHall && landlordSpeech.Words is string said ? (story.Hall.Name, said) : (null, null),
        };

        loaded.Audio.Step(Flow, who, words);
    }

    /// <summary>Whether the player pressed something that turns a page of the story.</summary>
    private static bool IsTurningPage(InputState input, in MenuInput menu)
    {
        return menu.IsSelectPressed || menu.IsClickPressed || input.WasPressed("swing") || input.WasPressed("roll")
            || input.WasPressed("dig") || input.WasPressed("throw") || input.WasPressed("eat") || input.WasPressed(InventoryInput.Open);
    }

    private void StepFlow(Devices loaded, StepTime time, InputState input)
    {
        bool wasPlaying = Flow.Step(ReadWish(input), MenuInput.Read(input), input.WasPressed(InventoryInput.Open), input.WasPressed("swap"));
        view.Show(Flow.Visit, FindPlaceLight());

        if (wasPlaying)
        {
            StepView(input, time.StepSeconds);
            loaded.Picture.Step(Flow.Run, view, time.StepSeconds);
            loaded.CarryingSounds.Play(Flow.Visit);
        }
        else if (Flow.Visit.End == VisitEnd.ClimbedRope)
        {
            loaded.Picture.StepClimbing(Flow.Visit, view, time.StepSeconds);
        }

        PlayCardSounds(loaded);

        if (Flow.ChosenUpgrade is string upgrade)
        {
            loaded.Picture.ShowUpgrade(Flow.Visit, fight.Upgrades.Upgrades[upgrade].Name);
        }

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.ManualPage.Open();
        }
    }


    private void StepVillage(Devices loaded, StepTime time, InputState input)
    {
        MenuInput menu = MenuInput.Read(input);
        screenSize = menu.ScreenSize;
        bool isTalking = Flow.Talk is not null;
        Vector2? clicked = menu.IsClickPressed && input.MousePosition is Vector2 mouse
            && loaded.VillagePicture.Camera.ScreenToGround(mouse, menu.ScreenSize) is Vector3 ground
                ? new Vector2(ground.X, -ground.Z)
                : null;
        bool isTurning = IsTurningPage(input, menu);
        Flow.StepVillage(
            new VillageWish(
                ReadDirection(input),
                input.WasPressed("swing") || input.WasPressed("menu-select") && !input.WasPressed("pause"),
                clicked,
                new ConversationInput(menu.IsSelectPressed, menu.IsUpPressed, menu.IsDownPressed)
                {
                    IsClickPressed = menu.IsClickPressed,
                    Pointer = menu.Pointer,
                    ScreenSize = menu.ScreenSize,
                }),
            menu,
            input.WasPressed(InventoryInput.Open),
            isTurning);

        if (input.WasPressed("next-light"))
        {
            loaded.VillagePicture.ShowNextLight();
        }

        if (Flow.Village is VillageVisit visit)
        {
            StoryPage? page = Flow.Reading?.Page;
            loaded.VillagePicture.Step(
                visit, Flow.Talk is null ? null : visit.Target.Name, time.StepSeconds, FindLooked(page?.Looks), page?.ShowsLandlord == true);
        }

        if (Flow.VillageRequest == VillageRequest.Built)
        {
            loaded.Mixer.PlayEffect(loaded.BuildSound, CardVolume);
        }
        else if (Flow.VillageRequest == VillageRequest.Refused && !isTalking)
        {
            loaded.Mixer.PlayEffect(loaded.RefuseSound, CardVolume);
        }
    }

    /// <summary>Finds the place that a page of the story looks at.</summary>
    private Vector2? FindLooked(string? looks)
    {
        VillageFile village = fight.Village.File;
        return looks switch
        {
            null => null,
            "well" => VillageVisit.ToPlace(village.Well),
            "start" => VillageVisit.ToPlace(village.Start),
            _ => VillageVisit.ToPlace(fight.Village.Find(looks).At),
        };
    }

    private void PlayCardSounds(Devices loaded)
    {
        if (Flow.HasJustChosen)
        {
            loaded.Mixer.PlayEffect(loaded.ChooseSound, CardVolume);
        }
        else if (Flow.CardPage?.HasSelectionChanged == true && Flow.Screen == GameScreen.Playing)
        {
            loaded.Mixer.PlayEffect(loaded.SelectSound, CardVolume);
        }
    }

    private static int? FindTypedDigit(InputState input)
    {
        for (int digit = 0; digit < DigitActions.Length; digit++)
        {
            if (input.WasPressed(DigitActions[digit]))
            {
                return digit;
            }
        }

        return null;
    }

    private void StepView(InputState input, float seconds)
    {
        Vector2 feet = Flow.Visit.Feet;

        if (input.WasPressed("next-light"))
        {
            view.ShowNextLight();
        }

        view.Follow(feet, seconds);
    }

    private void StepManual(Devices loaded, StepTime time, InputState input)
    {
        ManualMenuResponse response = loaded.ManualPage.Step(time, input);

        // The page asked the player already.
        if (response.AddressToOpen is string address)
        {
            loaded.Window.ShowWebPage(address);
        }

        if (response.IsLeaving)
        {
            Flow.CloseManual();
        }
    }

    /// <summary>Does what the player asked for in this step.</summary>
    private void DoRequests(Devices loaded)
    {
        // Every exported game must let the player read these.
        if (Flow.AreLicensesRequested)
        {
            loaded.Window.ShowLicenses();
        }

        if (Flow.RequestedFolder is string folder)
        {
            loaded.Window.ShowFolder(folder);
        }

        if (Flow.IsQuitRequested)
        {
            loaded.Window.Close();
        }
    }

    protected override void Draw(Frame frame)
    {
        Devices loaded = GetDevices();

        // Behind a menu nothing moves, and drawing between the last two steps would make her tremble.
        if (Flow.Village is VillageVisit village)
        {
            loaded.VillagePicture.Draw(frame, village, Flow.Screen == GameScreen.Village ? frame.Blend : 1f);
        }
        else
        {
            loaded.Picture.Draw(frame, Flow.Run, view, Flow.Screen == GameScreen.Playing ? frame.Blend : 1f);
        }

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.MenuPainter.Draw(frame, loaded.ManualPage);
        }
        else if (Flow.SettingsPage is SettingsMenu settingsPage)
        {
            loaded.MenuPainter.Draw(frame, settingsPage);
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
        else if (Flow.NightPage is NightPage nightPage)
        {
            loaded.NightPainter.Draw(frame, nightPage, menus.Style.WithTextSize(Settings.TextSize), tunnels.File.Nights);
        }
        else if (Flow.Screen == GameScreen.Belongings)
        {
            loaded.CardPainter.DrawBelongings(frame, Flow.Run);
        }
        else if (Flow.BagPage is BagPage bag)
        {
            loaded.BagPainter.Draw(
                frame, bag, pointer, Settings.TextScale, text => NameKeys(text, loaded.Font.CanDraw), controls.IsGamepadInUse);
        }
        else if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu, menu.Screen.Note);
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
        else if (Flow.Village is not null && Flow.Reading is StoryReading reading)
        {
            loaded.StoryPainter.DrawPage(
                frame, reading.Page, Settings.TextScale, text => NameKeys(text, loaded.Font.CanDraw), controls.IsGamepadInUse);
        }
        else if (Flow.Village is VillageVisit walking)
        {
            loaded.VillagePainter.Draw(
                frame, walking, loaded.VillagePicture.LightEntry.Name, Settings.TextScale, text => NameKeys(text, loaded.Font.CanDraw), controls.IsGamepadInUse);

            if (Flow.Talk is ConversationBox talk)
            {
                loaded.TalkPainter.Draw(frame, talk);
            }
        }
        else
        {
            loaded.Picture.DrawHearts(frame, Flow.Run);
            loaded.SupplyPainter.Draw(frame, Flow.Run);

            if (Flow.CardPage is CardPage cards)
            {
                loaded.CardPainter.Draw(
                    frame, cards, Flow.Run, Settings.TextScale, text => NameKeys(text, loaded.Font.CanDraw), controls.IsGamepadInUse);
                return;
            }

            DrawHelp(frame, loaded.Font);
            loaded.BagPainter.DrawWordsOnGround(frame, Flow.Visit, view.GetCamera(frame.Blend), look.HelpHeight * frame.ScreenSize.Height * Settings.TextScale);
            loaded.Overlay.Draw(
                frame, Flow.Run, Settings.TextScale, text => NameKeys(text, loaded.Font.CanDraw), controls.IsGamepadInUse);

            if (landlordSpeech.Words is string said && Flow.Run.Cover == 0f)
            {
                loaded.StoryPainter.DrawSpeech(frame, said, Settings.TextScale);
            }
        }
    }

    /// <summary>
    /// Names the keys that are chosen now, or the buttons while the player uses a gamepad. It is only for drawing, because a recording
    /// does not know which device was used.
    /// </summary>
    /// <param name="canDraw">Says whether the font has a text.</param>
    internal string GetHelp(Func<string, bool> canDraw)
    {
        string help = look.HelpText
            .Replace("{light}", view.LightEntry.Name, StringComparison.Ordinal)
            .Replace("{tool}", Flow.Visit.Tool.Name, StringComparison.Ordinal)
            .Replace("{jar}", Flow.Run.Belongings.HasJar ? Flow.Visit.Jar.Name : "no jar", StringComparison.Ordinal);
        return NameKeys(help, canDraw);
    }

    private string NameKeys(string text, Func<string, bool> canDraw)
    {
        foreach (ChangeableAction action in menus.Keys.Actions)
        {
            text = text.Replace("{" + action.Action + "}", controls.GetName(action.Action, canDraw), StringComparison.Ordinal);
        }

        foreach (string action in FixedActions)
        {
            text = text.Replace("{" + action + "}", controls.GetName(action, canDraw), StringComparison.Ordinal);
        }

        return text;
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);

        if (Flow.Reading is StoryReading reading)
        {
            state.Add("page", reading.Page.Text);
        }

        state.Add("landlordSays", landlordSpeech.Words);
        devices?.Audio.Music.ReportState(state.AddGroup("music"));
        Flow.Menu?.ReportState(state);
        Flow.SettingsPage?.ReportState(state);
        Flow.NightPage?.ReportState(state);
        Flow.CardPage?.ReportState(state);
        Flow.BagPage?.Page.ReportState(state);
        if (Flow.Village is VillageVisit village)
        {
            GameState group = state.AddGroup("village");
            group.Add("feet", village.Feet);
            group.Add("near", village.Target.Kind);
            group.Add("nearName", village.Target.Name);
            group.Add("prompt", village.FindPrompt());
            group.Add("bricks", village.Stay.KeptBricks);
            group.Add("home", string.Join(", ", village.Stay.State.Home.Order(StringComparer.Ordinal)));

            foreach (VillageBuilding building in village.Stay.Rules.Buildings)
            {
                group.Add(building.Name, village.Stay.State.GetLevel(building.Name));
            }

            Flow.Talk?.ReportState(state.AddGroup("talk"));
        }

        state.Add("night", Flow.Run.Night.Number);
        state.Add("place", Flow.Run.Night.Place);
        state.Add("kind", Flow.Run.Place.Kind);
        state.Add("room", Flow.Visit.Room.Name);
        state.Add("isMirrored", Flow.Visit.Room.IsMirrored);
        state.Add("areWaysOpen", Flow.Visit.Ways.AreOpen);
        state.Add("isAtRope", Flow.Visit.IsAtRope);
        state.Add("hasFoundThing", Flow.Visit.HasFoundThing);

        if (Flow.Screen == GameScreen.Manual)
        {
            ManualPage.ReportState(state);
        }

        state.Add("feet", Flow.Visit.Feet);
        state.Add("heading", Flow.Visit.Heading);
        state.Add("tool", Flow.Visit.Tool.Name);
        state.Add("jar", Flow.Visit.Jar.Name);
        state.Add("jarsLeft", Flow.Visit.JarsLeft);
        state.Add("bricks", Flow.Run.Bricks);
        state.Add("keptBricks", Flow.Run.KeptBricks);
        state.Add("cakes", Flow.Run.Belongings.Cakes);
        state.Add("worn", string.Join(", ", Flow.Run.Belongings.ListWorn()));
        state.Add("onGround", string.Join(", ", Flow.Visit.Ground.All.Select(thing => $"{thing.Stack.Count} {thing.Stack.Thing}")));
        state.Add("news", Flow.Visit.News.Kind);
        state.Add("upgrades", string.Join(", ", Flow.Run.Upgrades.OrderBy(upgrade => upgrade.Key, StringComparer.Ordinal).Select(upgrade => $"{upgrade.Key} {upgrade.Value}")));
        state.Add("isWon", Flow.Visit.IsWon);
        state.Add("beaten", Flow.Visit.BeatenCount);
        state.Add("holes", Flow.Visit.Holes.All.Length);
        Flow.Visit.Hall?.ReportState(state.AddGroup("hall"));
        Flow.Visit.Fight.ReportState(state.AddGroup("fight"));
        Flow.Visit.Enemies.ReportState(state.AddGroup("enemies"));
        state.Add("light", view.LightEntry.Name);
        state.Add("playerFileProblem", playerFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private RoomWish ReadWish(InputState input)
    {
        return new RoomWish(
            view.Steer(ReadDirection(input)),
            input.WasPressed("swing"),
            input.WasPressed("roll"),
            input.WasPressed("dig"),
            input.WasPressed("next-tool"),
            input.WasPressed("throw"),
            input.WasPressed("next-jar"),
            input.WasPressed("eat"));
    }

    private static Vector2 ReadDirection(InputState input)
    {
        return new Vector2(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.GetStrength("move-up") - input.GetStrength("move-down"));
    }

    /// <summary>The volumes count at once. The window changes only when the player switches it, because it may refuse.</summary>
    private void ApplySettings(Devices loaded, bool wasFullScreen)
    {
        loaded.Mixer.MusicVolume = Settings.MusicLoudness;
        loaded.Mixer.EffectsVolume = Settings.EffectsLoudness;
        loaded.Mixer.VoicesVolume = Settings.EffectsLoudness;
        loaded.Vibration.PlayerStrength = Settings.VibrationShare;
        loaded.Picture.IsCalm = Settings.IsCalm == true;
        loaded.VillagePicture.IsCalm = Settings.IsCalm == true;
        loaded.Window.IsSilentInBackground = Settings.IsSilentInBackground == true;

        if (Settings.IsFullScreen != wasFullScreen)
        {
            loaded.Window.IsFullScreen = Settings.IsFullScreen;
        }
    }

    private void DrawHelp(Frame frame, Font font)
    {
        ScreenSize screen = frame.ScreenSize;
        float lineHeight = look.HelpHeight * screen.Height * Settings.TextScale;

        frame.DrawOnScreen(new Text(font, GetHelp(font.CanDraw))
        {
            LineHeight = lineHeight,
            Position = new Vector3(screen.Width / 2f, screen.Height - (lineHeight * 1.5f), 0f),
            Alignment = TextAlignment.Center,
            Color = look.HelpColor,
        });
    }


    private Devices GetDevices()
    {
        return devices ?? throw new InvalidOperationException("The engine plays and draws only after loading.");
    }

    /// <summary>What exists only after loading.</summary>
    private sealed record Devices(
        GameWindow Window,
        SoundMixer Mixer,
        GamepadVibration Vibration,
        RoomPicture Picture,
        Font Font,
        MenuPainter MenuPainter,
        NightPagePainter NightPainter,
        NightOverlay Overlay,
        CardPainter CardPainter,
        SupplyPainter SupplyPainter,
        BagPainter BagPainter,
        CarryingSounds CarryingSounds,
        Sound SelectSound,
        Sound ChooseSound,
        ManualMenu ManualPage,
        VillagePicture VillagePicture,
        VillagePainter VillagePainter,
        Font TalkFont,
        ConversationPainter TalkPainter,
        Sound BuildSound,
        Sound RefuseSound,
        StoryPainter StoryPainter,
        GameAudio Audio);
}
