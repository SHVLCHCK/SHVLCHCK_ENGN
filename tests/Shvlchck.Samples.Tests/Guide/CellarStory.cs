// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Quests;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The file with the map of a cellar.</summary>
internal sealed record CellarFile
{
    public static DataFormat<CellarFile> Format { get; } = new(
        "cellar", version: 1, "A cellar.", CellarJson.Default.CellarFile);

    [DataValue("The map. Every chest and door of finds.json has its name as a mark, and 'start' is where the player begins.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CellarFile))]
internal sealed partial class CellarJson : JsonSerializerContext;

/// <summary>A key in a chest, a door, a lamp behind it, and the quest that leads there. A game draws it and walks in it.</summary>
internal sealed class CellarStory
{
    public const string FileName = "cellar.json";

    public CellarStory(GameData data, GameMemory memory)
    {
        FindsRules finds = FindsRules.Load(data, "finds.json");
        QuestRules quests = QuestRules.Load(data, "quests.json");
        Map = TileMap.Load(data, FileName, data.Read(FileName, CellarFile.Format).Map);
        CheckInThought(finds, quests, Map.Copy());

        Carried = new CarriedThings(finds, memory);
        Places = new ChestsAndDoors(Carried, Map);
        Quests = new QuestLog(quests, memory);
    }

    /// <summary>The map. Chests and closed doors are walls in it.</summary>
    public TileMap Map { get; }

    public CarriedThings Carried { get; }

    public ChestsAndDoors Places { get; }

    public QuestLog Quests { get; }

    /// <summary>Opens what is near, and says what happened, or null when nothing is near.</summary>
    public string? Use(Vector2 feet)
    {
        if (Places.FindNear(feet, withinTiles: 0.8f) is not ChestOrDoor near)
        {
            return null;
        }

        Opening opening = Places.Open(near.Name);
        return opening.Outcome switch
        {
            OpeningOutcome.Locked => near.Lock.LockedSays,
            OpeningOutcome.AlreadyOpen => "It is empty.",
            _ when opening.Things.Count == 0 => "It opens.",
            _ => string.Join(", ", opening.Things.Select(change => change.Thing.Name)),
        };
    }

    /// <summary>Lets gifts and quests follow the facts. Call it once in each step.</summary>
    public IReadOnlyList<QuestNews> Step()
    {
        _ = Carried.FollowFacts();
        return Quests.Step();
    }

    /// <summary>A key behind its own door, or a step that can never be done, is a mistake with its file and line.</summary>
    private static void CheckInThought(FindsRules finds, QuestRules quests, TileMap map)
    {
        FindsWorld world = new([new WalkArea(FileName, map)], new MarkInArea(FileName, "start"))
        {
            Sources = [.. quests.ListFactRules().Select(rule => new FactSource(rule))],
            Goals = [.. quests.Quests.Select(quest => QuestRules.GetFinishedFact(quest.Id))],
        };
        FindsCheckResult result = FindsCheck.Walk(finds, world);
        result.ThrowIfWrong();
        quests.ThrowIfWrong(result.Facts);
    }
}
