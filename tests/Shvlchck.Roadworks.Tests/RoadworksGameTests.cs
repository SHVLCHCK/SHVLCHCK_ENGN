// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Drawing.Instruments;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;
using Shvlchck.Roadworks.Tests.Tracks;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Plays the real game with its real data, without a window.</summary>
public sealed class RoadworksGameTests
{
    [Fact]
    public void ATimeTrialStartsWithDrivingAlone()
    {
        using HeadlessGame<RoadworksGame> game = Start();
        Assert.Null(game.Game.Drive.Race);

        game.Play("hold throttle for 120 steps");

        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
        Assert.Equal(TestFiles.Game.Tracks[0].FileName, Assert.IsType<Track>(game.Game.Drive.Place).FileName);
        Assert.Equal(1, game.Game.Drive.Laps!.LapNumber);
        Assert.True(game.Game.Drive.Car.ForwardSpeed > 10f);
        Assert.False(game.IsClosed);
    }

    /// <summary>A trigger that is pressed halfway gives half of the strength.</summary>
    [Fact]
    public void ATriggerIsAPedal()
    {
        using HeadlessGame<RoadworksGame> half = Start();
        using HeadlessGame<RoadworksGame> whole = Start();

        half.Play("hold throttle at 0.5 for 60 steps");
        whole.Play("hold throttle for 60 steps");

        Assert.InRange(half.Game.Drive.Car.ForwardSpeed, 1f, whole.Game.Drive.Car.ForwardSpeed * 0.6f);
    }

    [Fact]
    public void TheKeysSteerBrakeAndDriveBackward()
    {
        using HeadlessGame<RoadworksGame> game = StartInTestArea();
        Car car = game.Game.Drive.Car;

        game.Play("hold throttle for 90 steps\nhold throttle and steer-left for 30 steps");
        Assert.True(car.Forward.X < -0.2f);
        float speed = car.ForwardSpeed;

        game.Play("hold brake for 20 steps");
        Assert.True(car.ForwardSpeed < speed - 2f);

        game.Play("hold brake for 200 steps");
        Assert.True(car.ForwardSpeed < -3f);
    }

    [Fact]
    public void AKeyPutsTheCarBackAndTheCameraWithIt()
    {
        using HeadlessGame<RoadworksGame> game = StartInTestArea();
        Vector3 start = game.Game.Drive.Car.Body.Position;
        Vector3 eye = game.Game.Camera.Eye;
        game.Play("hold throttle and steer-right for 200 steps");

        game.Play("hold put-back for 1 step");

        Assert.Equal(start, game.Game.Drive.Car.Body.Position);
        Assert.Equal(eye, game.Game.Camera.Eye);
        Assert.Equal(0f, game.Game.Drive.Car.ForwardSpeed);
    }

    [Fact]
    public void AKeyChangesToTheCloserViewAndBack()
    {
        using HeadlessGame<RoadworksGame> game = Start();
        float far = GetCameraDistance(game);

        game.Play("press change-view");
        float close = GetCameraDistance(game);
        game.Play("press change-view");

        Assert.True(close < far * 0.8f);
        Assert.Equal(far, GetCameraDistance(game), 0.2f);
    }

    [Theory]
    [InlineData("press pause")]
    [InlineData("lose focus\nwait 1 step")]
    public void APausedCarStandsStillUntilThePlayerGoesOn(string pausingScript)
    {
        using HeadlessGame<RoadworksGame> game = Start();
        game.Play("hold throttle for 60 steps");
        game.Play(pausingScript);
        Vector3 position = game.Game.Drive.Car.Body.Position;

        game.Play("hold throttle for 1 step\nwait 30 steps");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(position, game.Game.Drive.Car.Body.Position);

        game.Play("press pause\nwait 5 steps");
        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
        Assert.NotEqual(position, game.Game.Drive.Car.Body.Position);
    }

    [Fact]
    public void ThePauseMenuPutsTheCarBackAndTheTitleQuits()
    {
        using HeadlessGame<RoadworksGame> game = StartInTestArea();
        Vector3 start = game.Game.Drive.Car.Body.Position;
        game.Play("hold throttle for 120 steps\npress pause\npress menu-down");
        game.Play("hold menu-select for 1 step");

        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
        Assert.Equal(start, game.Game.Drive.Car.Body.Position);

        // The last line of the title.
        game.Play("wait 1 step\n" + MenuScripts.GoToTitle + "\nwait 1 step\npress menu-up\npress menu-select");
        Assert.True(game.IsClosed);
    }

    [Fact]
    public void TheLicensesCanBeOpened()
    {
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start));

        // The line above Quit. Without a window nothing opens, but the game must ask for it.
        game.Play("press menu-up\npress menu-up");
        game.Play("hold menu-select for 1 step");

        Assert.True(game.Game.Flow.AreLicensesRequested);
    }

    [Fact]
    public void TheStateSaysWhatTheCarDoes()
    {
        using HeadlessGame<RoadworksGame> game = Start();
        game.Play("hold throttle for 100 steps");

        string state = game.GetState().ToJson();

        Assert.Contains("\"screen\": \"driving\"", state, StringComparison.Ordinal);
        Assert.Contains("\"wheelsOnGround\": 4", state, StringComparison.Ordinal);
        Assert.Contains("\"gear\": 2", state, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeedIsShownInTheUnitOfTheFile()
    {
        Assert.Equal("67", SpeedDial.GetSpeedText(TestFiles.Game.Hud, 30f));
        Assert.Equal("22", SpeedDial.GetSpeedText(TestFiles.Game.Hud, -10f));
        Assert.Equal("mph", TestFiles.Game.Hud.SpeedUnit);
        Assert.Equal("Gear 3", SpeedDial.GetGearText(TestFiles.Game.Hud, 3));
        Assert.Equal("Reverse", SpeedDial.GetGearText(TestFiles.Game.Hud, 0));
    }

    [Fact]
    public void TheDevelopmentKeyUsesNewNumbersWhileTheCarGoesOn()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        GoToTimeTrial(game);
        game.Play("hold throttle for 120 steps");
        Vector3 position = game.Game.Drive.Car.Body.Position;
        float speed = game.Game.Drive.Car.ForwardSpeed;

        folder.Replace("car.json", "\"mass\": 900", "\"mass\": 1234");
        game.Play("hold read-data-again for 1 step");

        Assert.Equal(1234f, game.Game.Drive.Car.Body.Shape.Mass);
        Assert.True(Vector3.Distance(position, game.Game.Drive.Car.Body.Position) < 1f);
        Assert.Equal(speed, game.Game.Drive.Car.ForwardSpeed, 0.5f);
        Assert.False(game.Game.Notice!.IsMistake);

        game.Play("wait 180 steps");
        Assert.Null(game.Game.Notice);
    }

    [Fact]
    public void AMistakeInAFileIsShownAndTheGameGoesOn()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        GoToTimeTrial(game);
        Drive before = game.Game.Drive;

        folder.Replace("car.json", "\"mass\": 900", "\"mass\": -5");
        game.Play("press read-data-again\nhold throttle for 60 steps");

        Assert.Same(before, game.Game.Drive);
        Assert.True(before.Car.ForwardSpeed > 3f);
        Assert.True(game.Game.Notice!.IsMistake);
        Assert.Contains("car.json", game.Game.Notice.Text, StringComparison.Ordinal);

        folder.Replace("car.json", "\"mass\": -5", "\"mass\": 900");
        game.Play("press read-data-again");
        Assert.False(game.Game.Notice!.IsMistake);
    }

    [Fact]
    public void ANewAreaPutsTheCarBackToTheStart()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        GoToTimeTrial(game);
        GoToTestArea(game);
        game.Play("hold throttle for 120 steps");

        folder.Replace("area.json", "\"height\": 9 }", "\"height\": 7 }");
        game.Play("hold read-data-again for 1 step");

        Assert.Equal(TestFiles.Game.Area.Start.Z, game.Game.Drive.Car.Body.Position.Z, 0.01f);
    }

    [Fact]
    public void AnotherTrackCanBeChosenAndTheMenuKnowsTheOneThatIsDriven()
    {
        using HeadlessGame<RoadworksGame> game = Start();

        game.Play(MenuScripts.OpenOtherTracks + "\npress menu-down\npress menu-select\nwait 60 steps");

        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
        Track track = Assert.IsType<Track>(game.Game.Drive.Place);
        Assert.Equal(TestFiles.Game.Tracks[1].FileName, track.FileName);
        Assert.True(Vector3.Distance(game.Game.Camera.Eye, game.Game.Drive.Car.Body.Position) < 15f);

        game.Play(MenuScripts.OpenOtherTracks);
        Assert.Equal(GameScreen.TimeTrialTracks, game.Game.Flow.Screen);
        Assert.Equal(1, game.Game.Flow.Menu!.SelectedIndex);

        game.Play("press menu-back");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
    }

    [Fact]
    public void ThePauseMenuStartsTheTrackAgain()
    {
        using HeadlessGame<RoadworksGame> game = Start();
        Vector3 start = game.Game.Drive.Car.Body.Position;
        game.Play("hold throttle for 200 steps");
        Assert.Equal(1, game.Game.Drive.Laps!.LapNumber);

        game.Play("press pause\npress menu-down\npress menu-down\nhold menu-select for 1 step");

        Assert.Equal(start, game.Game.Drive.Car.Body.Position);
        Assert.Equal(0, game.Game.Drive.Laps.LapNumber);
    }

    /// <summary>A whole lap through the keys, and the best time is still there after a restart.</summary>
    [Fact]
    public void ALapIsTimedShownAndKept()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        string fileName = TestFiles.Game.Tracks[0].FileName;
        double seconds;

        using (HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), playerFiles: playerFiles))
        {
            GoToTimeTrial(game);
            AutoDriver driver = new((Track)game.Game.Drive.Place, game.Game.Drive.Car);

            for (int step = 0; step < 60 * 150 && game.Game.Drive.Laps!.LapNumber < 2; step++)
            {
                game.Play(AutoDriver.WriteScript(driver.Decide()));
            }

            Assert.Equal(2, game.Game.Drive.Laps!.LapNumber);
            seconds = game.Game.Drive.Laps.LastLapSeconds!.Value;
            Assert.Equal(seconds, game.Game.Flow.BestTimes.GetLap(fileName));
            string state = game.GetState().ToJson();
            Assert.Contains("\"lap\": 2", state, StringComparison.Ordinal);
            Assert.Contains("\"track\": \"" + fileName, state, StringComparison.Ordinal);
        }

        using HeadlessGame<RoadworksGame> nextDay = HeadlessGame.Start(start => new RoadworksGame(start), playerFiles: playerFiles);
        nextDay.Play(MenuScripts.OpenTimeTrialTracks);
        Assert.Equal(seconds, nextDay.Game.Flow.BestTimes.GetLap(fileName));
        Assert.Equal(ClockText.Format(seconds), nextDay.Game.Flow.Menu!.Screen.Items[0].Value);
    }

    [Fact]
    public void AMissedCheckpointMattersMoreThanOtherMessages()
    {
        HudFile hud = TestFiles.Game.Hud;
        using HeadlessGame<RoadworksGame> game = Start();
        LapRun laps = game.Game.Drive.Laps!;
        Track track = (Track)game.Game.Drive.Place;

        Assert.Null(Hud.GetMessage(hud, laps, lapDone: null));
        Assert.Equal(("Lap 1:00.00", false), Hud.GetMessage(hud, laps, Hud.PutTimeInto(hud.LapDoneText, 60.0)));

        GoThrough(0);
        GoThrough(2);
        Assert.Equal((hud.MissedCheckpointText, true), Hud.GetMessage(hud, laps, lapDone: "Lap"));

        void GoThrough(int gate)
        {
            RoadPlace place = track.Gates[gate].Place;
            laps.Step(place.Middle - place.Forward, place.Middle + place.Forward, place.Forward, 0.1f);
        }
    }

    /// <summary>This is how a track is made: move a point in the file, and press a key to drive on the new road.</summary>
    [Fact]
    public void ACornerCanBeMovedWhileTheGameRuns()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        GoToTimeTrial(game);
        game.Play("hold throttle for 200 steps");
        float length = ((Track)game.Game.Drive.Place).Line.Length;

        folder.Replace("tracks/meadow-loop.json", "\"x\": 280, \"z\": -180", "\"x\": 310, \"z\": -210");
        game.Play("press read-data-again");

        Track track = (Track)game.Game.Drive.Place;
        Assert.False(game.Game.Notice!.IsMistake);
        Assert.True(track.Line.Length > length + 20f);
        Assert.True(track.Line.FindNearest(game.Game.Drive.Car.Body.Position).IsOnRoad);

        folder.Replace("tracks/meadow-loop.json", "\"x\": 310, \"z\": -210", "\"x\": 0, \"z\": 300");
        game.Play("press read-data-again");
        Assert.True(game.Game.Notice!.IsMistake);
        Assert.Contains("tracks/meadow-loop.json", game.Game.Notice.Text, StringComparison.Ordinal);
        Assert.Same(track, game.Game.Drive.Place);
    }

    [Fact]
    public void ATrackThatIsGoneMakesRoomForTheFirstOne()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        GoToTimeTrial(game);
        game.Play(MenuScripts.OpenOtherTracks + "\npress menu-down\npress menu-select");

        folder.Replace("tracks.json", "\"tracks/ridge-road.json\",", string.Empty);
        game.Play("press read-data-again");

        Assert.Equal("tracks/meadow-loop.json", ((Track)game.Game.Drive.Place).FileName);
        Assert.Equal(0, game.Game.Flow.PlaceIndex);
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(
                start => new RoadworksGame(start), canTakeScreenshots: true);
            Image title = game.TakeScreenshot();
            game.Play(MenuScripts.OpenColors);
            Image colors = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-down\npress menu-select");
            Image settings = game.TakeScreenshot();
            game.Play("press menu-back\npress menu-up\npress menu-up\npress menu-up");
            MenuScripts.GoToRace(game);
            Image race = game.TakeScreenshot();
            game.Game.Flow.ShowResults(place: 2, isNewBest: false);
            Image results = game.TakeScreenshot();
            game.Game.Flow.LeaveResults();
            game.Play(MenuScripts.GoToTitle + "\nwait 1 step");
            GoToTimeTrial(game);
            game.Play("hold throttle for 200 steps");
            Image driving = game.TakeScreenshot();
            game.Play("press change-view");
            Image close = game.TakeScreenshot();
            game.Play("press read-data-again");
            Image notice = game.TakeScreenshot();
            game.Play("press pause");
            Image paused = game.TakeScreenshot();
            game.Play("press pause\n" + MenuScripts.OpenOtherTracks);
            Image tracks = game.TakeScreenshot();
            GoToTestArea(game);
            Image area = game.TakeScreenshot();

            Assert.All(
                [title, colors, settings, race, results, driving, close, notice, paused, tracks, area], AssertShowsSomething);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    /// <summary>Starts a time trial on the first track, where the car is alone and drives at once.</summary>
    private static HeadlessGame<RoadworksGame> Start()
    {
        HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start));
        GoToTimeTrial(game);
        return game;
    }

    private static void GoToTimeTrial(HeadlessGame<RoadworksGame> game)
    {
        game.Play(MenuScripts.OpenTimeTrialTracks + "\nhold menu-select for 1 step\nwait 1 step");
        game.Game.Drive.StartAgain();
        game.Game.Camera.JumpTo(game.Game.Drive.Car.Body.Position, game.Game.Drive.Car.Forward);
    }

    private static HeadlessGame<RoadworksGame> StartInTestArea()
    {
        HeadlessGame<RoadworksGame> game = Start();
        GoToTestArea(game);
        return game;
    }

    /// <summary>Chooses the line below the last track.</summary>
    private static void GoToTestArea(HeadlessGame<RoadworksGame> game)
    {
        if (game.Game.Flow.Screen != GameScreen.TimeTrialTracks)
        {
            game.Play(MenuScripts.OpenOtherTracks);
        }

        foreach (TrackEntry _ in TestFiles.Game.Tracks)
        {
            game.Play("press menu-down");
        }

        game.Play("hold menu-select for 1 step\nwait 1 step");
        Assert.IsType<TestArea>(game.Game.Drive.Place);
        game.Game.Drive.StartAgain();
        game.Game.Camera.JumpTo(game.Game.Drive.Car.Body.Position, game.Game.Drive.Car.Forward);
    }

    private static float GetCameraDistance(HeadlessGame<RoadworksGame> game)
    {
        return Vector3.Distance(game.Game.Camera.Eye, game.Game.Drive.Car.Body.Position);
    }

    private static void AssertShowsSomething(Image picture)
    {
        Color corner = picture.GetPixel(0, 0);

        IEnumerable<Color> everyFourthPixel =
            from y in Enumerable.Range(0, picture.Height / 4)
            from x in Enumerable.Range(0, picture.Width / 4)
            select picture.GetPixel(x * 4, y * 4);
        Assert.Contains(everyFourthPixel, color => color != corner);
    }
}
