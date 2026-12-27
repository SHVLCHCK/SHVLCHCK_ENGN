// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Talking;
using static Shvlchck.DeepSett.Tests.Talking.TestConversations;

namespace Shvlchck.DeepSett.Tests.Talking;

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
}
