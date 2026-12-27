// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Talking;

namespace Shvlchck.DeepSett.Tests.Talking;

/// <summary>Each mistake is found, with its place in the file and with what to do about it.</summary>
public sealed class ConversationCheckTests : IDisposable
{
    private const string FileName = "conversations/long.json";
    private const string FirstChoice = "{ \"text\": \"First answer\", \"goTo\": \"first\" }";
    private const string LastChoice = "{ \"text\": \"Last answer\", \"goTo\": \"end\" }";

    private readonly TemporaryDataFolder folder = new();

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
        folder.Change(FileName, right, wrong);

        ConversationMistake mistake = Assert.Single(FindMistakes());

        Assert.Equal(FileName, mistake.FileName);
        Assert.StartsWith(place, mistake.Message, StringComparison.Ordinal);
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"sets\": [\"chose-the-first\"],", "\"sets\": [\"chose-the-first\"], \"choices\": [{ \"text\": \"Bye\", \"goTo\": \"end\" }],")]
    [InlineData("says\": \"You chose the first one.\" }],\n      \"goTo\": \"end\"", "says\": \"You chose the first one.\" }]")]
    public void APartHasEitherChoicesOrAWay(string right, string wrong)
    {
        folder.Change(FileName, right, wrong);

        Assert.Contains("needs either 'choices' or 'goTo', and not both", Assert.Single(FindMistakes()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThereIsAlwaysAnAnswerLeft()
    {
        folder.Change(FileName, FirstChoice, FirstChoice.Replace("{ ", "{ \"needs\": [\"met-somebody\"], ", StringComparison.Ordinal));
        folder.Change(FileName, LastChoice, LastChoice.Replace("{ ", "{ \"unless\": [\"met-somebody\"], ", StringComparison.Ordinal));

        Assert.Contains("Every choice of the part 'hello' asks for facts", Assert.Single(FindMistakes()).Message, StringComparison.Ordinal);
    }

    /// <summary>The way out of the circle needs a fact, so a player without it would talk forever.</summary>
    [Fact]
    public void AConversationThatNeverEndsIsAMistake()
    {
        folder.Change(FileName, LastChoice, LastChoice.Replace("{ ", "{ \"needs\": [\"met-somebody\"], ", StringComparison.Ordinal));
        folder.Change(FileName, "chose the first one.\" }],\n      \"goTo\": \"end\"", "chose the first one.\" }],\n      \"goTo\": \"hello\"");

        IReadOnlyList<ConversationMistake> mistakes = FindMistakes();

        Assert.Equal(2, mistakes.Count);
        Assert.Contains("From the part 'hello', the conversation might never end", mistakes[0].Message, StringComparison.Ordinal);
        Assert.Contains("From the part 'first', the conversation might never end", mistakes[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGameCanSetFactsToo()
    {
        folder.Change(FileName, "\"needs\": [\"met-somebody\"]", "\"needs\": [\"visited-moon\"]");

        Assert.Single(FindMistakes());
        Assert.Empty(FindMistakes("visited-moon"));
    }

    private IReadOnlyList<ConversationMistake> FindMistakes(params string[] otherFacts)
    {
        TalkFile talk = folder.Data.Read(TalkFile.FileName, TalkFile.Format);
        return new ConversationCheck(folder.Data, TestConversations.Font, talk.Box).FindMistakes(talk.Conversations.Values, otherFacts);
    }
}
