// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;

namespace Shvlchck.Numbers.Tests;

/// <summary>Mistakes in a file with upgrades name the file, the line and what to do.</summary>
public sealed class UpgradesCheckTests
{
    private const string FileName = "upgrades.json";

    private const string Right = """
        {
          "formatVersion": 1,
          "numbers": {
            "reach": { "start": 1, "least": 1, "most": 3 }
          },
          "upgrades": {
            "pole": { "most": 2, "changes": [ { "number": "reach", "add": 1 } ] }
          }
        }
        """;

    [Fact]
    public void AFileWithoutMistakesPasses()
    {
        Check(Right);
    }

    [Theory]
    [InlineData("\"start\": 1", "\"start\": 9", "upgrades.json, line 4, column 6: 'start' is 9, but it must lie between 'least' (1) and 'most' (3).")]
    [InlineData("\"number\": \"reach\"", "\"number\": \"rich\"", "upgrades.json, line 7, column 6: There is no number 'rich'. The numbers are: reach.")]
    [InlineData("\"add\": 1", "\"add\": 0", "upgrades.json, line 7, column 6: The change of 'reach' does nothing.")]
    [InlineData("\"most\": 2,", "\"most\": 3,", "upgrades.json, line 7, column 6: Number 3 of it changes nothing. Lower its 'most' to 2")]
    public void AMistakeIsFoundInItsLine(string right, string wrong, string expected)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Check(Right.Replace(right, wrong, StringComparison.Ordinal)));
        Assert.Equal("SHV31001", error.Code);
        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("rich", 1f, "There is no number 'rich'")]
    [InlineData("reach", 0f, "'reach' does nothing")]
    [InlineData("reach", -1f, "'reach' does nothing")]
    [InlineData("reach", 1f, null)]
    public void ChangesOfWornThingsAreCheckedToo(string number, float add, string? expected)
    {
        Dictionary<string, NumberSettings> numbers = new() { ["reach"] = new NumberSettings { Start = 1f, Least = 1f, Most = 3f } };
        string? mistake = UpgradesCheck.FindMistake(numbers, [new NumberChange { Number = number, Add = add }]);
        Assert.Equal(expected is null, mistake is null);
        Assert.Contains(expected ?? "", mistake ?? "", StringComparison.Ordinal);
    }

    private static void Check(string contents)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo(FileName), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        UpgradeTestFile file = data.Read(FileName, UpgradeTestFile.Format);
        UpgradesCheck.ThrowIfWrong(data, FileName, UpgradeOffers.Create(file.Numbers, file.Upgrades));
    }
}

/// <summary>A file as a game would have it.</summary>
internal sealed record UpgradeTestFile
{
    public static DataFormat<UpgradeTestFile> Format { get; } = new("upgrades", version: 1, "Upgrades.", TestJson.Default.UpgradeTestFile);

    [DataValue("The numbers.")]
    public required IReadOnlyDictionary<string, NumberSettings> Numbers { get; init; }

    [DataValue("The upgrades.")]
    public required IReadOnlyDictionary<string, UpgradeSettings> Upgrades { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(UpgradeTestFile))]
internal sealed partial class TestJson : JsonSerializerContext;
