// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Plays the real game with its real data, without a window.</summary>
public sealed class RoadworksGameTests
{
    [Fact]
    public void TheGameStartsWithDriving()
    {
        using HeadlessGame<RoadworksGame> game = Start();

        game.Play("hold throttle for 120 steps");

        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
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
        using HeadlessGame<RoadworksGame> game = Start();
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
        using HeadlessGame<RoadworksGame> game = Start();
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
    public void ThePauseMenuPutsTheCarBackAndQuits()
    {
        using HeadlessGame<RoadworksGame> game = Start();
        Vector3 start = game.Game.Drive.Car.Body.Position;
        game.Play("hold throttle for 120 steps\npress pause\npress menu-down");
        game.Play("hold menu-select for 1 step");

        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
        Assert.Equal(start, game.Game.Drive.Car.Body.Position);

        // The last line of the menu.
        game.Play("wait 1 step\npress pause\npress menu-up\npress menu-select");
        Assert.True(game.IsClosed);
    }

    [Fact]
    public void TheLicensesCanBeOpened()
    {
        using HeadlessGame<RoadworksGame> game = Start();

        // The line above Quit. Without a window nothing opens, but the game must ask for it.
        game.Play("press pause\npress menu-up\npress menu-up");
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
        Assert.Equal("67 mph", Hud.GetSpeedText(TestFiles.Game.Hud, 30f));
        Assert.Equal("22 mph", Hud.GetSpeedText(TestFiles.Game.Hud, -10f));
        Assert.Equal("Gear 3", Hud.GetGearText(TestFiles.Game.Hud, 3));
        Assert.Equal("Reverse", Hud.GetGearText(TestFiles.Game.Hud, 0));
    }

    [Fact]
    public void TheDevelopmentKeyUsesNewNumbersWhileTheCarGoesOn()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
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
        TestDrive before = game.Game.Drive;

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
        game.Play("hold throttle for 120 steps");

        folder.Replace("area.json", "\"height\": 9 }", "\"height\": 7 }");
        game.Play("hold read-data-again for 1 step");

        Assert.Equal(TestFiles.Game.Area.Start.Z, game.Game.Drive.Car.Body.Position.Z, 0.01f);
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(
                start => new RoadworksGame(start), canTakeScreenshots: true);
            Image start = game.TakeScreenshot();
            game.Play("hold throttle for 200 steps");
            Image driving = game.TakeScreenshot();
            game.Play("press change-view");
            Image close = game.TakeScreenshot();
            game.Play("press read-data-again");
            Image notice = game.TakeScreenshot();
            game.Play("press pause");
            Image paused = game.TakeScreenshot();

            Assert.All([start, driving, close, notice, paused], AssertShowsSomething);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static HeadlessGame<RoadworksGame> Start()
    {
        return HeadlessGame.Start(start => new RoadworksGame(start));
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
