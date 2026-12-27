// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Cameras;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.Roadworks;

/// <summary>
/// Drive a car around a gray test area. This class connects the car, the camera and the menu to the player and the picture.
/// </summary>
internal sealed class RoadworksGame : Game
{
    private readonly GameData data;
    private readonly bool isExported;
    private readonly SafePlayerFiles playerFiles;
    private GameFiles files;
    private Texture? white;
    private GameDevices? devices;
    private Painters? painters;
    private int viewIndex;
    private float hintSecondsLeft;

    public RoadworksGame(GameStart start)
    {
        data = start.Data;
        isExported = start.IsExported;
        files = GameFiles.Read(data);

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        Flow = new GameFlow(files.Menus, settings);
        Drive = new TestDrive(files.Car, files.World, new TestArea(files.Area));
        Camera = new ChaseCamera(files.Cameras.Views[0], Drive.Car.Body.Position, Drive.Car.Forward);
        hintSecondsLeft = files.Hud.HintSeconds;
    }

    /// <summary>The pause menu and the way into it.</summary>
    public GameFlow Flow { get; }

    /// <summary>The car and the area that it drives in.</summary>
    public TestDrive Drive { get; private set; }

    public ChaseCamera Camera { get; }

    /// <summary>What the development key has to say, or null.</summary>
    public Notice? Notice { get; private set; }

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        devices = gameDevices;
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = gameDevices.Graphics.CreateTexture(whitePixel);
        painters = CreatePainters(files, Drive);
        gameDevices.Window.IsFullScreen = Settings.IsFullScreen;
    }

    protected override void Update(StepTime time, InputState input)
    {
        GameWindow window = GetDevices().Window;
        bool wasFullScreen = Settings.IsFullScreen;

        if (!isExported && input.WasPressed("read-data-again"))
        {
            ReadDataAgain();
        }

        if (Flow.Step(MenuInput.Read(input)))
        {
            StepDriving(input, time.StepSeconds);
        }

        if (Flow.IsPutBackRequested)
        {
            PutCarBack();
        }

        // The window changes only when the player switches it, because it may refuse.
        if (Settings.IsFullScreen != wasFullScreen)
        {
            window.IsFullScreen = Settings.IsFullScreen;
        }

        // Every exported game must let the player read these.
        if (Flow.AreLicensesRequested)
        {
            window.ShowLicenses();
        }

        if (Flow.IsQuitRequested)
        {
            window.Close();
        }

        Notice = Notice?.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        Painters loaded = GetPainters();

        // Behind the menu nothing moves, and drawing between the last two steps would make the car tremble.
        float blend = Flow.Screen == GameScreen.Driving ? frame.Blend : 1f;
        frame.Clear(files.Look.Background);
        frame.UseCamera(Camera.GetCamera(blend));
        loaded.World.Draw(frame, Drive.Car, blend);

        if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.Menu.Draw(frame, menu);
            loaded.Menu.DrawProblem(frame, playerFiles.Problem, files.Menus.PlayerFiles);
        }
        else
        {
            loaded.Hud.Draw(frame, Drive.Car.ForwardSpeed, Drive.Car.Gear, showsHints: hintSecondsLeft > 0f);
        }

        if (Notice is Notice notice)
        {
            loaded.Hud.DrawNotice(frame, notice.Text, notice.IsMistake);
        }
    }

    protected override void ReportState(GameState state)
    {
        Car car = Drive.Car;
        state.Add("screen", Flow.Screen);
        Flow.Menu?.ReportState(state);
        GameState carState = state.AddGroup("car");
        carState.Add("position", car.Body.Position);
        carState.Add("velocity", car.Body.Velocity);
        carState.Add("forward", car.Forward);
        carState.Add("up", car.Body.GetDirection(Vector3.UnitY));
        carState.Add("forwardSpeed", car.ForwardSpeed);
        carState.Add("gear", car.Gear);
        carState.Add("steering", car.Steering);
        carState.Add("wheelsOnGround", car.WheelsOnGround);
        carState.Add("touchesWithBody", car.Body.Contacts.Count > 0);
        state.Add("putBackCount", Drive.PutBackCount);
        GameState camera = state.AddGroup("camera");
        camera.Add("view", viewIndex + 1);
        camera.Add("eye", Camera.Eye);
        camera.Add("target", Camera.Target);
        state.Add("notice", Notice?.Text);
        state.Add("playerFileProblem", playerFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private static CarControls ReadControls(InputState input)
    {
        return new CarControls(
            input.GetStrength("throttle"), input.GetStrength("brake"), input.GetStrength("steer-right") - input.GetStrength("steer-left"));
    }

    private void StepDriving(InputState input, float seconds)
    {
        hintSecondsLeft = MathF.Max(hintSecondsLeft - seconds, 0f);

        if (input.WasPressed("change-view"))
        {
            viewIndex = (viewIndex + 1) % files.Cameras.Views.Count;
            Camera.UseSettings(files.Cameras.Views[viewIndex], Drive.Car.Body.Position);
        }

        if (input.WasPressed("put-back"))
        {
            PutCarBack();
            return;
        }

        int putBackCount = Drive.PutBackCount;
        Drive.Step(ReadControls(input), seconds);

        if (Drive.PutBackCount != putBackCount)
        {
            ShowCarAtOnce();
            return;
        }

        Camera.Follow(Drive.Car.Body.Position, Drive.Car.Forward, Drive.Car.Body.Velocity, Drive.World, seconds);
    }

    private void PutCarBack()
    {
        Drive.PutBackForPlayer();
        ShowCarAtOnce();
    }

    private void ShowCarAtOnce()
    {
        Camera.JumpTo(Drive.Car.Body.Position, Drive.Car.Forward);
    }

    /// <summary>
    /// Uses the numbers that are in the files now. The car stays where it is, unless the area has changed, and a mistake in a
    /// file leaves everything as it was.
    /// </summary>
    private void ReadDataAgain()
    {
        try
        {
            GameFiles newFiles = GameFiles.Read(data);
            TestDrive newDrive = new(newFiles.Car, newFiles.World, new TestArea(newFiles.Area));
            Painters newPainters = CreatePainters(newFiles, newDrive);
            Flow.UseMenus(newFiles.Menus);

            if (IsSameArea(newDrive.Area, Drive.Area))
            {
                newDrive.TakeOver(Drive);
            }

            GetPainters().Dispose();
            painters = newPainters;
            files = newFiles;
            Drive = newDrive;
            viewIndex = Math.Min(viewIndex, files.Cameras.Views.Count - 1);
            Camera.UseSettings(files.Cameras.Views[viewIndex], Drive.Car.Body.Position);
            Notice = new Notice(files.Hud.DataWasReadAgain, IsMistake: false, files.Hud.NoticeSeconds);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            // An editor that is still saving a file can make it impossible to read for a moment.
            Notice = new Notice(exception.Message, IsMistake: true, SecondsLeft: 0f);
        }
    }

    private static bool IsSameArea(TestArea first, TestArea second)
    {
        return first.Triangles.SequenceEqual(second.Triangles);
    }

    private Painters CreatePainters(GameFiles newFiles, TestDrive drive)
    {
        GraphicsDevice graphics = GetDevices().Graphics;
        return new Painters(
            new WorldPicture(graphics, white!, drive, newFiles),
            new Hud(newFiles.Hud, Font.Load(data, newFiles.Hud.Font, graphics)),
            new MenuPainter(newFiles.Menus.Style, Font.Load(data, newFiles.Menus.Style.Font, graphics), graphics));
    }

    private GameDevices GetDevices()
    {
        return devices ?? throw new InvalidOperationException("The engine plays only after loading.");
    }

    private Painters GetPainters()
    {
        return painters ?? throw new InvalidOperationException("The engine draws only after loading.");
    }

    /// <summary>What draws the game. It exists only after loading.</summary>
    private sealed record Painters(WorldPicture World, Hud Hud, MenuPainter Menu) : IDisposable
    {
        public void Dispose()
        {
            World.Dispose();
            Menu.Dispose();
        }
    }
}
