// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;

namespace Shvlchck.Games.Starter;

/// <summary>Steer a thing around a field. This class connects the rules and menus to the player, the picture and the sound.</summary>
internal sealed class StarterGame : Game
{
    private readonly GameData data;
    private readonly RulesFile rules;
    private readonly LookFile look;
    private readonly MenusFile menus;
    private readonly SafePlayerFiles playerFiles;
    private readonly Camera camera;
    private readonly ChosenControls controls;
    private readonly ControlsKeeper keys;
    private readonly GameManual manual;
    private readonly ManualScreen manualScreen;
    private Devices? devices;

    public StarterGame(GameStart start)
    {
        data = start.Data;
        rules = data.Read(RulesFile.FileName, RulesFile.Format);
        look = data.Read(LookFile.FileName, LookFile.Format);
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
            menus, rules, settings, () => new SettingsMenu(settings, page, menus.Style, start.PlayerFiles, keys));

        // The whole field stays visible in a window of any shape.
        camera = new Camera { MinimumViewWidth = rules.FieldWidth };
    }

    /// <summary>The screens that lead through the game.</summary>
    public GameFlow Flow { get; }

    /// <summary>The page with the manual, which the player opens from a menu.</summary>
    public ManualMenu ManualPage => GetDevices().ManualPage;

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        GraphicsDevice graphics = gameDevices.Graphics;
        Texture picture = graphics.CreateTexture(Image.Load(data, look.Picture));
        Font menuFont = Font.Load(data, menus.Style.Font, graphics);

        devices = new Devices(
            gameDevices.Window,
            gameDevices.Mixer,
            new SpriteSheet(picture, pixelsPerUnit: 1f),
            Font.Load(data, look.Font, graphics),
            new MenuPainter(menus.Style, menuFont, graphics),
            new ManualMenu(
                manual, manualScreen, menus.Style, Font.Load(data, manualScreen.Font, graphics), graphics, Flow.Settings, keys),
            Sound.Load(data, look.BumpSound));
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
        Flow.Step(ReadDirection(input), MenuInput.Read(input), time.StepSeconds);

        if (Flow.Screen == GameScreen.Manual)
        {
            loaded.ManualPage.Open();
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

    /// <summary>Does what the player asked for in this step, and plays its sounds.</summary>
    private void DoRequests(Devices loaded)
    {
        if (Flow.HasBumped)
        {
            loaded.Mixer.PlayEffect(loaded.BumpSound);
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

    protected override void Draw(Frame frame)
    {
        Devices loaded = GetDevices();
        frame.Clear(look.Background);
        frame.UseCamera(camera);

        // Pages are wider than the field, so they have the plain background.
        if (Flow.Screen is not (GameScreen.Settings or GameScreen.Manual))
        {
            DrawField(frame, loaded.Parts);
        }

        // On the title screen it would shine through the line in the middle.
        if (Flow.Screen is not (GameScreen.Title or GameScreen.Settings or GameScreen.Manual))
        {
            DrawThing(frame, loaded.Parts);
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
        else if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu, Flow.GetNote());
            loaded.MenuPainter.DrawProblem(frame, playerFiles.Problem, menus.PlayerFiles);
        }
        else
        {
            DrawTimeLeft(frame, loaded.Font);
            DrawHelp(frame, loaded.Font);
        }
    }

    /// <summary>
    /// Names the keys that are chosen now, or the buttons while the player uses a gamepad. It is only for drawing, because a recording
    /// does not know which device was used.
    /// </summary>
    /// <param name="canDraw">Says whether the font has a text.</param>
    internal string GetHelp(Func<string, bool> canDraw)
    {
        string help = look.HelpText;

        foreach (ChangeableAction action in menus.Keys.Actions)
        {
            help = help.Replace("{" + action.Action + "}", controls.GetName(action.Action, canDraw), StringComparison.Ordinal);
        }

        return help;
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

        state.Add("note", Flow.GetNote());
        state.Add("secondsLeft", Flow.Match.SecondsLeft);
        state.Add("position", Flow.Match.Position);
        state.Add("bumps", Flow.Match.Bumps);
        state.Add("playerFileProblem", playerFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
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
        loaded.Window.IsSilentInBackground = Settings.IsSilentInBackground == true;

        if (Settings.IsFullScreen != wasFullScreen)
        {
            loaded.Window.IsFullScreen = Settings.IsFullScreen;
        }
    }

    private void DrawField(Frame frame, SpriteSheet parts)
    {
        frame.Draw(new Sprite(parts)
        {
            Region = look.FieldPart.Pixels,
            Size = new Vector2(rules.FieldWidth, rules.FieldHeight),
            Tint = look.FieldColor,
        });
    }

    private void DrawThing(Frame frame, SpriteSheet parts)
    {
        Match match = Flow.Match;

        // Behind a menu nothing moves, and drawing between the last two steps would make the thing tremble.
        float blend = Flow.Screen == GameScreen.Playing ? frame.Blend : 1f;

        frame.Draw(new Sprite(parts)
        {
            Region = look.PlayerPart.Pixels,
            Position = new Vector3(Vector2.Lerp(match.PreviousPosition, match.Position, blend), 0f),
            Size = new Vector2(rules.PlayerSize),
            Tint = look.PlayerColor,
            Layer = 1,
        });
    }

    private void DrawTimeLeft(Frame frame, Font font)
    {
        string seconds = MathF.Ceiling(Flow.Match.SecondsLeft).ToString(CultureInfo.InvariantCulture);

        frame.Draw(new Text(font, look.TimeLeftText.Replace("{seconds}", seconds, StringComparison.Ordinal))
        {
            LineHeight = look.TextLineHeight * Settings.TextScale,
            Position = new Vector3(0f, look.TextTop, 0f),
            Alignment = TextAlignment.Center,
            Color = look.TextColor,
            Layer = 2,
        });
    }

    private void DrawHelp(Frame frame, Font font)
    {
        frame.Draw(new Text(font, GetHelp(font.CanDraw))
        {
            LineHeight = look.HelpLineHeight * Settings.TextScale,
            Position = new Vector3(0f, look.HelpTop, 0f),
            Alignment = TextAlignment.Center,
            Color = look.TextColor,
            Layer = 2,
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
        SpriteSheet Parts,
        Font Font,
        MenuPainter MenuPainter,
        ManualMenu ManualPage,
        Sound BumpSound);
}
