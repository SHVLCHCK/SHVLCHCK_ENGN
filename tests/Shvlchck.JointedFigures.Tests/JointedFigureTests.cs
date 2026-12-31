// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.JointedFigures.Tests;

public sealed class JointedFigureTests : IDisposable
{
    private const string FigureFile = """
        {
          "formatVersion": 1,
          "picture": "robot.png",
          "pixelsPerUnit": 1,
          "height": 20,
          "degreesFromAbove": 30,
          "build": {
            "joints": {
              "body": { "at": [0, 10, 0] },
              "arm": { "at": [5, 15, 0], "on": "body" }
            },
            "parts": [
              { "picture": "body", "on": "body" },
              { "picture": "arm", "on": "arm" }
            ]
          },
          "pictures": {
            "body": { "middle": [0, 0, 0], "sides": [ { "from": [0, 30], "inside": [0, 0, 8, 8, 4, 4], "line": [0, 0, 8, 8, 4, 4] } ] },
            "arm": { "middle": [0, 0, 0], "sides": [ { "from": [0, 30], "inside": [0, 0, 8, 8, 4, 4], "line": [0, 0, 8, 8, 4, 4] } ] }
          }
        }
        """;

    private const string MovementsFile = """
        {
          "formatVersion": 1,
          "movements": {
            "wave": {
              "seconds": 1,
              "flowSeconds": 0.1,
              "poses": [
                { "at": 0, "joints": { "arm": { "move": [0, 0, 0] } } },
                { "at": 1, "joints": { "arm": { "move": [0, 4, 0] } } }
              ]
            }
          }
        }
        """;

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AFigureIsReadFromItsTwoFiles()
    {
        JointedFigure figure = Load();

        Assert.Equal(["body", "arm"], figure.JointNames);
        Assert.Equal(new Vector3(5f, 19f, 0f), figure.FindJoint("wave", 1f, "arm").Place);
        Assert.Contains("body, arm", Assert.Throws<ArgumentException>(() => figure.FindJoint("wave", 0f, "leg")).Message);
        Assert.Contains("wave", Assert.Throws<ArgumentException>(() => figure.FindJoint("jump", 0f, "arm")).Message);
    }

    /// <summary>Each of these files is right for its schema, but its parts do not fit together. The message leads to the line.</summary>
    [Theory]
    [InlineData("\"on\": \"body\" },\n      { \"picture\": \"arm\"", "\"on\": \"body\" },\n      { \"picture\": \"leg\"", "robot.json, line 14, column 20: There is no picture 'leg'")]
    [InlineData("[5, 15, 0], \"on\": \"body\"", "[5, 15, 0], \"on\": \"chest\"", "robot.json, line 10, column 40: There is no joint 'chest' before this one")]
    [InlineData("\"at\": [5, 15, 0]", "\"at\": [5, 15]", "robot.json, line 10, column 22: This needs 3 numbers")]
    public void AMistakeInTheFigureIsNamedWithItsLine(string right, string wrong, string message)
    {
        Assert.Contains(right, FigureFile.ReplaceLineEndings("\n"));

        AssertMistake(message, FigureFile.ReplaceLineEndings("\n").Replace(right, wrong, StringComparison.Ordinal), MovementsFile);
    }

    [Theory]
    [InlineData("\"at\": 1,", "\"at\": 0,", "robot-movements.json, line 9, column 17: The poses of 'wave' must be in the order of their moments")]
    [InlineData("\"arm\": { \"move\": [0, 0, 0]", "\"leg\": { \"move\": [0, 0, 0]", "robot-movements.json, line 8, column 39: There is no joint 'leg'")]
    [InlineData("\"seconds\": 1,", "\"repeats\": true,", "robot-movements.json, line 4, column 13: The movement 'wave' needs either 'seconds' or 'roundLength'")]
    public void AMistakeInAMovementIsNamedWithItsLine(string right, string wrong, string message)
    {
        Assert.Contains(right, MovementsFile);

        AssertMistake(message, FigureFile, MovementsFile.Replace(right, wrong, StringComparison.Ordinal));
    }

    [Fact]
    public void ACheckFindsAMovementThatTearsTheFigureApart()
    {
        JointedMovementsFile movements = new()
        {
            Movements = new Dictionary<string, JointedMovementEntry>
            {
                ["stand"] = new() { Seconds = 1f, FlowSeconds = 0f, Poses = [TestFigure.CreatePose(0f, "body", 0f)] },
                ["torn"] = new() { Seconds = 1f, FlowSeconds = 0f, Poses = [TestFigure.CreatePose(0f, "right-foot", 40f)] },
            },
        };
        JointedFigure figure = TestFigure.CreateModel(movements: movements);

        Assert.Equal(1f, figure.CheckMovement("stand").LongestBone, 0.001f);
        Assert.InRange(figure.CheckMovement("stand").FarthestPlace, 0.5f, 1f);
        Assert.True(figure.CheckMovement("torn").LongestBone > 2f);
        Assert.True(figure.CheckMovement("torn").FarthestPlace > 1.9f);
    }

    [Fact]
    public void AFigureWithoutItsPictureCannotBeDrawn()
    {
        JointedActor actor = new(TestFigure.CreateModel(), "stand", Vector3.Zero, Vector2.UnitX, height: 2f);

        Assert.Throws<InvalidOperationException>(() => actor.CreateSprites(0f, Vector3.Zero, new(), new ScreenSize(100, 100), []));
    }

    [Fact]
    public void ADrawingProgramFindsWhereAPictureHangs()
    {
        JointPlace body = JointedPictures.FindHangingPlace(TestFigure.Build, "body", "test.json");
        JointPlace leg = JointedPictures.FindHangingPlace(TestFigure.Build, "leg", "test.json");

        Assert.Equal(new JointPlace(new Vector3(0f, 10f, 0f), Quaternion.Identity), body);
        Assert.Equal(new Vector3(0f, 10f, 2f), leg.Place);
        FigureSkeletonTests.AssertMistake("No part of the build shows the picture 'wing'", () => JointedPictures.FindHangingPlace(TestFigure.Build, "wing", "figures/test.json"));
    }

    [Fact]
    public void ThePictureOfASideIsSeenFromThatSide()
    {
        ViewDirections front = JointedPictures.GetDirections(around: 0f, above: 0f);

        Assert.Equal(Vector3.UnitX, front.Toward);
        Assert.Equal(Vector3.UnitY, front.Up);
        Assert.True(Vector3.Distance(Vector3.UnitZ, JointedPictures.GetDirections(90f, 0f).Toward) < 0.001f);
    }

    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (JointedFigureFile.Format.CreateSchema(), "schemas/jointed-figure.schema.json"),
            (JointedMovementsFile.Format.CreateSchema(), "schemas/jointed-movements.schema.json"));
    }

    private void AssertMistake(string message, string figure, string movements)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Load(figure, movements));
        Assert.StartsWith($"SHV35001: {message}", exception.Message);
    }

    private JointedFigure Load(string figure = FigureFile, string movements = MovementsFile)
    {
        // Only its name counts, because nothing is drawn.
        File.WriteAllBytes(folder.PathTo("robot.png"), []);
        File.WriteAllText(folder.PathTo("robot.json"), figure);
        File.WriteAllText(folder.PathTo("robot-movements.json"), movements);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return JointedFigure.Load(data, "robot.json", "robot-movements.json");
    }
}
