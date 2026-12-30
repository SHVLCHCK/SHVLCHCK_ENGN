// 261228_code
// 261228_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Figures.Tests;

/// <summary>Tests that files of figures say what is wrong with them, and that their schemas are current.</summary>
public sealed class FigureFileTests
{
    /// <summary>When a record in the folder Files changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (FigureFile.Format.CreateSchema(), "schemas/figure.schema.json"),
            (FacesFile.Format.CreateSchema(), "schemas/faces.schema.json"),
            (FigureMovementFile.Format.CreateSchema(), "schemas/figure-movement.schema.json"));
    }

    [Fact]
    public void AWrongFileNamesItselfAndTheMistake()
    {
        using TemporaryFolder folder = new();
        string smith = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "figures", "smith.json"));
        int hips = TestFigures.All["smith"].HipsY;
        File.WriteAllText(folder.PathTo("smith.json"), smith.Replace($"\"hipsY\": {hips}", "\"hipsY\": 299", StringComparison.Ordinal));
        Directory.CreateDirectory(folder.PathTo("art"));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Data", "art", "smith.png"), folder.PathTo("art", "smith.png"));
        using GameData data = GameData.OpenFolder(folder.FullPath);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => FigureFile.Load(data, "smith.json"));

        Assert.Equal("SHV16001", exception.Code);
        Assert.StartsWith("SHV16001: smith.json: ", exception.Message);
    }

    /// <summary>The picture of these tests has two rows with two cells each.</summary>
    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(-1, false)]
    [InlineData(500_000_000, false)]
    [InlineData(int.MaxValue, false)]
    public void ACellThatIsNotOnThePictureIsFoundHoweverLargeItsNumberIs(int cell, bool isRight)
    {
        FigureFile file = TestFigures.All["smith"] with
        {
            Values = [new FigureRange { Value = FigureValue.MouthOpen, From = 0f, To = 1f, Count = 2 }],
            Parts =
            [
                TestFigures.All["smith"].Parts[0] with
                {
                    Values = [FigureValue.MouthOpen],
                    Cell = new FigureCell { Width = 10, Height = 10, Columns = 2, FirstRow = 5 },
                    Cells = [0, cell],
                    Lefts = [0, 0],
                },
            ],
        };

        IReadOnlyList<string> mistakes = [.. file.FindMistakes(pictureWidth: 20, pictureHeight: 25)];

        Assert.Equal(isRight, mistakes.Count == 0);
    }

    [Fact]
    public void ARangeWithTheSameNumberAtBothEndsIsAMistake()
    {
        using TemporaryFolder folder = new();
        JsonNode smith = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "figures", "smith.json")))!;
        JsonNode range = smith["values"]![0]!;
        range["to"] = range["from"]!.DeepClone();
        File.WriteAllText(folder.PathTo("smith.json"), smith.ToJsonString());
        Directory.CreateDirectory(folder.PathTo("art"));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Data", "art", "smith.png"), folder.PathTo("art", "smith.png"));
        using GameData data = GameData.OpenFolder(folder.FullPath);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => FigureFile.Load(data, "smith.json"));

        Assert.Contains($"values: '{TestFigures.All["smith"].Values[0].Value}' needs two different numbers", exception.Message);
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public void APartWithoutCellsOrColumnsIsReportedAndTheOthersAreStillChecked(bool isWithoutCells, int columns)
    {
        FigurePart part = TestFigures.All["smith"].Parts[0];
        FigurePart wrong = part with
        {
            Name = "wrong",
            Cells = isWithoutCells ? [] : part.Cells,
            Cell = part.Cell with { Columns = columns },
        };
        FigureFile file = TestFigures.All["smith"] with { Parts = [wrong, part] };

        IReadOnlyList<string> mistakes = file.FindMistakes(pictureWidth: 1, pictureHeight: 1);

        Assert.Equal(2, mistakes.Count);
        Assert.Contains("'wrong' needs at least one number in 'cells'", mistakes[0]);
        Assert.Contains($"'{part.Name}' is partly outside", mistakes[1]);
    }

    [Fact]
    public void AFeelingWithoutAFaceIsReportedWithTheOnesThatExist()
    {
        FigureMovement smith = new(
            TestFigures.All["smith"], TestFigures.Faces, "smith", TestFigures.Movement, new RandomNumbers(seed: 1), stepsPerSecond: 60);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => smith.Step(new FigureGoal { Feeling = "hungry" }));

        Assert.Equal("SHV16002", exception.Code);
        Assert.Contains("'hungry'", exception.Message);
        Assert.Contains("sad", exception.Message);
    }
}
