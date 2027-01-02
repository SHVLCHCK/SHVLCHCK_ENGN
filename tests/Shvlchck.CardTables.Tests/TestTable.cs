// 270102_code
// 270102_documentation
using System.Text.Json.Nodes;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.CardMatchViews.Tests;
using Shvlchck.CardOpponents;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables.Tests;

/// <summary>A table of the engine with one of the games of the tests, and with a hand that plays at it.</summary>
internal sealed class TestTable : IDisposable
{
    public const int StepsPerSecond = 60;
    public const string TableFileName = "card-table.json";

    public static readonly ScreenSize Screen = new(1280, 720);

    /// <summary>Words for a game whose cards have nothing to say.</summary>
    private const string FewWords =
        """{ "formatVersion": 1, "joins": { "list": "{first}, {second}", "then": "{first}, then {second}", "and": "{first} and {second}", "sentence": "{text}." } }""";

    private readonly TestEffects effects = new();
    private readonly MatchCardLooks looks;

    /// <param name="graphics">The graphics card.</param>
    /// <param name="match">The match.</param>
    /// <param name="chooseForOther">What the other side does, or null for the computer opponent.</param>
    /// <param name="missing">A mark or a sign that the files of the faces do not have, or null.</param>
    public TestTable(GraphicsDevice graphics, CardMatch match, Func<MatchView, MatchChoice>? chooseForOther = null, string? missing = null)
    {
        CardCatalog catalog = match.Catalog;
        using GameData data = GameData.OpenFolder(TestGames.DataFolder);
        CardWords words = LoadWords(data, catalog);
        looks = LoadLooks(data, catalog, words, graphics, missing);
        Table = new CardMatchTable(Load(catalog), looks, words, effects.Load(), sounds: null, graphics, StepsPerSecond);
        Table.Begin(match, chooseForOther ?? new CardOpponent(catalog).Choose, "Me", "You");
    }

    public CardMatchTable Table { get; }

    /// <summary>Everything that the table asked the game to play.</summary>
    public List<TableSound> Heard { get; } = [];

    /// <summary>Reads the table of the tests for a game of cards. A game without shards gets a table without them.</summary>
    /// <param name="catalog">The cards.</param>
    /// <param name="change">Changes the file, such as for a mistake.</param>
    public static CardTableFile Load(CardCatalog catalog, Action<JsonObject>? change = null)
    {
        JsonObject file = JsonNode.Parse(File.ReadAllText(Path.Combine(TestGames.DataFolder, TableFileName)))!.AsObject();

        if (catalog.Rules.Shards is null)
        {
            foreach (string place in new[] { "own", "other", "ownBar", "otherBar" })
            {
                file[place]!.AsObject().Remove("shards");
            }
        }

        if (catalog.Rules.Kinds.ContainsKey("crown"))
        {
            foreach (string side in new[] { "own", "other" })
            {
                file[side]!["rows"] = new JsonObject { ["crown"] = file[side]!["rows"]!["creature"]!.DeepClone() };
            }
        }

        change?.Invoke(file);
        using TestFolder folder = new();
        folder.Write(TableFileName, file.ToJsonString(new() { WriteIndented = true }));
        using GameData data = GameData.OpenFolder(folder.Path);
        return CardTableFile.Load(data, catalog, TableFileName);
    }

    public TableWish Step(TableInput input = default)
    {
        TableWish wish = Table.Step(input with { ScreenSize = Screen });
        Heard.AddRange(Table.Sounds);
        return wish;
    }

    public void Dispose()
    {
        Table.Dispose();
        looks.Dispose();
        effects.Dispose();
    }

    private static CardWords LoadWords(GameData data, CardCatalog catalog)
    {
        if (catalog.Rules.Keywords is not null)
        {
            return CardWords.Load(data, catalog, "card-words.json");
        }

        using TestFolder folder = new();
        folder.Write("card-words.json", FewWords);
        using GameData few = GameData.OpenFolder(folder.Path);
        return CardWords.Load(few, catalog, "card-words.json");
    }

    private static MatchCardLooks LoadLooks(GameData data, CardCatalog catalog, CardWords words, GraphicsDevice graphics, string? missing)
    {
        if (missing is null)
        {
            return new MatchCardLooks(data, catalog, words, "card-faces.json", graphics) { UsualGroup = "none" };
        }

        using TestFolder folder = new();
        Directory.CreateDirectory(Path.Combine(folder.Path, "fonts"));

        foreach (string file in new[] { "card-faces.json", "signs.json", "fonts/plain.json", "fonts/plain.png" })
        {
            File.Copy(Path.Combine(TestGames.DataFolder, file), Path.Combine(folder.Path, file));
        }

        foreach ((string file, string group) in new[] { ("card-faces.json", "marks"), ("signs.json", "signs") })
        {
            JsonObject contents = JsonNode.Parse(File.ReadAllText(Path.Combine(folder.Path, file)))!.AsObject();
            contents[group]!.AsObject().Remove(missing);
            folder.Write(file, contents.ToJsonString());
        }

        using GameData changed = GameData.OpenFolder(folder.Path);
        return new MatchCardLooks(changed, catalog, words, "card-faces.json", graphics) { UsualGroup = "none" };
    }
}
