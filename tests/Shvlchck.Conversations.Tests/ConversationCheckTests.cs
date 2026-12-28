// 261227_code
// 261226_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Conversations.Tests;

/// <summary>Each mistake is found, with its place in the file and with what to do about it.</summary>
public sealed class ConversationCheckTests : IDisposable
{
    private const string FileName = "conversations/long.json";
    private const string FirstChoice = "{ \"text\": \"First answer\", \"goTo\": \"first\" }";
    private const string LastChoice = "{ \"text\": \"Last answer\", \"goTo\": \"end\" }";

    private const string OtherFileName = "conversations/short.json";

    private readonly TemporaryFolder folder = new();

    public ConversationCheckTests()
    {
        Directory.CreateDirectory(folder.PathTo("conversations"));
        Directory.CreateDirectory(folder.PathTo("fonts"));

        foreach (string file in new[] { FileName, OtherFileName, "fonts/plain.json", "fonts/plain.png" })
        {
            File.Copy(Path.Combine(TestConversations.DataFolder, file), folder.PathTo(file));
        }
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheConversationsOfTheTestsAreRight()
    {
        Assert.Empty(FindMistakes());
    }

    [Theory]
    [InlineData("\"goTo\": \"first\"", "\"goTo\": \"frist\"", "line 14, column 43", "This leads to the part 'frist', which the conversation does not have. Its parts are first, hello, met.")]
    [InlineData("\"needs\": [\"met-somebody\"]", "\"needs\": [\"met-nobody\"]", "line 15, column 62", "Nothing ever sets the fact 'met-nobody'.")]
    [InlineData("\"needs\": [\"met-somebody\"]", "\"unless\": [\"met-nobody\"]", "line 15, column 63", "Nothing ever sets the fact 'met-nobody'.")]
    [InlineData("You chose the first one.", "You chose \u00e9.", "line 21, column", "cannot draw '\u00e9' (U+00E9)")]
    [InlineData("First answer", "First \u2026", "line 14, column", "cannot draw '\u2026' (U+2026)")]
    [InlineData("\"who\": \"Beekeeper\", \"says\": \"One.\"", "\"who\": \"B\u00e4r\", \"says\": \"One.\"", "line 10, column", "cannot draw '\u00e4' (U+00E4)")]
    [InlineData("First answer", "An answer that is so long that nobody could ever read it in one line of the small box", "line 14, column", "does not fit into one line")]
    [InlineData("\"goTo\": \"hello\"", "\"goTo\": \"end\"", "line 5, column", "over before it begins")]
    [InlineData("{ \"goTo\": \"hello\" }", "{ \"needs\": [\"met-somebody\"], \"goTo\": \"hello\" }", "line 5, column 5", "The last beginning must have no 'needs'")]
    [InlineData("{ \"goTo\": \"hello\" }", "{ \"goTo\": \"hello\" }, { \"goTo\": \"first\" }", "line 5, column 5", "the ones below it are never used")]
    [InlineData("    { \"goTo\": \"hello\" }\n", "", "line 4, column", "no beginning")]
    [InlineData("\"first\": {", "\"First\": {", "line 19, column 6", "cannot have the name 'First'")]
    [InlineData("\"first\": {", "\"end\": {", "line 19, column 6", "cannot have the name 'end'")]
    [InlineData("[{ \"who\": \"Beekeeper\", \"says\": \"You chose the first one.\" }]", "[]", "line 21, column", "Nobody says anything in the part 'first'")]
    [InlineData(LastChoice, "{ \"text\": \"Last answer\", \"goTo\": \"end\" }, { \"text\": \"One more\", \"goTo\": \"end\" }", "line 13, column", "has 4 choices, but there must be 1 to 3")]
    [InlineData(FirstChoice, "{ \"text\": \"First answer\", \"goTo\": \"end\" }", "line 19, column", "Nothing leads to the part 'first'")]
    public void AMistakeIsFoundWithItsPlace(string right, string wrong, string place, string expected)
    {
        Change(right, wrong);

        string mistake = Assert.Single(FindMistakes());

        Assert.StartsWith($"{FileName}, {place}", mistake, StringComparison.Ordinal);
        Assert.Contains(expected, mistake, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"sets\": [\"chose-the-first\"],", "\"sets\": [\"chose-the-first\"], \"choices\": [{ \"text\": \"Bye\", \"goTo\": \"end\" }],")]
    [InlineData("says\": \"You chose the first one.\" }],\n      \"goTo\": \"end\"", "says\": \"You chose the first one.\" }]")]
    [InlineData("\"sets\": [\"chose-the-first\"],", "\"sets\": [\"chose-the-first\"], \"ways\": [{ \"goTo\": \"end\" }],")]
    public void APartHasEitherChoicesOrAWay(string right, string wrong)
    {
        Change(right, wrong);

        Assert.Contains("needs exactly one of 'choices', 'goTo' and 'ways'", Assert.Single(FindMistakes()), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[]", "line 22, column", "has no way in 'ways'")]
    [InlineData("[{ \"needs\": [\"met-somebody\"], \"goTo\": \"met\" }]", "line 22, column 16", "The last way must have no 'needs'")]
    [InlineData("[{ \"goTo\": \"met\" }, { \"goTo\": \"end\" }]", "line 22, column 16", "This way has no 'needs' and no 'unless', so the ones below it")]
    [InlineData("[{ \"needs\": [\"met-nobody\"], \"goTo\": \"met\" }, { \"goTo\": \"end\" }]", "line 22, column 28", "Nothing ever sets the fact 'met-nobody'")]
    [InlineData("[{ \"needs\": [\"met-somebody\"], \"goTo\": \"mat\" }, { \"goTo\": \"end\" }]", "line 22, column 53", "This leads to the part 'mat'")]
    [InlineData("[{ \"needs\": [\"met-somebody\"], \"goTo\": \"first\" }, { \"goTo\": \"end\" }]", "line 19, column", "might never end")]
    public void AMistakeInTheWaysIsFoundWithItsPlace(string ways, string place, string expected)
    {
        ChangeWayOfFirstPart($"\"ways\": {ways}");

        string mistake = Assert.Single(FindMistakes());

        Assert.StartsWith($"{FileName}, {place}", mistake, StringComparison.Ordinal);
        Assert.Contains(expected, mistake, StringComparison.Ordinal);
    }

    [Fact]
    public void FactsCanDecideWhereAPartGoesOn()
    {
        ChangeWayOfFirstPart("\"ways\": [{ \"needs\": [\"met-somebody\"], \"goTo\": \"met\" }, { \"goTo\": \"end\" }]");

        Assert.Empty(FindMistakes());
    }

    /// <summary>A game with files of its own gets the same check, with the places in its own files.</summary>
    [Fact]
    public void ConversationsThatAGameMadeItselfAreCheckedToo()
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);
        ConversationFile right = data.Read(FileName, ConversationFile.Format);
        ConversationFile wrong = right with { Beginnings = [new ConversationWay { GoTo = "helo" }] };
        Dictionary<string, ConversationFile> conversations = new() { [FileName] = right };
        ConversationFile.ThrowIfWrong(data, conversations, TestConversations.Style, ["met-somebody"]);

        conversations[FileName] = wrong;
        ShvlchckException error = Assert.Throws<ShvlchckException>(
            () => ConversationFile.ThrowIfWrong(data, conversations, TestConversations.Style, ["met-somebody"]));

        Assert.Contains($"{FileName}, line 5, column 15", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThereIsAlwaysAnAnswerLeft()
    {
        Change(FirstChoice, FirstChoice.Replace("{ ", "{ \"needs\": [\"met-somebody\"], ", StringComparison.Ordinal));
        Change(LastChoice, LastChoice.Replace("{ ", "{ \"unless\": [\"met-somebody\"], ", StringComparison.Ordinal));

        Assert.Contains("Every choice of the part 'hello' asks for facts", Assert.Single(FindMistakes()), StringComparison.Ordinal);
    }

    /// <summary>The way out of the circle needs a fact, so a player without it would talk forever.</summary>
    [Fact]
    public void AConversationThatNeverEndsIsAMistake()
    {
        Change(LastChoice, LastChoice.Replace("{ ", "{ \"needs\": [\"met-somebody\"], ", StringComparison.Ordinal));
        Change("chose the first one.\" }],\n      \"goTo\": \"end\"", "chose the first one.\" }],\n      \"goTo\": \"hello\"");

        IReadOnlyList<string> mistakes = FindMistakes();

        Assert.Equal(2, mistakes.Count);
        Assert.Contains("From the part 'hello', the conversation might never end", mistakes[0], StringComparison.Ordinal);
        Assert.Contains("From the part 'first', the conversation might never end", mistakes[1], StringComparison.Ordinal);
    }

    [Fact]
    public void TheGameCanSetFactsToo()
    {
        Change("\"needs\": [\"met-somebody\"]", "\"needs\": [\"visited-moon\"]");

        Assert.Single(FindMistakes());
        Assert.Empty(FindMistakes("visited-moon"));
    }

    /// <summary>Several people can say the same, and a missing file has its own message.</summary>
    [Fact]
    public void EveryFileIsReadOnce()
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);

        IReadOnlyDictionary<string, ConversationFile> conversations =
            ConversationFile.LoadAll(data, [FileName, OtherFileName, OtherFileName], TestConversations.Style);

        Assert.Equal([FileName, OtherFileName], conversations.Keys);
        Assert.Equal("Hello.", conversations[OtherFileName].Parts["hello"].Lines[0].Says);
        ShvlchckException error = Assert.Throws<ShvlchckException>(
            () => ConversationFile.LoadAll(data, ["conversations/nobody.json"], TestConversations.Style));
        Assert.Contains("conversations/nobody.json", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheErrorListsAllMistakesUnderOneCode()
    {
        Change("\"goTo\": \"first\"", "\"goTo\": \"frist\"");
        Change("First answer", "First \u2026");
        using GameData data = GameData.OpenFolder(folder.FullPath);

        ShvlchckException error = Assert.Throws<ShvlchckException>(
            () => ConversationFile.LoadAll(data, [FileName, OtherFileName], TestConversations.Style));

        Assert.Equal("SHV11001", error.Code);
        Assert.Equal(2, error.Message.Split(Environment.NewLine).Length);
    }

    /// <summary>When a record of the file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((ConversationFile.Format.CreateSchema(), "schemas/conversation.schema.json"));
    }

    private void ChangeWayOfFirstPart(string way)
    {
        Change("You chose the first one.\" }],\n      \"goTo\": \"end\"", $"You chose the first one.\" }}],\n      {way}");
    }

    /// <summary>Replaces a text in the long conversation. It must be there exactly once. Lines end with \n, also in a CRLF checkout.</summary>
    private void Change(string oldText, string newText)
    {
        string path = folder.PathTo(FileName);
        string content = File.ReadAllText(path).ReplaceLineEndings("\n");
        Assert.Equal(2, content.Split(oldText).Length);
        File.WriteAllText(path, content.Replace(oldText, newText));
    }

    private IReadOnlyList<string> FindMistakes(params string[] otherFacts)
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);
        Dictionary<string, ConversationFile> conversations = new[] { FileName, OtherFileName }
            .ToDictionary(fileName => fileName, fileName => data.Read(fileName, ConversationFile.Format));
        return new ConversationCheck(data, TestConversations.Font, TestConversations.Style).FindMistakes(conversations, otherFacts);
    }
}
