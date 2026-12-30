// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Manuals.Tests;

public sealed class ManualReadingTests
{
    internal static readonly ReadingTexts Texts = new("How to play", "Open this page in the browser?", "Open", "Stay here");

    private const float Step = 1f / 60f;

    private const string Readme = """
        # Game

        Read [about keys](#keys), [the mouse](More.md#mouse) or [the web](https://example.com/).

        ## Keys

        Press them.

        ## Tips

        Be quick.
        """;

    private const string More = "# More\n\nMuch more.\n\n### Mouse\n\nMove it.\n";

    [Fact]
    public void TheListOfPagesComesFirstWithItsFirstLineSelected()
    {
        ManualReading reading = Create();

        Assert.True(reading.IsInContents);
        Assert.Equal(["Game", "Keys", "Tips", "More"], FindLinkWords(reading));
        Assert.Equal(0, reading.SelectedLink);
    }

    [Fact]
    public void KeysOpenAPageAndGoBackToItsLine()
    {
        ManualReading reading = Create();

        Tap(reading, new ReadingInput { IsDownDown = true });
        ReadingResponse response = Tap(reading, new ReadingInput { IsSelectPressed = true });

        Assert.Equal((true, true, false, null), (response.HasMoved, response.HasChosen, response.IsLeaving, response.AddressToOpen));
        Assert.Equal("Keys", reading.Title);

        Assert.False(Tap(reading, new ReadingInput { IsBackPressed = true }).IsLeaving);
        Assert.True(reading.IsInContents);
        Assert.Equal(1, reading.SelectedLink);
        Assert.True(Tap(reading, new ReadingInput { IsBackPressed = true }).IsLeaving);
    }

    [Fact]
    public void LeftAndRightTurnPagesAndStopAtTheEnds()
    {
        ManualReading reading = Create();
        List<int> pages = [];

        for (int press = 0; press < 5; press++)
        {
            Tap(reading, new ReadingInput { IsNextPressed = true });
            pages.Add(reading.Page);
        }

        Assert.Equal([0, 1, 2, 3, 3], pages);
        Assert.False(reading.HasNext);
        Tap(reading, new ReadingInput { IsPreviousPressed = true });
        Assert.Equal(2, reading.Page);

        for (int press = 0; press < 4; press++)
        {
            Tap(reading, new ReadingInput { IsPreviousPressed = true });
        }

        Assert.True(reading.IsInContents);
        Assert.False(reading.HasPrevious);
    }

    [Fact]
    public void AFollowedLinkLeadsBackToItsPlace()
    {
        ManualReading reading = Create();
        reading.Open(ManualGoal.ToPage(0, null));

        Tap(reading, new ReadingInput { IsDownDown = true });
        Tap(reading, new ReadingInput { IsDownDown = true });
        Tap(reading, new ReadingInput { IsSelectPressed = true });
        Assert.Equal("More", reading.Title);

        Tap(reading, new ReadingInput { IsBackPressed = true });
        Assert.Equal((0, 1), (reading.Page, reading.SelectedLink));

        // Nobody came from the list of pages, so it is no step on the way out.
        Assert.True(Tap(reading, new ReadingInput { IsBackPressed = true }).IsLeaving);
    }

    [Fact]
    public void ALinkToTheWebAsksFirst()
    {
        ManualReading reading = Create();
        reading.Open(ManualGoal.ToPage(0, null));
        FollowTheWeb();

        Assert.Equal("https://example.com/", reading.AskedAddress);
        Assert.Contains(reading.Layout.Texts, text => text.Content == "https://example.com/");
        Assert.Equal("Stay here", FindLinkWords(reading)[reading.SelectedLink]);
        Assert.Null(Tap(reading, new ReadingInput { IsSelectPressed = true }).AddressToOpen);
        Assert.Equal((0, 2), (reading.Page, reading.SelectedLink));

        FollowTheWeb();
        Tap(reading, new ReadingInput { IsBackPressed = true });
        Assert.Null(reading.AskedAddress);

        FollowTheWeb();
        Tap(reading, new ReadingInput { IsUpDown = true });
        Assert.Equal("https://example.com/", Tap(reading, new ReadingInput { IsSelectPressed = true }).AddressToOpen);
        Assert.Equal((0, null), (reading.Page, reading.AskedAddress));

        void FollowTheWeb()
        {
            while (reading.SelectedLink != 2)
            {
                Tap(reading, new ReadingInput { IsDownDown = true });
            }

            Tap(reading, new ReadingInput { IsSelectPressed = true });
        }
    }

    [Fact]
    public void AHeldKeyGoesOnAfterAMoment()
    {
        ManualReading reading = CreateLong();
        ReadingInput down = new() { IsDownDown = true };

        reading.Step(down, Step);
        Assert.Equal(30f, reading.Scroll);

        for (int step = 0; step < 20; step++)
        {
            reading.Step(down, Step);
        }

        Assert.Equal(30f, reading.Scroll);

        for (int step = 0; step < 60; step++)
        {
            reading.Step(down, Step);
        }

        Assert.InRange(reading.Scroll, 300f, 400f);
        Assert.InRange(reading.ShownScroll, reading.Scroll - 60f, reading.Scroll);
    }

    [Fact]
    public void ScrollingStopsAtBothEnds()
    {
        ManualReading reading = CreateLong();

        Tap(reading, new ReadingInput { WheelTurn = 1f });
        Assert.Equal(0f, reading.Scroll);
        Tap(reading, new ReadingInput { WheelTurn = -1000f });
        Assert.Equal(reading.LastScroll, reading.Scroll);
        Assert.False(Tap(reading, new ReadingInput { WheelTurn = -1f }).HasMoved);
    }

    [Fact]
    public void AnotherTextSizeKeepsThePlace()
    {
        using ManualFolder folder = CreateLongFolder();
        GameManual manual = folder.Open();
        ManualReading reading = new(manual, Texts, EvenLetters.CreateLook(manual));
        reading.Open(ManualGoal.ToPage(0, null));
        reading.ScrollTo(reading.Layout.Height / 2f);

        reading.SetLook(EvenLetters.CreateLook(manual, lineHeight: 15f));

        Assert.Equal(0.5f, reading.Scroll / reading.Layout.Height, 0.01f);
    }

    [Fact]
    public void AScrollingPageMakesNoGarbage()
    {
        ManualReading reading = CreateLong();
        ReadingInput down = new() { IsDownDown = true, WheelTurn = -0.1f, Pointer = new Vector2(20f, 20f), HasPointerMoved = true };
        reading.Step(down, Step);
        reading.Step(default, Step);
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 200; step++)
        {
            reading.Step(down, Step);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Theory]
    [InlineData("keys", 1)]
    [InlineData("nothing-like-this", 0)]
    public void ATableOfTheProgramIsBelowItsHeadingOrOnTheFirstPage(string heading, int expectedPage)
    {
        ManualReading reading = Create();
        TableBlock table = new([ColumnAlignment.None], [[[]], [[new PlainText("Space", 0)]]], 0);
        reading.SetExtra(new ExtraTable(heading, "Yours", table));

        for (int page = 0; page < 3; page++)
        {
            reading.Open(ManualGoal.ToPage(page, null));
            int place = reading.Layout.Texts.ToList().FindIndex(text => text.Content == "Space");
            Assert.Equal(page == expectedPage ? 2 : -1, place);
        }
    }

    [Fact]
    public void TheMouseSelectsWhatItIsOnAndFollowsWithAClick()
    {
        ManualReading reading = Create();
        PageArea area = reading.Layout.Links[2].Areas[0];
        Vector2 place = new(area.Left + 1f, area.Top + 1f);

        reading.Step(new ReadingInput { Pointer = place, HasPointerMoved = true }, Step);
        Assert.Equal(2, reading.SelectedLink);

        // A click beside every link must not follow the selected one.
        Assert.False(reading.Step(new ReadingInput { Pointer = new Vector2(390f, 190f), IsClicked = true }, Step).HasChosen);
        Assert.True(reading.Step(new ReadingInput { Pointer = place, IsClicked = true }, Step).HasChosen);
        Assert.Equal("Tips", reading.Title);
    }

    private static ManualReading Create()
    {
        ManualFolder folder = new(Readme);
        folder.WritePage("More.md", More);

        using (folder)
        {
            GameManual manual = folder.Open();
            return new ManualReading(manual, Texts, EvenLetters.CreateLook(manual));
        }
    }

    private static ManualFolder CreateLongFolder()
    {
        return new ManualFolder("# Long\n\n" + string.Concat(Enumerable.Range(0, 200).Select(number => $"Line {number}.\n\n")));
    }

    private static ManualReading CreateLong()
    {
        using ManualFolder folder = CreateLongFolder();
        GameManual manual = folder.Open();
        ManualReading reading = new(manual, Texts, EvenLetters.CreateLook(manual));
        reading.Open(ManualGoal.ToPage(0, null));
        return reading;
    }

    /// <summary>Presses a key for one step and lets it go.</summary>
    private static ReadingResponse Tap(ManualReading reading, in ReadingInput input)
    {
        ReadingResponse response = reading.Step(input, Step);
        reading.Step(default, Step);
        return response;
    }

    private static string[] FindLinkWords(ManualReading reading)
    {
        return [.. Enumerable.Range(0, reading.Layout.Links.Length)
            .Select(link => string.Join(' ', reading.Layout.Texts.Where(text => text.Link == link).Select(text => text.Content)))];
    }
}
