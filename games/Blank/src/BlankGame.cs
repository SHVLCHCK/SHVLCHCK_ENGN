// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
// Only with the music.
using Shvlchck.Music;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Blank;

/// <summary>The frame around the places of the game: the title screen, the settings, the manual, and the place where the player is.</summary>
internal sealed class BlankGame : Game
{
    private const string ScreenTextFileName = "screen-text.json";

    // Only with the music.
    private const string MusicFileName = "music/music.json";

    private readonly GameData data;
    private readonly MenusFile menus;
    private readonly PlayerFiles playerFiles;
    private readonly PlayerPages pages;
    private readonly RandomNumbers random;
    private readonly ChosenControls controls;
    private readonly int stepsPerSecond;
    private readonly bool showsBoxes;
    private Devices? devices;
    private int shownVisit;

    /// <param name="start">What the engine gives to a game.</param>
    /// <param name="firstSpace">The place to begin in, or null for the title screen.</param>
    public BlankGame(GameStart start, SpaceEntry? firstSpace = null)
    {
        data = start.Data;
        random = start.Random;
        showsBoxes = start.ShowsBoxes;
        menus = data.Read(MenusFile.FileName, MenusFile.Format);
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;

        playerFiles = start.PlayerFiles;
        controls = start.Controls;
        pages = PlayerPages.Load(data, menus, playerFiles, controls);
        Flow = new GameFlow(menus, SpaceList.All, pages, firstSpace);
    }

    /// <summary>The screens that lead through the game.</summary>
    public GameFlow Flow { get; }

    /// <summary>The place where the player is, or null on the title screen.</summary>
    public ISpace? Space { get; private set; }

    /// <summary>The page with the manual, which the player opens from a menu.</summary>
    public ManualMenu ManualPage => GetDevices().ManualPage;

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        GraphicsDevice graphics = gameDevices.Graphics;
        ScreenText words = ScreenText.Load(data, ScreenTextFileName, controls, menus.Keys, Flow.Settings, graphics);
        devices = new Devices(
            gameDevices.Window,
            gameDevices.Mixer,
            new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, graphics), graphics),
            pages.LoadManualMenu(graphics),
            words,
            new SpaceTools(
                data,
                gameDevices.Window,
                playerFiles,
                graphics,
                new PlaceholderPainters(data, graphics, stepsPerSecond),
                gameDevices.Mixer,
                random,
                stepsPerSecond,
                showsBoxes,
                words.NameControls,
                pages.Keys),
            Sound.Load(data, menus.MoveSound),
            Sound.Load(data, menus.SelectSound));

        // Only with the music.
        devices.Music = GameMusic.Load(data, MusicFileName, gameDevices.Mixer, stepsPerSecond);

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

            if (Space.IsOver)
            {
                Flow.LeaveSpace();
            }
        }
        else if (Flow.Screen == GameScreen.Manual)
        {
            loaded.ManualPage.Open();
        }

        OpenSpace(loaded);
        ApplySettings(loaded, wasFullScreen);

        // Only with the music.
        StepMusic(loaded.Music!);

        DoRequests(loaded);
    }

    protected override void Draw(Frame frame)
    {
        Devices loaded = GetDevices();
        frame.Clear(menus.Background);

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.MenuPainter.Draw(frame, loaded.ManualPage);
        }
        else if (Flow.SettingsPage is SettingsMenu settingsPage)
        {
            loaded.MenuPainter.Draw(frame, settingsPage);
            loaded.MenuPainter.DrawProblem(frame, pages.Files.Problem, menus.PlayerFiles);
        }
        else
        {
            DrawSpaceAndMenu(frame, loaded);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);
        state.Add("space", Flow.Space?.Name);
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

        state.Add("playerFileProblem", pages.Files.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private void DrawSpaceAndMenu(Frame frame, Devices loaded)
    {
        // Behind a menu nothing moves, and drawing between the last two steps would make everything tremble.
        Space?.Draw(frame, Flow.Screen == GameScreen.Playing ? frame.Blend : 1f);

        if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu);
            loaded.MenuPainter.DrawProblem(frame, pages.Files.Problem, menus.PlayerFiles);
        }
        else if (Space is not null)
        {
            WriteLine(frame, loaded.Words, Space.TopText, isAtTop: true);
            WriteLine(frame, loaded.Words, Space.HelpText, isAtTop: false);
        }
    }

    /// <summary>A place that says nothing now, such as while a page is open, gets no dark area either.</summary>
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

    /// <summary>Makes the place that the player entered, and forgets the one that they left.</summary>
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

            // The files of a place are read while somebody plays. When a player changed one of them and made a mistake, the place is made
            // again with the original file.
            Space = data.ReadChecked(() => Flow.Space.Create!(loaded.Tools));
        }
    }

    /// <summary>A place with pictures or shapes of its own frees them on the graphics card.</summary>
    private void CloseSpace()
    {
        (Space as IDisposable)?.Dispose();
        Space = null;
    }

    // Only with the music.
    /// <summary>The music begins with the title screen, and is quiet behind a menu. It stops in a place that has music of its own.</summary>
    private void StepMusic(GameMusic music)
    {
        if (Space?.HasOwnMusic == true)
        {
            music.Restart();
        }
        else
        {
            music.Step(screen: Flow.Screen == GameScreen.Playing ? MusicScreen.Playing : Space is null ? MusicScreen.Menu : MusicScreen.Pause);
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
        MenuPainter MenuPainter,
        ManualMenu ManualPage,
        ScreenText Words,
        SpaceTools Tools,
        Sound MoveSound,
        Sound SelectSound)
    {
        // Only with the music.
        public GameMusic? Music { get; set; }
    }
}
