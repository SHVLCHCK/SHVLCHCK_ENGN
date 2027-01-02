// 270102_code
// 270102_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>What the check command finds in the files of a card game, with the game from the guide.</summary>
public sealed class CardFilesCheckTests : IDisposable
{
    private static readonly string Repository = SavedSchema.FindRepository();

    private static readonly string[] EffectFiles =
    [
        "garden-effects.json", "garden-faces.json", "garden-signs.json", "effects/garden-gone.json", "effects/garden-number.json", "effects/garden-ring.json",
    ];

    private static readonly string[] FileNames = ["card-rules", "garden-cards", "card-words", "card-decks", "card-opponent", "deck-filling"];

    private readonly TemporaryFolder folder = new();
    private readonly PretendGame game;

    public CardFilesCheckTests()
    {
        game = new PretendGame(folder);

        string schemas = Path.Combine(Repository, "schemas");

        foreach (string schema in Directory.EnumerateFiles(schemas, "card-*.schema.json").Append(Path.Combine(schemas, "deck-filling.schema.json")))
        {
            File.Copy(schema, folder.PathTo("schemas", Path.GetFileName(schema)));
        }

        foreach (string name in FileNames)
        {
            WriteCards($"cards/{name}.json", name);
        }
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void GoodCardFilesHaveNoProblems()
    {
        Assert.Empty(FindProblems());
    }

    [Theory]
    [InlineData("card-rules", "\"Winged\": \"flies\"", "\"Winged\": \"armored\"", "are the same keyword")]
    [InlineData("garden-cards", "\"kind\": \"banner\"", "\"kind\": \"flag\"", "There is no kind 'flag'")]
    [InlineData("card-words", "\"when\": \"turnBegins\"", "\"when\": \"turnEnds\"", "There are no words for 'turnBegins', and the card 'queen' needs them")]
    [InlineData("card-decks", "\"wasp\": 5", "\"hornet\": 5", "There is no card 'hornet'")]
    [InlineData("card-opponent", "\"banner\": -1", "\"flag\": -1", "There is no kind 'flag'")]
    [InlineData("deck-filling", "\"banner\": 1", "\"flag\": 1", "There is no kind 'flag'")]
    public void AMistakeIsReportedOnceWithItsFileAndLine(string file, string from, string to, string expected)
    {
        WriteCards($"cards/{file}.json", file, text => text.Replace(from, to));

        string problem = Assert.Single(FindProblems());
        Assert.Matches($"data/cards/{file}[.]json, line [0-9]+: ", problem);
        Assert.Contains(expected, problem);
    }

    [Fact]
    public void AMistakeThatTheSchemaFindsLeadsToNoOthers()
    {
        WriteCards("cards/garden-cards.json", "garden-cards", text => text.Replace("\"wasp\"", "\"hornet\"").Replace("\"cost\": 3", "\"cost\": \"three\""));

        Assert.Contains("'cards.queen.cost' is \"three\"", Assert.Single(FindProblems()));
    }

    [Fact]
    public void TwoCardGamesInOneProgramAreCheckedApart()
    {
        foreach (string name in FileNames)
        {
            WriteCards($"more/{name}.json", name);
        }

        Assert.Empty(FindProblems());
    }

    /// <summary>Nobody knows to which rules the cards belong, so only the rules themselves are checked.</summary>
    [Fact]
    public void TwoFilesOfRulesInOneFolderAreBothChecked()
    {
        WriteCards("cards/garden-cards.json", "garden-cards", text => text.Replace("\"kind\": \"banner\"", "\"kind\": \"flag\""));
        WriteCards("cards/more-rules.json", "card-rules");
        Assert.Empty(FindProblems());

        WriteCards("cards/more-rules.json", "card-rules", text => text.Replace("\"Winged\": \"flies\"", "\"Winged\": \"armored\""));
        string problem = Assert.Single(FindProblems());
        Assert.Matches("data/cards/more-rules[.]json, line [0-9]+: ", problem);
        Assert.Contains("are the same keyword", problem);
    }

    [Fact]
    public void CardsWithoutRulesAreOnlyComparedWithTheirSchema()
    {
        game.DeleteData("cards/card-rules.json");
        Assert.Empty(FindProblems());
    }

    /// <summary>The effects lie beside the folder with the cards, because they belong to the pictures of a game.</summary>
    [Fact]
    public void GoodEffectsOfAMatchHaveNoProblems()
    {
        WriteEffects();

        Assert.Empty(FindProblems());
    }

    [Theory]
    [InlineData("\"Sturdy\": {", "\"Steady\": {", "'Steady'")]
    [InlineData("\"effect\": \"gone\"", "\"effect\": \"lost\"", "'lost'")]
    [InlineData("\"ring.seconds\"", "\"rim.seconds\"", "rim")]
    [InlineData("\"garden\": {", "\"desert\": {", "'desert'")]
    [InlineData("\"cardEntered\": {", "\"cardArrived\": {", "'cardArrived'")]
    [InlineData("\"light\": \"glow\"", "\"light\": \"glitter\"", "'glitter'")]
    [InlineData("\"sound\": \"land\"", "\"sound\": \"thud\"", "'thud'")]
    [InlineData("sounds/wood-knock.wav", "sounds/stone-knock.wav", "stone-knock.wav")]
    public void ANameInTheEffectsOfAMatchThatDoesNotExistIsFound(string from, string to, string expected)
    {
        WriteEffects(("garden-effects.json", from, to));

        string problem = Assert.Single(FindProblems());
        Assert.Contains("data/garden-effects.json, line ", problem, StringComparison.Ordinal);
        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    /// <summary>A mistake in an effect or in the faces is reported in its own file, and not a second time in the file that uses it.</summary>
    [Theory]
    [InlineData("effects/garden-ring.json", "\"seconds\": 0.4", "\"seconds\": \"short\"")]
    [InlineData("garden-faces.json", "\"width\": 100,\n  \"height\"", "\"width\": \"wide\",\n  \"height\"")]
    public void AMistakeInAFileThatTheEffectsUseIsReportedOnce(string file, string from, string to)
    {
        WriteEffects((file, from, to));

        Assert.Contains($"data/{file}, line ", Assert.Single(FindProblems()), StringComparison.Ordinal);
    }

    /// <summary>The table of the card match in Common Ground, in a folder beside its rules.</summary>
    [Fact]
    public void AGoodTableHasNoProblems()
    {
        WriteTable("\"life\"", "\"life\"");

        Assert.Empty(FindProblems());
    }

    [Theory]
    [InlineData("\"flag\": {", "\"banner\": {", "banner")]
    [InlineData("\"look\": \"frame\"", "\"look\": \"fence\"", "'fence'")]
    [InlineData("\"endTurn\":", "\"stopTurn\":", "stopTurn")]
    [InlineData("\"ground\": \"#d09a62\"", "\"meadow\": \"#d09a62\"", "ground")]
    public void ANameInATableThatDoesNotFitTheRulesIsFound(string from, string to, string expected)
    {
        WriteTable(from, to);

        string[] problems = FindProblems();
        Assert.NotEmpty(problems);
        Assert.All(problems, problem => Assert.Contains("data/table/card-table.json, line ", problem, StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    private string[] FindProblems()
    {
        return [.. DataFolderChecker.Check(Path.Combine(game.ProgramFolder, "data")).Problems.Select(problem => problem.ToString())];
    }

    private void WriteTable(string from, string to)
    {
        foreach (string name in FileNames)
        {
            game.DeleteData($"cards/{name}.json");
        }

        foreach ((string source, string target) in new[] { ("card-rules", "cards/card-rules"), ("cards", "cards/cards"), ("card-table", "table/card-table") })
        {
            string text = File.ReadAllText(Path.Combine(Repository, $"games/Spaces/src/data/cards/cards-with-powers/placeholder_{source}.json"));
            text = text.Replace("../../../../../../schemas/", "../../../../schemas/", StringComparison.Ordinal);
            Assert.True(source != "card-table" || text.Contains(from, StringComparison.Ordinal), $"The table has no {from}.");
            game.WriteData($"{target}.json", source == "card-table" ? text.Replace(from, to, StringComparison.Ordinal) : text);
        }
    }

    private void WriteEffects(params (string File, string From, string To)[] changes)
    {
        foreach (string schema in new[] { "match-effects", "effect", "signs", "font" })
        {
            File.Copy(Path.Combine(Repository, "schemas", $"{schema}.schema.json"), folder.PathTo("schemas", $"{schema}.schema.json"), overwrite: true);
        }

        // The font is one of the files that every new game has.
        game.WriteData("fonts/plain.json", ReadForProgram("games/Starter/src/data/fonts/plain.json"));
        File.Copy(Path.Combine(Repository, "games/Starter/src/data/fonts/plain.png"), Path.Combine(game.ProgramFolder, "data/fonts/plain.png"));

        foreach (string sound in Directory.GetFiles(Path.Combine(Repository, "tests/Shvlchck.Samples.Tests/Guide/card-show/sounds")))
        {
            Directory.CreateDirectory(Path.Combine(game.ProgramFolder, "data/sounds"));
            File.Copy(sound, Path.Combine(game.ProgramFolder, "data/sounds", Path.GetFileName(sound)));
        }

        foreach (string file in EffectFiles)
        {
            string text = ReadForProgram($"tests/Shvlchck.Samples.Tests/Guide/card-show/{file}");

            foreach ((string _, string from, string to) in changes.Where(change => change.File == file))
            {
                Assert.Contains(from, text, StringComparison.Ordinal);
                text = text.Replace(from, to, StringComparison.Ordinal);
            }

            game.WriteData(file, text);
        }
    }

    /// <summary>Reads a file whose folder is one deeper than the same one in the program of these tests, and corrects the path to its schema.</summary>
    private static string ReadForProgram(string file)
    {
        return File.ReadAllText(Path.Combine(Repository, file))
            .ReplaceLineEndings("\n")
            .Replace("\"$schema\": \"../", "\"$schema\": \"", StringComparison.Ordinal);
    }

    private void WriteCards(string name, string source, Func<string, string>? change = null)
    {
        string text = File.ReadAllText(Path.Combine(Repository, "tests/Shvlchck.Samples.Tests/Guide/card-match", $"{source}.json"));
        game.WriteData(name, change is null ? text : change(text));
    }
}
