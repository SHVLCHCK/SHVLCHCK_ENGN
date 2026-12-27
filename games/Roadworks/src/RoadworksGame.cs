// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Cameras;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Effects;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.Roadworks;

/// <summary>
/// Race against three computer drivers, or drive alone against the clock or in a gray test area. This class connects the cars, the
/// laps, the camera and the menus to the player and the picture.
/// </summary>
internal sealed class RoadworksGame : Game
{
    private readonly GameData data;
    private readonly bool isExported;
    private readonly SafePlayerFiles playerFiles;
    private readonly RandomNumbers random;
    private GameFiles files;
    private Texture? white;
    private GameDevices? devices;
    private Painters? painters;

    /// <summary>What moves only for the eye. A new drive needs new ones.</summary>
    private DriveEffects effects;
    private int viewIndex;
    private float hintSecondsLeft;

    /// <summary>What the screen says about the last lap, and how long it still does.</summary>
    private Notice? lapDone;

    public RoadworksGame(GameStart start)
    {
        data = start.Data;
        isExported = start.IsExported;
        random = start.Random;
        files = GameFiles.Read(data);

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        Flow = new GameFlow(files.Menus, files.Tracks, settings, new BestTimes(playerFiles));
        Drive = CreateDrive(files, CreatePlace(files, Flow.PlaceIndex));
        effects = new DriveEffects(Drive, files);
        Camera = new ChaseCamera(files.Cameras.Views[0], Drive.Car.Body.Position, Drive.Car.Forward);
        hintSecondsLeft = files.Hud.HintSeconds;
    }

    /// <summary>The menus and the way into them.</summary>
    public GameFlow Flow { get; }

    /// <summary>The cars, and the track or the area that they drive in.</summary>
    public Drive Drive { get; private set; }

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
        painters = CreatePainters(files, Drive.Place);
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

        DoWhatTheMenuAsksFor();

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
        frame.UseCamera(Camera.GetCamera(blend));
        loaded.World.Draw(frame, Drive, effects, files.Race.PlayerColor, blend);

        if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.Menu.Draw(frame, menu);
            loaded.Menu.DrawProblem(frame, playerFiles.Problem, files.Menus.PlayerFiles);
        }
        else
        {
            DrawHud(frame, loaded);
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
        ReportLaps(state);
        ReportRace(state);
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

    private static IDrivingPlace CreatePlace(GameFiles files, int placeIndex)
    {
        return placeIndex < files.Tracks.Count
            ? new Track(files.Tracks[placeIndex], files.Roads, files.Rules, files.Scenery, files.Look.Backdrop)
            : new TestArea(files.Area);
    }

    /// <summary>In the test area there is nothing to race for.</summary>
    private Drive CreateDrive(GameFiles newFiles, IDrivingPlace place)
    {
        RaceSetup? race = Flow.IsRace && place is Track ? new RaceSetup(newFiles.Race, newFiles.Drivers, random) : null;
        return new Drive(newFiles.Car, newFiles.World, newFiles.Rules, place, race);
    }

    /// <summary>The countdown and the result list are on top. Under the result list, nothing else matters any more.</summary>
    private void DrawHud(Frame frame, Painters loaded)
    {
        bool hasFinished = Drive.Race is { Player.HasFinished: true };
        loaded.Hud.Draw(frame, Drive.Car.ForwardSpeed, Drive.Car.Gear, showsHints: hintSecondsLeft > 0f && !hasFinished);

        if (Drive.Laps is LapRun laps && !hasFinished)
        {
            loaded.Hud.DrawLaps(frame, laps, Drive.Race, GetBestSeconds(), lapDone?.Text);
        }

        if (Drive.Race is Race race)
        {
            loaded.RaceHud.Draw(frame, race);
        }
    }

    private void ReportRace(GameState state)
    {
        if (Drive.Race is Race race)
        {
            GameState group = state.AddGroup("race");
            group.Add("secondsUntilStart", MathF.Max(race.SecondsUntilStart, 0f));
            group.Add("place", race.GetPlaceOf(race.Player));
            group.Add("laps", race.LapCount);
            group.AddList("order", race.Order, (item, racer) =>
            {
                item.Add("name", racer.Name);
                item.Add("lap", racer.Laps.LapNumber);
                item.Add("progress", racer.Laps.Progress);
                item.Add("position", racer.Car.Body.Position);
                item.Add("speed", racer.Car.ForwardSpeed);
                item.Add("putBackCount", racer.PutBackCount);
                AddTime(item, "finishSeconds", racer.FinishSeconds);
            });
        }
    }

    private void ReportLaps(GameState state)
    {
        state.Add("track", (Drive.Place as Track)?.FileName);

        if (Drive.Laps is LapRun laps)
        {
            GameState group = state.AddGroup("laps");
            group.Add("lap", laps.LapNumber);
            group.Add("seconds", laps.LapSeconds);
            AddTime(group, "lastSeconds", laps.LastLapSeconds);
            AddTime(group, "bestSeconds", GetBestSeconds());
            group.Add("nextCheckpoint", laps.NextGate);
            group.Add("hasMissedCheckpoint", laps.HasMissedGate);
            group.Add("isWrongWay", laps.IsWrongWay);
        }
    }

    private static void AddTime(GameState group, string name, double? seconds)
    {
        if (seconds is double time)
        {
            group.Add(name, time);
        }
        else
        {
            group.Add(name, (string?)null);
        }
    }

    private double? GetBestSeconds()
    {
        return Drive.Place is Track track ? Flow.BestTimes.Get(track.FileName) : null;
    }

    private void DoWhatTheMenuAsksFor()
    {
        if (Flow.IsPlaceRequested)
        {
            GoToPlace();
        }

        if (Flow.IsPutBackRequested)
        {
            PutCarBack();
        }

        if (Flow.IsStartAgainRequested)
        {
            StartAgain();
        }
    }

    /// <summary>Goes back to the start on the same track. A race begins with its countdown again.</summary>
    private void StartAgain()
    {
        if (Drive.Race is null)
        {
            Drive.StartAgain();
        }
        else
        {
            Drive = CreateDrive(files, Drive.Place);
        }

        effects = new DriveEffects(Drive, files);

        lapDone = null;
        ShowCarAtOnce();
    }

    /// <summary>Leaves this track, and starts on the one that the player chose.</summary>
    private void GoToPlace()
    {
        Drive = CreateDrive(files, CreatePlace(files, Flow.PlaceIndex));
        effects = new DriveEffects(Drive, files);
        lapDone = null;
        GetPainters().Dispose();
        painters = CreatePainters(files, Drive.Place);
        ShowCarAtOnce();
    }

    private void StepDriving(InputState input, float seconds)
    {
        hintSecondsLeft = MathF.Max(hintSecondsLeft - seconds, 0f);

        if (input.WasPressed("change-view"))
        {
            viewIndex = (viewIndex + 1) % files.Cameras.Views.Count;
            Camera.UseSettings(files.Cameras.Views[viewIndex], Drive.Car.Body.Position);
        }

        // After the finish, the computer drives the player's car.
        bool hasFinished = Drive.Race is { Player.HasFinished: true };

        if (hasFinished && input.WasPressed("menu-select"))
        {
            StartAgain();
            return;
        }

        if (input.WasPressed("put-back"))
        {
            PutCarBack();
            return;
        }

        int putBackCount = Drive.PutBackCount;
        Drive.Step(ReadControls(input), seconds);
        effects.Step(seconds);
        StepLapMessage(seconds);

        if (Drive.PutBackCount != putBackCount)
        {
            ShowCarAtOnce();
            return;
        }

        Camera.Follow(Drive.Car.Body.Position, Drive.Car.Forward, Drive.Car.Body.Velocity, Drive.World, seconds);
    }

    private void StepLapMessage(float seconds)
    {
        lapDone = lapDone?.Step(seconds);

        if (Drive.Place is Track track && Drive.Laps is { HasFinishedLap: true, LastLapSeconds: double lapSeconds } && IsLapOfPlayer())
        {
            bool isBest = Flow.BestTimes.Offer(track.FileName, lapSeconds);
            string text = Hud.PutTimeInto(isBest ? files.Hud.NewBestLapText : files.Hud.LapDoneText, lapSeconds);
            lapDone = new Notice(text, IsMistake: false, files.Hud.LapDoneSeconds);
        }
    }

    /// <summary>The laps that the computer drives after the finish are not the player's.</summary>
    private bool IsLapOfPlayer()
    {
        return Drive.Race is not Race race || race.Player.Laps.LapNumber <= race.LapCount + 1;
    }

    /// <summary>Before the start and after the finish of a race, the car stays where it is.</summary>
    private void PutCarBack()
    {
        if (Drive.Race is null or { HasStarted: true, Player.HasFinished: false })
        {
            Drive.PutBack();
            ShowCarAtOnce();
        }
    }

    private void ShowCarAtOnce()
    {
        Camera.JumpTo(Drive.Car.Body.Position, Drive.Car.Forward);
    }

    /// <summary>
    /// Uses the numbers that are in the files now. The cars stay where they are. If the track has changed, the car goes to the closest
    /// place on the new road, and a race starts over. A mistake in a file leaves everything as it was.
    /// </summary>
    private void ReadDataAgain()
    {
        try
        {
            GameFiles newFiles = GameFiles.Read(data);
            Drive newDrive = CreateDrive(newFiles, CreatePlace(newFiles, Flow.FindPlace(newFiles.Tracks)));
            Painters newPainters = CreatePainters(newFiles, newDrive.Place);
            Flow.UseFiles(newFiles.Menus, newFiles.Tracks);
            newDrive.TakeOver(Drive);
            GetPainters().Dispose();
            painters = newPainters;
            files = newFiles;
            Drive = newDrive;
            effects = new DriveEffects(Drive, files);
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

    private Painters CreatePainters(GameFiles newFiles, IDrivingPlace place)
    {
        GraphicsDevice graphics = GetDevices().Graphics;
        HudText writer = new(Font.Load(data, newFiles.Hud.Font, graphics), newFiles.Hud.ShadowColor);
        return new Painters(
            new WorldPicture(graphics, white!, place, newFiles),
            new Hud(newFiles.Hud, writer),
            new RaceHud(newFiles.Hud, writer, new SpriteSheet(white!, pixelsPerUnit: 1f)),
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
    private sealed record Painters(WorldPicture World, Hud Hud, RaceHud RaceHud, MenuPainter Menu) : IDisposable
    {
        public void Dispose()
        {
            World.Dispose();
            Menu.Dispose();
        }
    }
}
