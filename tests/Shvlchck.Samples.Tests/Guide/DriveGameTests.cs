// 261227_code
// 261227_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Roads;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for games with cars and roads.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class DriveGameTests : IDisposable
{
    private readonly GuideGameData folder = new("drive-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheCarStandsAtTheStartAndDrivesAlongTheRoad()
    {
        using HeadlessGame<DriveGame> game = Start();
        game.Play("wait 60 steps");
        Assert.InRange((float)Read(game)["speed"]!, -0.01f, 0.01f);

        game.Play("hold move-up for 120 steps");

        JsonNode state = Read(game);
        Assert.InRange((float)state["speed"]!, 10f, 30f);
        Assert.InRange((float)state["wayAlongRoad"]!, 10f, 40f);
        Assert.InRange((float)state["toRight"]!, -0.5f, 0.5f);
    }

    [Fact]
    public void BesideTheRoadThePlayerCanPutTheCarBack()
    {
        using HeadlessGame<DriveGame> game = Start();
        game.Play("hold move-up and move-right for 90 steps");
        Assert.False((bool)Read(game)["isOnRoad"]!);

        game.Play("press put-back");

        Assert.InRange((float)Read(game)["toRight"]!, -0.1f, 0.1f);
    }

    /// <summary>Steers to the middle of the road ahead, as a computer driver would.</summary>
    [Fact]
    public void ARoundIsALap()
    {
        DriveFile file = DriveFile.Load(folder.Data);
        DriveWorld world = new(file, CarSettings.Load(folder.Data, "car.json"));

        for (int step = 0; step < 60 * 90 && world.Laps == 0; step++)
        {
            world.Step(DriveAlong(world), 1f / 60f);
        }

        Assert.Equal(1, world.Laps);
        Assert.Equal(0f, world.HitOnWall);
    }

    [Fact]
    public void AMistakeInTheRoadIsFoundInTheFile()
    {
        string path = Path.Combine(folder.FolderPath, DriveFile.FileName);
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"to\": \"far\"", "\"to\": \"fra\"", StringComparison.Ordinal));

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => DriveFile.Load(folder.Data));

        Assert.Contains("'fra'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDriveLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<DriveGame> game = Start(canTakeScreenshots: true);
            game.Play("hold move-up for 100 steps\nhold move-up and move-right for 12 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Drive.png", picture);
    }

    private static CarControls DriveAlong(DriveWorld world)
    {
        Car car = world.Car;
        RoadLine line = world.Land.Line;
        Vector3 way = line.GetPlace(line.FindNearest(car.Body.Position).Place.Distance + 10f).Middle - car.Body.Position;
        float right = (car.Forward.X * way.Z) - (car.Forward.Z * way.X);
        return new CarControls(car.ForwardSpeed < 10f ? 0.6f : 0f, 0f, Math.Clamp(right * 0.3f, -1f, 1f));
    }

    private HeadlessGame<DriveGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(start => new DriveGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data);
    }

    private static JsonNode Read(HeadlessGame<DriveGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
