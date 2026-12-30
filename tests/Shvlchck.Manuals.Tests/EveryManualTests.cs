// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Manuals.Tests;

/// <summary>Reads all manuals of the repository as pages on a screen, also those of finished games, which have no such page.</summary>
public sealed class EveryManualTests
{
    private const float ViewHeight = 480f;
    private const float Step = 1f / 60f;

    private static readonly string Repository = SavedSchema.FindRepository();

    /// <summary>The text sizes that players can choose, for a page of 1000 by 480 units.</summary>
    private static readonly float[] LineHeights = [26f, 32.5f, 39f];

    public static TheoryData<string> Programs =>
    [
        .. new[] { "editors", "games", "games/prototypes" }
            .Where(group => Directory.Exists(Path.Combine(Repository, group)))
            .SelectMany(group => Directory.GetDirectories(Path.Combine(Repository, group)).Select(path => $"{group}/{Path.GetFileName(path)}"))
            .Where(program => Manual.Exists(Path.Combine(Repository, program, "docs", "man"))),
    ];

    [Theory]
    [MemberData(nameof(Programs))]
    public void NothingIsOutsideThePageAtAnySize(string program)
    {
        GameManual manual = Open(program);

        foreach (float lineHeight in LineHeights)
        {
            ManualReading reading = new(manual, ManualReadingTests.Texts, EvenLetters.CreateLook(manual, 1000f, ViewHeight, lineHeight));

            for (int page = -1; page < manual.Pages.Count; page++)
            {
                reading.Open(ManualGoal.ToPage(page, null));
                PageLayout layout = reading.Layout;
                Assert.All(
                    layout.Texts.Select(text => text.Area).Concat(layout.Boxes.Select(box => box.Area)).Concat(layout.Pictures.Select(picture => picture.Area)),
                    area => Assert.True(
                        area.Left >= -0.05f && area.Right <= 1000.05f && area.Top >= 0f && area.Bottom <= layout.Height + 0.05f,
                        $"{reading.Title} at {lineHeight}: {area}"));
                Assert.All(layout.Pictures, picture => Assert.True(picture.Area.Height <= ViewHeight + 0.05f));
                AssertThatNothingOverlaps(reading.Title, layout);
            }
        }
    }

    /// <summary>One key goes down through every page. No link may be left out, and the selected one always shows.</summary>
    [Theory]
    [MemberData(nameof(Programs))]
    public void TheKeyForDownReachesEveryLinkAndTheEnd(string program)
    {
        GameManual manual = Open(program);
        ManualReading reading = new(manual, ManualReadingTests.Texts, EvenLetters.CreateLook(manual, 1000f, ViewHeight, 39f));

        for (int page = -1; page < manual.Pages.Count; page++)
        {
            reading.Open(ManualGoal.ToPage(page, null));
            HashSet<int> reached = [reading.SelectedLink];
            bool hasMoved;

            do
            {
                hasMoved = reading.Step(new ReadingInput { IsDownDown = true }, Step).HasMoved;
                reading.Step(default, Step);
                reached.Add(reading.SelectedLink);

                if (reading.SelectedLink >= 0)
                {
                    PageLink link = reading.Layout.Links[reading.SelectedLink];
                    Assert.InRange(link.Top, reading.Scroll - 0.05f, link.Bottom);
                    Assert.InRange(link.Bottom, link.Top, reading.Scroll + ViewHeight + 0.05f);
                }
            }
            while (hasMoved);

            Assert.Equal(reading.LastScroll, reading.Scroll, 0.05f);
            Assert.All(Enumerable.Range(0, reading.Layout.Links.Length), link => Assert.True(reached.Contains(link), $"{reading.Title}: link {link}"));
        }
    }

    [Theory]
    [MemberData(nameof(Programs))]
    public void EveryLinkLeadsWhereItSaysWithKeysAndWithTheMouse(string program)
    {
        GameManual manual = Open(program);
        ManualReading reading = new(manual, ManualReadingTests.Texts, EvenLetters.CreateLook(manual, 1000f, ViewHeight, 26f));

        for (int page = -1; page < manual.Pages.Count; page++)
        {
            reading.Open(ManualGoal.ToPage(page, null));

            for (int link = 0; link < reading.Layout.Links.Length; link++)
            {
                PageLink wanted = reading.Layout.Links[link];

                foreach (bool withMouse in new[] { true, false })
                {
                    reading.ScrollTo(wanted.Top - 10f);
                    PageArea area = wanted.Areas[0];
                    Vector2 place = new(area.Left + (area.Width / 2f), area.Top + (area.Height / 2f) - reading.Scroll);
                    reading.Step(new ReadingInput { Pointer = place, HasPointerMoved = true, IsClicked = withMouse, IsSelectPressed = !withMouse }, Step);

                    Assert.Equal(wanted.Goal.Address, reading.AskedAddress);
                    Assert.Equal(wanted.Goal.Kind == GoalKind.Address ? page : wanted.Goal.Page, reading.Page);
                    AssertThatTheHeadingShows(reading, wanted.Goal);

                    reading.Step(new ReadingInput { IsBackPressed = true }, Step);
                    reading.Open(ManualGoal.ToPage(page, null));
                }
            }
        }
    }

    private static void AssertThatTheHeadingShows(ManualReading reading, in ManualGoal goal)
    {
        if (goal.HeadingName is string heading)
        {
            Assert.InRange(reading.Layout.HeadingTops[heading], reading.Scroll, reading.Scroll + ViewHeight);
        }
    }

    private static void AssertThatNothingOverlaps(string title, PageLayout layout)
    {
        PageText[] texts = [.. layout.Texts.OrderBy(text => text.Area.Top)];

        for (int first = 0; first < texts.Length; first++)
        {
            PageArea area = texts[first].Area;

            for (int second = first + 1; second < texts.Length && texts[second].Area.Top < area.Bottom - 0.05f; second++)
            {
                PageArea other = texts[second].Area;
                Assert.False(
                    other.Left < area.Right - 0.05f && other.Right > area.Left + 0.05f,
                    $"{title}: '{texts[first].Content}' and '{texts[second].Content}' are in the same place.");
            }
        }
    }

    private static GameManual Open(string program)
    {
        return GameManual.OpenAnyway(new FolderManual(Manual.Read(Path.Combine(Repository, program, "docs", "man")), Repository));
    }
}
