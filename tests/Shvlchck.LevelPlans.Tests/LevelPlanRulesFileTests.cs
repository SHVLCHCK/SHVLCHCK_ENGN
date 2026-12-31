// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;

namespace Shvlchck.LevelPlans.Tests;

/// <summary>Mistakes in the rules of a file name the file, the line and what to do.</summary>
public sealed class LevelPlanRulesFileTests
{
    private const string FileName = "levels.json";

    private const string Right = """
        {
          "formatVersion": 1,
          "plan": {
            "kinds": { "fight": { "mayRepeat": true } },
            "ways": { "least": 1, "most": 2 },
            "levels": [
              {
                "rows": [
                  { "places": 1, "kinds": { "fight": 1 } },
                  { "places": 2, "kinds": { "fight": 1 } }
                ]
              }
            ]
          }
        }
        """;

    [Fact]
    public void AFileWithoutMistakesGivesPlans()
    {
        LevelPlan plan = new LevelPlanMaker(Read(Right), CreateRooms()).Make(1);
        Assert.Equal([1, 2], plan.Places[0].LeadsTo);
    }

    [Theory]
    [InlineData("\"least\": 1", "\"least\": 5", "levels.json, line 5, column 13: In 'ways', 'least' is 5 and 'most' is only 2.")]
    [InlineData("\"places\": 2", "\"places\": 3", "levels.json, line 9, column 11: Level 1, row 1: The next row has 3 places, but only 2 ways can lead there.")]
    [InlineData("\"places\": 2, \"kinds\": { \"fight\"", "\"places\": 2, \"kinds\": { \"rest\"", "levels.json, line 10, column 11: Level 1, row 2: There is no kind 'rest'.")]
    public void AMistakeIsFoundInItsLine(string right, string wrong, string expected)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Read(Right.Replace(right, wrong, StringComparison.Ordinal)));
        Assert.Equal("SHV32001", error.Code);
        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    private static LevelPlanRoom[] CreateRooms()
    {
        return [.. Enumerable.Range(1, 3).Select(number => new LevelPlanRoom($"room-{number}", "fight", null, 3))];
    }

    private static LevelPlanRules Read(string contents)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo(FileName), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        LevelTestFile file = data.Read(FileName, LevelTestFile.Format);
        LevelPlanRulesCheck.ThrowIfWrong(data, FileName, "plan", file.Plan, CreateRooms());
        return file.Plan;
    }
}

/// <summary>A file as a game would have it.</summary>
internal sealed record LevelTestFile
{
    public static DataFormat<LevelTestFile> Format { get; } = new("levels", version: 1, "Levels.", TestJson.Default.LevelTestFile);

    [DataValue("The rules.")]
    public required LevelPlanRules Plan { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LevelTestFile))]
internal sealed partial class TestJson : JsonSerializerContext;
