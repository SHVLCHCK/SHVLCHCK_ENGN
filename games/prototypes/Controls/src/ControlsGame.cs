// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.Controls;

/// <summary>A test program: a menu with a line for each kind of vibration.</summary>
internal sealed class ControlsGame : Game
{
    private readonly GameData data;
    private readonly MenusFile menus;
    private readonly VibrationsFile vibrations;
    private readonly SettingsKeeper settings;
    private readonly Menu<ControlsAction> main;
    private readonly Menu<ControlsAction> paused;
    private Devices? devices;

    public ControlsGame(GameStart start)
    {
        data = start.Data;
        menus = data.Read(MenusFile.FileName, MenusFile.Format);
        vibrations = data.Read(VibrationsFile.FileName, VibrationsFile.Format);
        settings = new SettingsKeeper(
            new SafePlayerFiles(start.PlayerFiles), data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        main = new Menu<ControlsAction>(menus.Main, menus.Style, settings);
        paused = new Menu<ControlsAction>(menus.Paused, menus.Style, settings);
    }

    public bool IsPaused { get; private set; }

    private Menu<ControlsAction> Shown => IsPaused ? paused : main;

    protected override void Load(GameDevices gameDevices)
    {
        Font font = Font.Load(data, menus.Style.Font, gameDevices.Graphics);
        devices = new Devices(
            gameDevices.Window, gameDevices.Vibration, new MenuPainter(menus.Style, font, gameDevices.Graphics));
        devices.Window.IsFullScreen = settings.Current.IsFullScreen;
        devices.Vibration.PlayerStrength = settings.Current.VibrationShare;
    }

    protected override void Update(StepTime time, InputState input)
    {
        Devices loaded = GetDevices();
        MenuInput menuInput = MenuInput.Read(input);
        bool wasFullScreen = settings.Current.IsFullScreen;

        if (menuInput.IsPausePressed || (IsPaused && menuInput.IsBackPressed))
        {
            SetPaused(loaded, !IsPaused);
        }
        else if (menuInput.WasFocusLost && !IsPaused)
        {
            SetPaused(loaded, true);
        }
        else if (Shown.Step(menuInput).Chosen is ControlsAction action)
        {
            Do(loaded, action);
        }

        loaded.Vibration.PlayerStrength = settings.Current.VibrationShare;

        if (settings.Current.IsFullScreen != wasFullScreen)
        {
            loaded.Window.IsFullScreen = settings.Current.IsFullScreen;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(menus.Background);
        GetDevices().MenuPainter.Draw(frame, Shown);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("isPaused", IsPaused);
        Shown.ReportState(state);
        settings.Current.ReportState(state.AddGroup("settings"));
    }

    private void Do(Devices loaded, ControlsAction action)
    {
        if (vibrations.Find(action) is IReadOnlyList<Buzz> buzzes)
        {
            // Each press starts anew, so that one line can be felt after another.
            loaded.Vibration.Stop();

            foreach (Buzz buzz in buzzes)
            {
                loaded.Vibration.Vibrate(buzz.Slow, buzz.Quick, buzz.Seconds);
            }
        }
        else if (action == ControlsAction.Continue)
        {
            SetPaused(loaded, false);
        }
        else if (action == ControlsAction.Licenses)
        {
            loaded.Window.ShowLicenses();
        }
        else
        {
            loaded.Window.Close();
        }
    }

    /// <summary>The engine cannot know that a program pauses, so this ends the vibration.</summary>
    private void SetPaused(Devices loaded, bool shouldPause)
    {
        settings.Save();
        IsPaused = shouldPause;
        paused.Select(0);
        loaded.Vibration.Stop();
    }

    private Devices GetDevices()
    {
        return devices ?? throw new InvalidOperationException("The engine plays and draws only after loading.");
    }

    /// <summary>What exists only after loading.</summary>
    private sealed record Devices(GameWindow Window, GamepadVibration Vibration, MenuPainter MenuPainter);
}
