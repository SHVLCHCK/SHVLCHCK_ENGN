// 270101_code
// 270101_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>What the check command finds in the files of a card game, with the game from the guide.</summary>
public sealed class CardFilesCheckTests : IDisposable
{
    private static readonly string Repository = SavedSchema.FindRepository();

    private static readonly string[] FileNames = ["card-rules", "garden-cards", "card-words", "card-decks", "card-opponent"];

    private readonly TemporaryFolder folder = new();
    private readonly PretendGame game;

    public CardFilesCheckTests()
    {
        game = new PretendGame(folder);

        foreach (string schema in Directory.EnumerateFiles(Path.Combine(Repository, "schemas"), "card-*.schema.json"))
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

    [Fact]
    public void CardsWithoutRulesAreOnlyComparedWithTheirSchema()
    {
        game.DeleteData("cards/card-rules.json");
        Assert.Empty(FindProblems());
    }

    private string[] FindProblems()
    {
        return [.. DataFolderChecker.Check(Path.Combine(game.ProgramFolder, "data")).Problems.Select(problem => problem.ToString())];
    }

    private void WriteCards(string name, string source, Func<string, string>? change = null)
    {
        string text = File.ReadAllText(Path.Combine(Repository, "tests/Shvlchck.Samples.Tests/Guide/card-match", $"{source}.json"));
        game.WriteData(name, change is null ? text : change(text));
    }
}
