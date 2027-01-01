// 270101_code
// 261227_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Physics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cars.Tests;

public sealed class CarSettingsTests
{
    private static readonly string FileText = File.ReadAllText(Path.Combine(CarLab.DataFolder, "car.json"));

    /// <summary>Every number of a car, by the names that lead to it. Lists have the number of an item instead of a name.</summary>
    public static TheoryData<string> NumberPaths => [.. FindNumbers(ReadNode(), string.Empty)];

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((CarSettings.Format.CreateSchema(), "schemas/car.schema.json"));
    }

    [Theory]
    [InlineData("\"slidingSlip\": 0.5", "\"slidingSlip\": 0.05", "line 30", "'tires.slidingSlip' must be above")]
    [InlineData("\"shiftDownAt\": 0.6", "\"shiftDownAt\": 0.9", "line 43", "'engine.shiftDownAt' must be below")]
    [InlineData("\"topSpeed\": 24", "\"topSpeed\": 12", "line 38", "'engine.gears[1].topSpeed' must be above")]
    public void NumbersThatDoNotFitTogetherAreRefusedWithTheirLine(string oldText, string newText, string line, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => LoadText(FileText.Replace(oldText, newText, StringComparison.Ordinal)));

        Assert.Equal("SHV12001", exception.Code);
        Assert.Contains("car.json, " + line, exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("chassis", "balls")]
    [InlineData("engine", "gears")]
    public void AnEmptyListIsRefused(string group, string list)
    {
        JsonNode car = ReadNode();
        car[group]![list] = new JsonArray();
        car["formatVersion"] = 1;

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => LoadText(car.ToJsonString()));

        Assert.Contains($"'{group}.{list}' is empty", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AllMistakesAreInOneMessage()
    {
        string text = FileText.Replace("\"slidingSlip\": 0.5", "\"slidingSlip\": 0.05", StringComparison.Ordinal)
            .Replace("\"shiftDownAt\": 0.6", "\"shiftDownAt\": 0.9", StringComparison.Ordinal);

        string message = Assert.Throws<ShvlchckException>(() => LoadText(text)).Message;

        Assert.Contains("'tires.slidingSlip'", message, StringComparison.Ordinal);
        Assert.Contains("'engine.shiftDownAt'", message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The limits are written down twice: for the schema of the file, and for settings that are made in code. A number just outside of the
    /// schema must also be refused by the car.
    /// </summary>
    [Theory]
    [MemberData(nameof(NumberPaths))]
    public void ACarRefusesTheSameNumbersAsTheSchema(string path)
    {
        (double minimum, double maximum) = FindLimits(path);

        foreach (double wrong in new[] { minimum - 0.01, maximum + 0.01 })
        {
            CarSettings settings = ReadUnchecked(path, wrong);
            Assert.Throws<ArgumentException>(() => new Car(settings, CreateWorld()));
        }
    }

    [Fact]
    public void ACarMadeInCodeIsCheckedToo()
    {
        CarSettings settings = CarLab.Settings with { Engine = CarLab.Settings.Engine with { Gears = [] } };

        ArgumentException exception = Assert.Throws<ArgumentException>(() => new Car(settings, CreateWorld()));

        Assert.Contains("'engine.gears' is empty", exception.Message, StringComparison.Ordinal);
    }

    private static PhysicsWorld CreateWorld()
    {
        return new PhysicsWorld { Gravity = -System.Numerics.Vector3.UnitY };
    }

    private static CarSettings LoadText(string text)
    {
        string folder = Directory.CreateTempSubdirectory("shvlchck-car-").FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "car.json"), text);
            using GameData data = GameData.OpenFolder(folder);
            return CarSettings.Load(data, "car.json");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static JsonNode ReadNode()
    {
        JsonNode node = JsonNode.Parse(FileText)!;
        node.AsObject().Remove("$schema");
        node.AsObject().Remove("formatVersion");
        return node;
    }

    private static CarSettings ReadUnchecked(string path, double number)
    {
        JsonNode root = ReadNode();
        string[] names = path.Split('.');
        JsonNode group = names[..^1].Aggregate(root, GetPart);
        group[names[^1]] = number;
        return System.Text.Json.JsonSerializer.Deserialize(root, CarsJson.Default.CarSettings)!;
    }

    /// <summary>Follows the names through the saved schema, whose lists describe one item for all.</summary>
    private static (double Minimum, double Maximum) FindLimits(string path)
    {
        JsonNode schema = JsonNode.Parse(CarSettings.Format.CreateSchema())!;
        JsonNode place = schema;

        foreach (string name in path.Split('.'))
        {
            place = int.TryParse(name, out _) ? place["items"]! : place["properties"]![name]!;
        }

        return (place["minimum"]!.GetValue<double>(), place["maximum"]!.GetValue<double>());
    }

    private static IEnumerable<string> FindNumbers(JsonNode node, string path)
    {
        return node switch
        {
            JsonObject group => group.SelectMany(part => FindNumbers(part.Value!, $"{path}{part.Key}.")),
            JsonArray list => list.Take(1).SelectMany(item => FindNumbers(item!, $"{path}0.")),
            _ => [path.TrimEnd('.')],
        };
    }

    private static JsonNode GetPart(JsonNode node, string name)
    {
        return node is JsonArray list ? list[int.Parse(name, System.Globalization.CultureInfo.InvariantCulture)]! : node[name]!;
    }

    [Fact]
    public void KeysBecomeWhatTheDriverDoes()
    {
        InputState input = new(["gas", "brake", "left", "right"]);
        input.Advance([1f, 0f, 0.25f, 1f], mousePosition: null, new ScreenSize(640, 480));

        Assert.Equal(new CarControls(Throttle: 1f, Brake: 0f, Steering: 0.75f), CarControls.Read(input, "gas", "brake", "left", "right"));
    }
}
