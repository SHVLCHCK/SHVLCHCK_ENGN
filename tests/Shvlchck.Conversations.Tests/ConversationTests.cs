// 261227_code
// 261227_documentation
using static Shvlchck.Conversations.Tests.TestConversations;

namespace Shvlchck.Conversations.Tests;

public sealed class ConversationTests
{
    [Fact]
    public void TheLinesFollowEachOtherFromPartToPartUntilTheEnd()
    {
        Conversation talk = Begin(Create("hello", ("hello", Say("more", "One.", "Two.")), ("more", Say("end", "Three."))));
        List<string> said = [];

        while (!talk.IsOver)
        {
            said.Add(talk.Line!.Says);
            talk.GoOn();
        }

        Assert.Equal(["One.", "Two.", "Three."], said);
        Assert.Null(talk.Line);
        talk.GoOn();
        Assert.True(talk.IsOver);
    }

    [Fact]
    public void ChoicesComeWithTheLastLineAndNeedAnAnswer()
    {
        ConversationPart question = Ask("Second?", Answer("Yes", "yes"), Answer("No", "end")) with
        {
            Lines = [new ConversationLine { Says = "First." }, new ConversationLine { Says = "Second?" }],
        };
        ConversationFile file = Create("question", ("question", question), ("yes", Say("end", "Good.")));
        Conversation talk = Begin(file);

        Assert.Empty(talk.Choices);
        talk.GoOn();
        Assert.Equal(["Yes", "No"], talk.Choices.Select(choice => choice.Text));
        talk.GoOn();
        Assert.Equal("Second?", talk.Line!.Says);

        talk.Choose(0);
        Assert.Equal("Good.", talk.Line!.Says);
        Assert.Empty(talk.Choices);

        Conversation other = Begin(file);
        other.GoOn();
        other.Choose(1);
        Assert.True(other.IsOver);
    }

    /// <summary>The first beginning whose facts are right counts, also when a later one would fit too.</summary>
    [Theory]
    [InlineData("Nothing known.")]
    [InlineData("Only a.", "a")]
    [InlineData("Both.", "a", "b")]
    [InlineData("Nothing known.", "b")]
    [InlineData("Nothing known.", "a", "b", "over")]
    public void TheFactsDecideWhereItBegins(string expected, params string[] facts)
    {
        ConversationFile file = Create(
            [
                new ConversationWay { Needs = ["a", "b"], Unless = ["over"], GoTo = "both" },
                new ConversationWay { Needs = ["a"], Unless = ["over", "b"], GoTo = "one" },
                new ConversationWay { GoTo = "none" },
            ],
            ("both", Say("end", "Both.")),
            ("one", Say("end", "Only a.")),
            ("none", Say("end", "Nothing known.")));

        Assert.Equal(expected, Begin(file, [.. facts]).Line!.Says);
    }

    [Fact]
    public void APartSetsItsFactsAsSoonAsItBegins()
    {
        HashSet<string> facts = [];
        ConversationFile file = Create(
            "hello",
            ("hello", Say("question", "Hello.") with { Sets = ["met"] }),
            ("question", Ask("So?", Answer("Only after meeting", "end", needs: ["met"]), Answer("Only before", "end", unless: ["met"]), Answer("Always", "end"))));

        Conversation talk = Begin(file, facts);
        Assert.Equal(["met"], facts);

        talk.GoOn();
        Assert.Equal(["Only after meeting", "Always"], talk.Choices.Select(choice => choice.Text));
    }

    [Theory]
    [InlineData("Nothing known.")]
    [InlineData("It knows.", "a")]
    public void TheFactsCanDecideWhereItGoesOn(string expected, params string[] facts)
    {
        ConversationPart start = new()
        {
            Lines = [new ConversationLine { Says = "Hello." }],
            Ways = [new ConversationWay { Needs = ["a"], GoTo = "knows" }, new ConversationWay { GoTo = "nothing" }],
        };
        Conversation talk = Begin(
            Create("start", ("start", start), ("knows", Say("end", "It knows.")), ("nothing", Say("end", "Nothing known."))), [.. facts]);

        talk.GoOn();

        Assert.Equal(expected, talk.Line!.Says);
    }

    /// <summary>A saved game keeps the place and the facts, and goes on as if nobody had stopped.</summary>
    [Fact]
    public void ItGoesOnFromEveryPlace()
    {
        ConversationFile file = Create(
            "hello",
            ("hello", Say("question", "One.", "Two.") with { Sets = ["met"] }),
            ("question", Ask("So?", Answer("Yes", "yes", needs: ["met"]), Answer("No", "end"))),
            ("yes", Say("end", "Good.")));
        HashSet<string> facts = [];
        Conversation talk = Begin(file, facts);

        while (!talk.IsOver)
        {
            HashSet<string> savedFacts = [.. facts];
            Conversation continued = new(file, savedFacts.Contains, fact => savedFacts.Add(fact), talk.Place!.Value);
            Assert.Equal((talk.Line, talk.Place), (continued.Line, continued.Place));
            Assert.Equal(talk.Choices, continued.Choices);
            GoOnOrChooseTheFirst(talk);
        }

        Assert.Null(talk.Place);
    }

    [Theory]
    [InlineData("nowhere", 0)]
    [InlineData("hello", 1)]
    [InlineData("hello", -1)]
    public void APlaceThatDoesNotExistIsRefused(string part, int line)
    {
        ConversationFile file = Create("hello", ("hello", Say("end", "One.")));

        Assert.Throws<ArgumentException>(() => new Conversation(file, _ => false, _ => { }, new ConversationPlace(part, line)));
    }

    /// <summary>The same line of the same part is a new one when an answer led back to it.</summary>
    [Fact]
    public void ALineThatIsSaidAgainCountsAgainAndItsAnswerIsKnown()
    {
        Conversation talk = Begin(Create("question", ("question", Ask("So?", Answer("Again", "question"), Answer("Bye", "end")))));
        Assert.Equal((1, null), (talk.LinesBegun, talk.Answer));

        talk.Choose(0);
        Assert.Equal((2, "Again"), (talk.LinesBegun, talk.Answer?.Text));

        talk.Choose(1);
        Assert.Equal((2, "Bye"), (talk.LinesBegun, talk.Answer?.Text));
    }

    private static void GoOnOrChooseTheFirst(Conversation talk)
    {
        if (talk.Choices.Count > 0)
        {
            talk.Choose(0);
        }
        else
        {
            talk.GoOn();
        }
    }
}
