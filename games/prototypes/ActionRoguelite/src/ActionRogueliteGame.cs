// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>A heroine in a lit room below the ground. This class connects the rules and menus to the player and the picture.</summary>
internal sealed class ActionRogueliteGame : Game
{
    private const string FirstRoom = "rooms/first.json";

    private readonly GameData data;
    private readonly LookFile look;
    private readonly RoomLookFile roomLook;
    private readonly Room room;
    private readonly FightFiles fight;
    private readonly RoomView view;
    private readonly MenusFile menus;
    private readonly SafePlayerFiles playerFiles;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keys;
    private readonly GameManual manual;
    private readonly ManualScreen manualScreen;
    private readonly FightLookFile fightLook;
    private Devices? devices;

    public ActionRogueliteGame(GameStart start)
    {
        data = start.Data;
        look = data.Read(LookFile.FileName, LookFile.Format);
        roomLook = data.Read(RoomLookFile.FileName, RoomLookFile.Format);
        room = Room.Load(data, FirstRoom, roomLook);
        view = new RoomView(
            data.Read(ViewsFile.FileName, ViewsFile.Format), data.Read(LightsFile.FileName, LightsFile.Format), room);
        fight = FightFiles.Load(data, room);
        fightLook = data.Read(FightLookFile.FileName, FightLookFile.Format);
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
        Flow = new GameFlow(
            menus,
            () => new RoomVisit(room, fight, start.Random, stepsPerSecond),
            settings,
            () => new SettingsMenu(settings, page, menus.Style, start.PlayerFiles, keys));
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

        devices = new Devices(
            gameDevices.Window,
            gameDevices.Mixer,
            gameDevices.Vibration,
            new RoomPicture(room, roomLook, look, fightLook, fight, data, gameDevices, font),
            font,
            new MenuPainter(menus.Style, menuFont, graphics),
            new ManualMenu(
                manual, manualScreen, menus.Style, Font.Load(data, manualScreen.Font, graphics), graphics, Flow.Settings, keys));
        devices.Window.IsFullScreen = Settings.IsFullScreen;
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
        else
        {
            StepFlow(loaded, time, input);
        }

        ApplySettings(loaded, wasFullScreen);
        DoRequests(loaded);
    }

    private void StepFlow(Devices loaded, StepTime time, InputState input)
    {
        RoomVisit visit = Flow.Visit;
        bool wasPlaying = Flow.Step(ReadWish(input), MenuInput.Read(input));

        // At the beginning she stands somewhere else again, and the camera should not fly there.
        if (visit != Flow.Visit)
        {
            view.JumpTo(Flow.Visit.Feet);
        }

        if (wasPlaying)
        {
            StepView(input, time.StepSeconds);
            loaded.Picture.Step(Flow.Visit, view, time.StepSeconds);
        }

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.ManualPage.Open();
        }
    }

    private void StepView(InputState input, float seconds)
    {
        Vector2 feet = Flow.Visit.Feet;

        if (input.WasPressed("next-view"))
        {
            view.ShowNextView(feet);
        }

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
        loaded.Picture.Draw(frame, Flow.Visit, view, Flow.Screen == GameScreen.Playing ? frame.Blend : 1f);

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.MenuPainter.Draw(frame, loaded.ManualPage);
        }
        else if (Flow.SettingsPage is SettingsMenu settingsPage)
        {
            loaded.MenuPainter.Draw(frame, settingsPage);
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
        else if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu, menu.Screen.Note);
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
        else
        {
            loaded.Picture.DrawHearts(frame, Flow.Visit);
            DrawHelp(frame, loaded.Font);
            DrawWon(frame, loaded.Font);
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
            .Replace("{view}", view.View.Name, StringComparison.Ordinal)
            .Replace("{light}", view.LightEntry.Name, StringComparison.Ordinal)
            .Replace("{tool}", Flow.Visit.Tool.Name, StringComparison.Ordinal);
        return NameKeys(help, canDraw);
    }

    private string NameKeys(string text, Func<string, bool> canDraw)
    {
        foreach (ChangeableAction action in menus.Keys.Actions)
        {
            text = text.Replace("{" + action.Action + "}", controls.GetName(action.Action, canDraw), StringComparison.Ordinal);
        }

        return text;
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);
        Flow.Menu?.ReportState(state);
        Flow.SettingsPage?.ReportState(state);

        if (Flow.Screen == GameScreen.Manual)
        {
            ManualPage.ReportState(state);
        }

        state.Add("feet", Flow.Visit.Feet);
        state.Add("heading", Flow.Visit.Heading);
        state.Add("tool", Flow.Visit.Tool.Name);
        state.Add("isWon", Flow.Visit.IsWon);
        state.Add("beaten", Flow.Visit.BeatenCount);
        state.Add("holes", Flow.Visit.Holes.All.Length);
        Flow.Visit.Fight.ReportState(state.AddGroup("fight"));
        Flow.Visit.Enemies.ReportState(state.AddGroup("enemies"));
        state.Add("view", view.View.Name);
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
            input.WasPressed("next-tool"));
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
        loaded.Vibration.PlayerStrength = Settings.VibrationShare;
        loaded.Picture.IsCalm = Settings.IsCalm == true;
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

    /// <summary>Says that nobody is left, and how to begin again.</summary>
    private void DrawWon(Frame frame, Font font)
    {
        if (!Flow.Visit.CanBeginAgain)
        {
            return;
        }

        float lineHeight = fightLook.WonHeight * frame.ScreenSize.Height * Settings.TextScale;
        frame.DrawOnScreen(new Text(font, NameKeys(fightLook.WonText, font.CanDraw))
        {
            LineHeight = lineHeight,
            Position = new Vector3(frame.ScreenSize.Width / 2f, frame.ScreenSize.Height / 4f, 0f),
            Alignment = TextAlignment.Center,
            Color = fightLook.WonColor,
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
        ManualMenu ManualPage);
}
