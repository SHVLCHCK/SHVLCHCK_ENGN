// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Quests;
using Shvlchck.SavedGames;
using Shvlchck.StoryMaps;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>garden.json</c>: a map with two people, and the page that shows what is to do.</summary>
internal sealed record GardenFile
{
    public const string FileName = "garden.json";

    public static DataFormat<GardenFile> Format { get; } = new(
        "garden", version: 1, "A map with two people, and the page that shows what is to do.", GardenJson.Default.GardenFile);

    [DataValue("The conversation of each person, by the mark where the person stands.")]
    public required IReadOnlyDictionary<string, string> People { get; init; }

    [DataValue("The box in which people talk.")]
    public required ConversationStyle Talk { get; init; }

    [DataValue("The page that shows what is to do.")]
    public required QuestsScreen QuestsPage { get; init; }

    [DataValue("The map. The player begins at the mark 'start', and a look into the 'well' sets a fact.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GardenFile))]
internal sealed partial class GardenJson : JsonSerializerContext;

/// <summary>Two people who give and take a cake, a chest, a gate, and the page that shows what is to do. A game draws it and walks in it.</summary>
internal sealed class GiftStory
{
    public const string WellFact = "looked-into-the-well";
    private readonly GardenFile file;
    private readonly MenuStyle style;
    private readonly Font font;

    /// <param name="data">The game's data.</param>
    /// <param name="memory">The saved game.</param>
    /// <param name="style">How the menus of the game look.</param>
    /// <param name="font">The font of the menus.</param>
    public GiftStory(GameData data, GameMemory memory, MenuStyle style, Font font)
    {
        this.style = style;
        this.font = font;
        file = data.Read(GardenFile.FileName, GardenFile.Format);
        FindsFile finds = FindsFile.Load(data, "finds.json");
        QuestsFile quests = QuestsFile.Load(data, "quests.json");
        Map = TileMap.LoadFromAbove(data, GardenFile.FileName, file.Map);
        People = LoadPeople(data, finds);

        // Something that only the code of the game does, by the mark where it happens.
        KeyValuePair<string, string>[] factsOfPlaces = [new("well", WellFact)];
        StoryCheck.ThrowIfWrong(
            new WalkArea(GardenFile.FileName, Map.Copy()), "start", finds, quests, People, factsOfPlaces, FindSentenceMistake);

        Carried = new CarriedThings(finds, memory);
        Places = new ChestsAndDoors(Carried, Map);
        Quests = new QuestLog(quests, memory);
    }

    public TileMap Map { get; }

    public IReadOnlyList<StoryPerson> People { get; }

    public CarriedThings Carried { get; }

    public ChestsAndDoors Places { get; }

    public QuestLog Quests { get; }

    /// <summary>Makes the page that shows what is to do. Make a new one each time the player opens it.</summary>
    public QuestsMenu CreateQuestsPage(ReadingSize? textSize = null)
    {
        IEnumerable<QuestLine> lines = Quests.Quests
            .Where(quest => quest.Status != QuestStatus.NotBegun)
            .Select(quest => new QuestLine(quest.Name, quest.Says, quest.Status == QuestStatus.Finished));
        return new QuestsMenu(file.QuestsPage, style, font, [.. lines], textSize);
    }

    /// <summary>A sentence that does not fit on the page is found when the game loads.</summary>
    private string? FindSentenceMistake(string sentence)
    {
        return QuestsMenu.FindMistake(file.QuestsPage, style, font, sentence);
    }

    private StoryPerson[] LoadPeople(GameData data, FindsFile finds)
    {
        // A conversation can ask for a fact that a chest or the code of the game sets, so it has to know those too.
        IReadOnlyDictionary<string, ConversationFile> conversations =
            ConversationFile.LoadAll(data, file.People.Values, file.Talk, [.. finds.ListFacts(), WellFact]);
        return [.. file.People.Select(person => new StoryPerson(
            person.Key, Map.FindTile(person.Key, GardenFile.FileName), conversations[person.Value]))];
    }
}
