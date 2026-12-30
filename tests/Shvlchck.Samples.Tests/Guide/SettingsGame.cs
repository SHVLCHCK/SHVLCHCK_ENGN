// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A wall gets lower while the player waits, as fast as the difficulty says, and the picture shakes. The rest is settings.</summary>
internal sealed class SettingsGame : Game
{
    /// <summary>The plain square in the picture of a new game.</summary>
    private static readonly PixelRegion WallPart = new(X: 132, Y: 4, Width: 120, Height: 120);

    private readonly GameData data;
    private readonly PlayerFiles playerFiles;
    private readonly KeysFile menus;
    private readonly SettingsScreen screen;
    private readonly SettingsKeeper settings;
    private readonly ControlsKeeper keys;
    private readonly ViewShake shake = new();
    private GameDevices? devices;
    private MenuPainter? painter;
    private SpriteSheet? parts;

    // Null while the game is played.
    private SettingsMenu? page;

    public SettingsGame(GameStart start)
    {
        data = start.Data;
        playerFiles = start.PlayerFiles;
        menus = data.Read("keys.json", KeysFile.Format);
        screen = data.Read(SettingsScreen.FileName, SettingsScreen.Format);

        SafePlayerFiles files = new(playerFiles);
        settings = new SettingsKeeper(files, data.Read(PlayerSettings.FileName, PlayerSettings.Format), screen);
        keys = new ControlsKeeper(files, start.Controls, menus.Page);
    }

    /// <summary>How high the wall still is.</summary>
    public float WallHeight { get; private set; } = 100f;

    protected override void Load(GameDevices gameDevices)
    {
        devices = gameDevices;
        parts = new SpriteSheet(devices.Graphics.CreateTexture(Image.Load(data, "art/parts.png")), pixelsPerUnit: 1f);
        painter = new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, devices.Graphics), devices.Graphics);
        ApplySettings();
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (page is not null)
        {
            SettingsMenuResponse response = page.Step(time, input);

            if (response.FolderToShow is string folder)
            {
                devices!.Window.ShowFolder(folder);
            }

            page = response.IsLeaving ? null : page;
        }
        else if (input.WasPressed("pause"))
        {
            page = new SettingsMenu(settings, screen, menus.Style, playerFiles, keys);
        }
        else
        {
            WallHeight -= GetWallSpeed() * time.StepSeconds;
            shake.Begin(strength: settings.Current.IsCalm == true ? 0f : 0.05f, seconds: 0.1f);
        }

        shake.Step(time.StepSeconds);
        ApplySettings();
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.18f, 0.49f, 0.36f));
        frame.ShakeView(shake.GetOffset(frame.Blend));

        if (page is not null)
        {
            painter!.Draw(frame, page);
            return;
        }

        frame.Draw(new Sprite(parts!) { Region = WallPart, Size = new Vector2(3f, WallHeight * 0.05f), Tint = Color.White });
        TextStyle look = menus.Style.Note.WithTextSize(settings.Current.TextSize);
        painter!.Write(frame, $"The wall is {WallHeight:0} high", look, menus.Style.DesignWidth / 2f, 60f);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("wallHeight", WallHeight);
        page?.ReportState(state);
        settings.Current.ReportState(state.AddGroup("settings"));
    }

    /// <summary>The line that only this game has. Its names are those in settings-page.json.</summary>
    private float GetWallSpeed()
    {
        return settings.GetChoice("difficulty") switch
        {
            "easy" => 1f,
            "hard" => 4f,
            _ => 2f,
        };
    }

    /// <summary>Called in every step, so that each change is seen and heard at once.</summary>
    private void ApplySettings()
    {
        PlayerSettings current = settings.Current;
        devices!.Mixer.MainVolume = current.MainLoudness;
        devices.Mixer.MusicVolume = current.MusicLoudness;
        devices.Mixer.EffectsVolume = current.EffectsLoudness;
        devices.Window.IsSilentInBackground = current.IsSilentInBackground == true;
        devices.Vibration.PlayerStrength = current.VibrationShare;

        if (devices.Window.IsFullScreen != current.IsFullScreen)
        {
            devices.Window.IsFullScreen = current.IsFullScreen;
        }
    }
}
