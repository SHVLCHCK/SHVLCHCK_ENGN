// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Menus;
using static Shvlchck.Conversations.Tests.TestConversations;

namespace Shvlchck.Conversations.Tests;

public sealed class ConversationBoxTests
{
    private const int StepsPerSecond = 60;
    private static readonly ConversationInput Nothing = default;
    private static readonly ConversationInput GoOn = new(IsGoOnPressed: true);
    private static readonly ConversationInput Up = new(IsGoOnPressed: false, IsUpPressed: true);
    private static readonly ConversationInput Down = new(IsGoOnPressed: false, IsDownPressed: true);

    private static readonly ConversationFile Question = Create(
        "question", ("question", Ask("So?", Answer("First", "first"), Answer("Second", "second"), Answer("Last", "end"))),
        ("first", Say("end", "You chose the first.")),
        ("second", Say("end", "You chose the second.")));

    [Fact]
    public void TheButtonShowsTheWholeLineThenTheNextOneAndThenEnds()
    {
        ConversationBox box = Open(Create("hello", ("hello", Say("end", "Good morning!", "Goodbye."))));
        box.Step(Nothing);
        Assert.False(box.IsWaitingForButton);

        box.Step(GoOn);
        Assert.Equal("Good morning!", box.Text.GetVisibleLine(0));
        Assert.True(box.IsWaitingForButton);

        box.Step(GoOn);
        Assert.Equal(string.Empty, box.Text.GetVisibleLine(0));
        box.Step(GoOn);
        Assert.Equal("Goodbye.", box.Text.GetVisibleLine(0));

        box.Step(GoOn);
        Assert.True(box.IsOver);
        box.Step(GoOn);
        Assert.False(box.IsWaitingForButton);
    }

    [Fact]
    public void NewWordsAreToldSoThatTheyCanBeHeard()
    {
        ConversationBox box = Open(Create("hello", ("hello", Say("end", "Good morning!"))));
        Wait(box, 0.2f);
        Assert.True(box.Text.LettersShown > 0);

        box.Step(GoOn);
        Assert.True(box.HasNewWords);

        box.Step(Nothing);
        Assert.False(box.HasNewWords);
    }

    [Fact]
    public void AGameCanFindOutHowManyLinesATextHasInTheBox()
    {
        string says = string.Join(' ', Enumerable.Repeat("honey", 60));
        ConversationBox box = Open(Create("hello", ("hello", Say("end", says))));

        IReadOnlyList<string> lines = Style.SplitIntoLines(TestConversations.Font, says);

        Assert.True(lines.Count > Style.VisibleLines);
        Assert.Equal(says, string.Join(' ', lines));
        box.Step(GoOn);
        Assert.Equal(lines[0], box.Text.GetVisibleLine(0));
    }

    [Fact]
    public void ChoicesShowOnlyAfterTheWholeText()
    {
        ConversationBox box = Open(Question);
        Assert.Empty(box.Choices);

        box.Step(GoOn);

        Assert.Equal(["First", "Second", "Last"], box.Choices.Select(choice => choice.Text));
        Assert.False(box.IsWaitingForButton);
    }

    [Fact]
    public void TheSelectionGoesAroundAndTheButtonChooses()
    {
        ConversationBox box = Open(Question);
        box.Step(GoOn);

        box.Step(Up);
        Assert.Equal(2, box.SelectedChoice);
        box.Step(Down);
        box.Step(Down);
        Assert.Equal(1, box.SelectedChoice);
        Wait(box, seconds: 1f);
        box.Step(GoOn);
        box.Step(GoOn);

        Assert.Equal("You chose the second.", box.Text.GetVisibleLine(0));
        Assert.Equal(0, box.SelectedChoice);
    }

    /// <summary>Somebody who presses the button again and again to read on must not choose the first answer without seeing it.</summary>
    [Fact]
    public void NobodyChoosesByAccident()
    {
        ConversationBox box = Open(Question);
        box.Step(GoOn);

        box.Step(GoOn);
        box.Step(GoOn);
        Assert.Equal(3, box.Choices.Count);

        Wait(box, Style.Typing.SecondsBeforeChoosing);
        box.Step(GoOn);
        Assert.Empty(box.Choices);
    }

    [Fact]
    public void ALongTextStopsWhenTheBoxIsFull()
    {
        string words = string.Join(' ', Enumerable.Range(1000, 100));
        ConversationBox box = Open(Create("long", ("long", Say("end", words))));
        List<string> read = [];

        for (int press = 0; press < 100 && !box.IsOver; press++)
        {
            Wait(box, seconds: 60f);
            Assert.True(box.IsWaitingForButton);
            read.AddRange(Enumerable.Range(0, Style.VisibleLines).Select(box.Text.GetVisibleLine).Where(line => !read.Contains(line)));
            box.Step(GoOn);
        }

        Assert.True(box.IsOver);
        Assert.True(read.Count > 2 * Style.VisibleLines);
        Assert.Equal(words, string.Join(' ', read));
    }

    [Fact]
    public void TheReportSaysWhatThePlayerSees()
    {
        ConversationBox box = Open(Question);
        box.Step(GoOn);
        box.Step(Down);
        GameState state = new();

        box.ReportState(state);

        string json = state.ToJson();
        Assert.Contains("So?", json, StringComparison.Ordinal);
        Assert.Contains("Second", json, StringComparison.Ordinal);
        Assert.Single(json.Split("\"isSelected\": true").Skip(1));
    }

    [Fact]
    public void AClickDoesWhatTheButtonDoes()
    {
        ConversationBox box = Open(Create("hello", ("hello", Say("end", "Good morning!", "Goodbye."))));

        box.Step(new ConversationInput(IsGoOnPressed: false) { IsClickPressed = true });

        Assert.Equal("Good morning!", box.Text.GetVisibleLine(0));
    }

    [Fact]
    public void TheMouseSelectsAChoiceAndAClickChoosesIt()
    {
        ConversationBox box = Open(Question);
        box.Step(GoOn);
        Wait(box, Style.Typing.SecondsBeforeChoosing);

        box.Step(Mouse(PlaceOfChoice(1), isClick: false));
        Assert.Equal(1, box.SelectedChoice);

        box.Step(Mouse(PlaceOfChoice(1), isClick: true));
        box.Step(GoOn);
        Assert.Equal("You chose the second.", box.Text.GetVisibleLine(0));
    }

    [Fact]
    public void AClickBesideTheChoicesChoosesNothingAndAMouseThatRestsSelectsNothing()
    {
        ConversationBox box = Open(Question);
        box.Step(GoOn);
        Wait(box, Style.Typing.SecondsBeforeChoosing);
        box.Step(Down);

        box.Step(new ConversationInput(IsGoOnPressed: false) { Pointer = PlaceOfChoice(2), ScreenSize = Screen });
        box.Step(Mouse(new Vector2(5f, 5f), isClick: true));

        Assert.Equal((1, 3), (box.SelectedChoice, box.Choices.Count));
    }

    [Fact]
    public void TheWordsAppearTogetherWithAVoice()
    {
        ConversationBox box = Open(Create("hello", ("hello", Say("end", "Good morning!", "Goodbye."))));

        Wait(box, seconds: 5f, charactersSpoken: "Good".Length);
        Assert.Equal("Good", box.Text.GetVisibleLine(0));
        Assert.False(box.IsWaitingForButton);

        box.Step(Nothing, "Good morning!".Length);
        Assert.True(box.HasNewWords);
        Assert.True(box.IsWaitingForButton);
    }

    /// <summary>The spaces where the lines were wrapped count for the voice, but show nowhere.</summary>
    [Fact]
    public void EveryWordOfALongLineAppearsWhenItIsSaid()
    {
        string words = string.Join(' ', Enumerable.Range(1000, 100));
        ConversationBox box = Open(Create("long", ("long", Say("end", words))));

        for (int end = 4; end <= words.Length; end += 5)
        {
            Wait(box, seconds: 0.2f, end);
            string shown = Enumerable.Range(0, Style.VisibleLines).Select(box.Text.GetVisibleLine).Last(line => line.Length > 0);
            Assert.EndsWith(words[(end - 4)..end], shown, StringComparison.Ordinal);
            Assert.Equal(end == words.Length, box.IsWaitingForButton);
        }
    }

    /// <summary>The game stops the voice then, which counts as if everything was said. The rest must not rush by.</summary>
    [Fact]
    public void AfterTheButtonTheRestOfALongLineWaitsForThePlayer()
    {
        string words = string.Join(' ', Enumerable.Range(1000, 100));
        ConversationBox box = Open(Create("long", ("long", Say("end", words))));
        Wait(box, seconds: 0.2f, charactersSpoken: 9);

        box.Step(GoOn, charactersSpoken: 9);
        Wait(box, seconds: 5f, words.Length);

        Assert.StartsWith("1000 1001", box.Text.GetVisibleLine(0), StringComparison.Ordinal);
        Assert.False(box.Text.IsComplete);
        Assert.True(box.IsWaitingForButton);
    }

    private static readonly ScreenSize Screen = new(1280, 720);

    private static Vector2 PlaceOfChoice(int index)
    {
        // The same places that the painter draws to, in a window of the size that the box was designed for.
        MenuBox row = ConversationLayout.FindChoiceRow(Style, count: 3, index);
        return row.Center;
    }

    private static ConversationInput Mouse(Vector2 place, bool isClick)
    {
        return new ConversationInput(IsGoOnPressed: false)
        {
            Pointer = place, ScreenSize = Screen, HasMouseMoved = true, IsClickPressed = isClick,
        };
    }

    private static ConversationBox Open(ConversationFile file)
    {
        return new ConversationBox(Begin(file), Style, Font, StepsPerSecond);
    }

    private static void Wait(ConversationBox box, float seconds, int? charactersSpoken = null)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            box.Step(Nothing, charactersSpoken);
        }
    }
}
