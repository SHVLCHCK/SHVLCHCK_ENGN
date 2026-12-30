// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;
using Shvlchck.Music;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>The small frame around the corners: the title screen, the settings, the manual, and the corner where the player is.</summary>
internal sealed class CommonGroundGame : Game
{
    private readonly GameData data;
    private readonly MenusFile menus;
    private readonly SafePlayerFiles playerFiles;
    private readonly RandomNumbers random;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keys;
    private readonly ResultsBook results;
    private readonly GameManual manual;
    private readonly ManualScreen manualScreen;
    private readonly int stepsPerSecond;
    private readonly bool showsBoxes;
    private Devices? devices;
    private int shownVisit;

    /// <param name="start">What the engine gives to a game.</param>
    /// <param name="firstCorner">The corner to begin in, or null for the title screen.</param>
    public CommonGroundGame(GameStart start, CornerEntry? firstCorner = null)
    {
        data = start.Data;
        random = start.Random;
        showsBoxes = start.ShowsBoxes;
        menus = data.Read(MenusFile.FileName, MenusFile.Format);
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        SettingsScreen page = data.Read(SettingsScreen.FileName, SettingsScreen.Format);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format), page);

        // The keys that the player chose count from the first step on.
        controls = start.Controls;
        keys = new ControlsKeeper(playerFiles, controls, menus.Keys);
        results = new ResultsBook(data, playerFiles, menus, settings, stepsPerSecond);
        manual = GameManual.Open(data);
        manualScreen = data.Read(ManualScreen.FileName, ManualScreen.Format);
        Flow = new GameFlow(
            menus, settings, () => new SettingsMenu(settings, page, menus.Style, start.PlayerFiles, keys), results.CreatePage, firstCorner);
    }

    /// <summary>The screens that lead through the game.</summary>
    public GameFlow Flow { get; }

    /// <summary>The corner where the player is, or null on the title screen.</summary>
    public ICorner? Corner { get; private set; }

    /// <summary>The music, which exists only after loading.</summary>
    public GameMusic Music => GetDevices().Music;

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        GraphicsDevice graphics = gameDevices.Graphics;
        MenuPainter menuPainter = new(menus.Style, Font.Load(data, menus.Style.Font, graphics), graphics);
        ManualMenu manualPage = new(
            manual, manualScreen, menus.Style, Font.Load(data, manualScreen.Font, graphics), graphics, Flow.Settings, keys);

        devices = new Devices(
            gameDevices.Window,
            gameDevices.Mixer,
            CornerMusic.Load(data, gameDevices.Mixer, stepsPerSecond),
            graphics,
            menuPainter,
            manualPage,
            new HelpText(data, controls, menus.Keys, Flow.Settings, graphics),
            Sound.Load(data, menus.MoveSound),
            Sound.Load(data, menus.SelectSound));
        devices.Window.IsFullScreen = Settings.IsFullScreen;
        OpenCorner(devices);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Devices loaded = GetDevices();
        bool wasFullScreen = Settings.IsFullScreen;

        bool wasReading = Flow.Screen == GameScreen.Manual;

        // This goes on in the manual too, because it forgets the sounds and requests of the step before.
        bool isPlaying = Flow.Step(time, input);

        if (wasReading)
        {
            StepManual(loaded, time, input);
        }
        else if (isPlaying)
        {
            Corner!.Step(input);
            ShowNewResult(Corner.Result);
        }
        else if (Flow.Screen == GameScreen.Manual)
        {
            loaded.ManualPage.Open();
        }

        OpenCorner(loaded);
        ApplySettings(loaded, wasFullScreen);
        CornerMusic.Step(loaded.Music, Flow.Screen, Flow.Corner is not null);
        DoRequests(loaded);
    }

    protected override void Draw(Frame frame)
    {
        Devices loaded = GetDevices();
        frame.Clear(menus.Background);

        // Behind a menu nothing moves, and drawing between the last two steps would make everything tremble.
        if (Flow.Screen is GameScreen.Playing or GameScreen.Paused || Flow is { Screen: GameScreen.Results, Corner: not null })
        {
            Corner!.Draw(frame, Flow.Screen == GameScreen.Playing ? frame.Blend : 1f);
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
        else if (Flow.ResultsPage is ResultsMenu resultsPage)
        {
            loaded.MenuPainter.Draw(frame, resultsPage);
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
        else if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu);
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);
        state.Add("corner", Flow.Corner?.Name);
        Flow.Menu?.ReportState(state);
        Flow.SettingsPage?.ReportState(state);
        Flow.ResultsPage?.ReportState(state);

        if (Flow.Screen == GameScreen.Manual)
        {
            GetDevices().ManualPage.ReportState(state);
        }

        Corner?.ReportState(state);
        devices?.Music.ReportState(state.AddGroup("music"));
        results.ReportState(state.AddGroup("records"));
        state.Add("playerFileProblem", playerFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private void ShowNewResult(CornerResult? result)
    {
        if (results.Follow(result) is ResultsMenu page)
        {
            Flow.ShowResult(page);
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

    /// <summary>Makes the corner that the player entered, and takes away the one that they left.</summary>
    private void OpenCorner(Devices loaded)
    {
        bool isOther = Flow.Corner is not null && Flow.VisitNumber != shownVisit;

        if (isOther || Flow.Corner is null)
        {
            Corner?.Dispose();
            Corner = null;
        }

        if (isOther)
        {
            shownVisit = Flow.VisitNumber;
            loaded.Music.CalmDown();
            CornerTools tools = new(
                data, loaded.Graphics, loaded.Mixer, loaded.Music, random, loaded.Help, stepsPerSecond, showsBoxes);
            Corner = Flow.Corner!.Create(tools);
        }
    }

    /// <summary>Does what the player asked for in this step, and plays the sounds of the menus.</summary>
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
        GameMusic Music,
        GraphicsDevice Graphics,
        MenuPainter MenuPainter,
        ManualMenu ManualPage,
        HelpText Help,
        Sound MoveSound,
        Sound SelectSound);
}
