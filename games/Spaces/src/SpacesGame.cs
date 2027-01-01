// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces;

/// <summary>The small frame around the spaces: the map, the settings, the manual, and the space where the player is.</summary>
internal sealed class SpacesGame : Game
{
    private const string ScreenTextFileName = "placeholder_screen-text.json";

    private readonly GameData data;
    private readonly MenusFile menus;
    private readonly MapLook mapLook;
    private readonly PlayerFiles playerFiles;
    private readonly SafePlayerFiles safeFiles;
    private readonly RandomNumbers random;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keys;
    private readonly GameManual manual;
    private readonly ManualScreen manualScreen;
    private readonly int stepsPerSecond;
    private readonly bool showsBoxes;
    private Devices? devices;
    private int shownVisit;

    /// <param name="start">What the engine gives to a game.</param>
    /// <param name="firstSpace">The space to begin in, or null for the map.</param>
    /// <param name="failing">The spaces whose tests fail, or null for none. The map shows them red.</param>
    public SpacesGame(GameStart start, SpaceEntry? firstSpace = null, IReadOnlySet<string>? failing = null)
    {
        data = start.Data;
        random = start.Random;
        showsBoxes = start.ShowsBoxes;
        menus = data.Read(MenusFile.FileName, MenusFile.Format);
        mapLook = data.Read(MapLook.FileName, MapLook.Format);
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = start.PlayerFiles;
        safeFiles = new SafePlayerFiles(playerFiles);
        SettingsScreen page = data.Read(SettingsScreen.FileName, SettingsScreen.Format);
        SettingsKeeper settings = new(safeFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format), page);

        // The keys that the player chose count from the first step on.
        controls = start.Controls;
        keys = new ControlsKeeper(safeFiles, controls, menus.Keys);
        manual = GameManual.Open(data);
        manualScreen = data.Read(ManualScreen.FileName, ManualScreen.Format);

        MapMenu map = new(new SpaceMap(SpaceList.All, mapLook, failing ?? new HashSet<string>()), mapLook);
        Flow = new GameFlow(
            menus, map, settings, () => new SettingsMenu(settings, page, menus.Style, playerFiles, keys), firstSpace);
    }

    /// <summary>The screens that lead through the game.</summary>
    public GameFlow Flow { get; }

    /// <summary>The space where the player is, or null on the map.</summary>
    public ISpace? Space { get; private set; }

    /// <summary>The page with the manual, which the player opens from a menu.</summary>
    public ManualMenu ManualPage => GetDevices().ManualPage;

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        GraphicsDevice graphics = gameDevices.Graphics;
        ManualMenu manualPage = new(
            manual, manualScreen, menus.Style, Font.Load(data, manualScreen.Font, graphics), graphics, Flow.Settings, keys);

        ScreenText words = new(data, ScreenTextFileName, controls, menus.Keys, Flow.Settings, graphics);
        devices = new Devices(
            gameDevices.Window,
            gameDevices.Mixer,
            new MapPainter(data, mapLook, graphics),
            new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, graphics), graphics),
            manualPage,
            words,
            new SpaceTools(
                data,
                gameDevices.Window,
                playerFiles,
                graphics,
                new BlockPainter(data, graphics),
                new RoomPainter(data, graphics),
                new WorldPainter(data, graphics),
                gameDevices.Mixer,
                random,
                stepsPerSecond,
                showsBoxes,
                words.NameControls,
                keys),
            Sound.Load(data, menus.MoveSound),
            Sound.Load(data, menus.SelectSound));
        devices.Window.IsFullScreen = Settings.IsFullScreen;
        OpenSpace(devices);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Devices loaded = GetDevices();
        bool wasFullScreen = Settings.IsFullScreen;
        bool wasReading = Flow.Screen == GameScreen.Manual;

        Flow.DoesSpaceKeepKeys = Space?.KeepsAllKeys == true;

        // This goes on in the manual too, because it forgets the sounds and requests of the step before.
        bool isPlaying = Flow.Step(time, input);

        if (!isPlaying)
        {
            Space?.Rest();
        }

        if (wasReading)
        {
            StepManual(loaded, time, input);
        }
        else if (isPlaying)
        {
            Space!.Step(input);
        }
        else if (Flow.Screen == GameScreen.Manual)
        {
            loaded.ManualPage.Open();
        }

        OpenSpace(loaded);
        ApplySettings(loaded, wasFullScreen);
        DoRequests(loaded);
    }

    protected override void Draw(Frame frame)
    {
        Devices loaded = GetDevices();
        frame.Clear(mapLook.Background);

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.MenuPainter.Draw(frame, loaded.ManualPage);
        }
        else if (Flow.SettingsPage is SettingsMenu settingsPage)
        {
            loaded.MenuPainter.Draw(frame, settingsPage);
            loaded.MenuPainter.DrawProblem(frame, safeFiles.Problem, menus.PlayerFiles);
        }
        else
        {
            DrawSpaceOrMap(frame, loaded);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);
        state.Add("space", Flow.Space?.Name);
        Flow.Map.ReportState(state);
        Flow.Menu?.ReportState(state);
        Flow.SettingsPage?.ReportState(state);

        if (Flow.Screen == GameScreen.Manual)
        {
            ManualPage.ReportState(state);
        }

        if (Space is not null)
        {
            state.Add("topText", Space.TopText);
            Space.ReportState(state);
        }

        state.Add("playerFileProblem", safeFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private void DrawSpaceOrMap(Frame frame, Devices loaded)
    {
        ScreenText words = loaded.Words;

        if (Space is null)
        {
            loaded.MapPainter.Draw(frame, Flow.Map, Settings.TextScale, words.NameControls);
        }
        else
        {
            // Behind a menu nothing moves, and drawing between the last two steps would make everything tremble.
            Space.Draw(frame, Flow.Screen == GameScreen.Playing ? frame.Blend : 1f);
        }

        if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu);
            loaded.MenuPainter.DrawProblem(frame, safeFiles.Problem, menus.PlayerFiles);
        }
        else if (Space is not null)
        {
            WriteLine(frame, words, Space.TopText, isAtTop: true);
            WriteLine(frame, words, Space.HelpText, isAtTop: false);
        }
    }

    /// <summary>A space that says nothing now, such as while a page is open, gets no dark area either.</summary>
    private static void WriteLine(Frame frame, ScreenText words, string text, bool isAtTop)
    {
        if (text.Length > 0)
        {
            words.Draw(frame, words.NameControls(text), isAtTop);
        }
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

    /// <summary>Makes the space that the player entered, and forgets the one that they left.</summary>
    private void OpenSpace(Devices loaded)
    {
        if (Flow.Space is null)
        {
            CloseSpace();
        }
        else if (Flow.VisitNumber != shownVisit)
        {
            CloseSpace();
            shownVisit = Flow.VisitNumber;

            // The files of a space are read while somebody plays. When a player changed one of them and made a mistake, the space is made
            // again with the original file.
            Space = data.ReadChecked(() => Flow.Space.Create!(loaded.Tools));
        }
    }

    /// <summary>A space with a room in 3D frees its shapes on the graphics card.</summary>
    private void CloseSpace()
    {
        (Space as IDisposable)?.Dispose();
        Space = null;
    }

    /// <summary>Does what the player asked for in this step, and plays the sounds of the map and the menus.</summary>
    private void DoRequests(Devices loaded)
    {
        (bool hasMoved, bool hasChosen) = Flow.MenuSounds;

        if (hasMoved || hasChosen)
        {
            loaded.Mixer.PlayEffect(hasChosen ? loaded.SelectSound : loaded.MoveSound);
        }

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

    /// <summary>The volumes count at once. The window changes only when the player switches it, because it may refuse.</summary>
    private void ApplySettings(Devices loaded, bool wasFullScreen)
    {
        loaded.Mixer.MusicVolume = Settings.MusicLoudness;
        loaded.Mixer.EffectsVolume = Settings.EffectsLoudness;
        loaded.Mixer.VoicesVolume = Settings.VoicesLoudness;
        loaded.Window.IsSilentInBackground = Settings.IsSilentInBackground == true;

        if (Settings.IsFullScreen != wasFullScreen)
        {
            loaded.Window.IsFullScreen = Settings.IsFullScreen;
        }
    }

    private Devices GetDevices()
    {
        return devices ?? throw new InvalidOperationException("The engine plays and draws only after loading.");
    }

    /// <summary>What exists only after loading.</summary>
    private sealed record Devices(
        GameWindow Window,
        SoundMixer Mixer,
        MapPainter MapPainter,
        MenuPainter MenuPainter,
        ManualMenu ManualPage,
        ScreenText Words,
        SpaceTools Tools,
        Sound MoveSound,
        Sound SelectSound);
}
