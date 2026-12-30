// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Panels.Tests;

/// <summary>The manual inside a program with controls, used with real keys and a real mouse.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ManualPanelTests : IDisposable
{
    private readonly TestTool tool;
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-manual-");
    private readonly List<string> openedAddresses = [];
    private ManualPanel? panel;
    private int leftCount;

    public ManualPanelTests()
    {
        string repository = SavedSchema.FindRepository();
        string pages = Path.Combine(repository, "tests/Shvlchck.Samples.Tests/Guide/manual-game-docs");
        string target = Path.Combine(folder.FullName, "docs", "man");
        Directory.CreateDirectory(Path.Combine(target, "img"));
        File.Copy(Path.Combine(repository, "games/prototypes/Starter/src/data/art/parts.png"), Path.Combine(target, "img", "parts.png"));

        foreach (string page in Directory.EnumerateFiles(pages))
        {
            File.Copy(page, Path.Combine(target, Path.GetFileName(page)));
        }

        tool = new TestTool(Describe, canDraw: true);
        GameManual manual = GameManual.OpenAnyway(FolderManual.Read(Path.Combine(folder.FullName, "src", "data")));
        panel = new ManualPanel(manual, tool.Graphics);
        tool.Play("wait 2 steps");
    }

    public void Dispose()
    {
        tool.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public void TheKeyboardAloneReadsTheManual()
    {
        Assert.Equal(("Manual", "Waiting"), (panel!.PageTitle, panel.SelectedLink));

        tool.PressKeys("down", "enter");
        Assert.Equal("Every kind of block", panel.PageTitle);
        tool.PressKeys("down", "enter");
        Assert.Equal("On a gamepad", panel.PageTitle);
        tool.PressKeys("left");
        Assert.Equal("Controls", panel.PageTitle);
        tool.PressKeys("right", "escape");
        Assert.Equal("Manual", panel.PageTitle);
        Assert.Equal(0, leftCount);

        tool.PressKeys("escape");
        Assert.Equal(1, leftCount);
    }

    [Fact]
    public void AWebPageIsOpenedOnlyAfterAQuestion()
    {
        panel!.Open("#tips");
        tool.PressKeys("down", "enter");
        Assert.Equal("https://example.com/tips", panel.AskedAddress);

        tool.PressKeys("enter");
        Assert.Null(panel.AskedAddress);
        Assert.Empty(openedAddresses);

        tool.PressKeys("enter", "up", "enter");
        Assert.Equal(["https://example.com/tips"], openedAddresses);
    }

    [Fact]
    public void TheMouseFollowsLinksAndUsesTheButtons()
    {
        ClickLink("Every kind of block");
        Assert.Equal("Every kind of block", panel!.PageTitle);
        tool.Click("Next >");
        Assert.Equal("Tips", panel.PageTitle);

        // The keys go through the page at once after a click.
        tool.PressKeys("left");
        Assert.Equal("Every kind of block", panel.PageTitle);
        tool.Click("All pages");
        Assert.Equal("Manual", panel.PageTitle);
        tool.Click("Back");
        Assert.Equal(1, leftCount);
    }

    /// <summary>A page that a program opened by its name, as F1 does, is left at once.</summary>
    [Fact]
    public void APageThatTheProgramOpenedLeadsBackToTheProgram()
    {
        panel!.Open("Keys.md");
        tool.PressKeys("escape");

        Assert.Equal(1, leftCount);
        Assert.Throws<ArgumentException>(() => panel.Open("#nothing"));
    }

    [Fact]
    public void KeysWheelAndBarScroll()
    {
        panel!.Open("#every-kind-of-block");
        tool.Play("wait 1 step");
        ManualReading reading = panel.Reading!;
        Assert.True(reading.LastScroll > 0f);

        tool.PressKeys("pageDown");
        Assert.True(reading.Scroll > 0f);
        ScreenArea page = tool.Get("manual page").Area;
        tool.MoveTo(page.Center);
        tool.Play("turn wheel up 50\nwait 2 steps");
        Assert.Equal(0f, reading.Scroll);

        Vector2 bar = new(page.Right + 6f, page.Top + 10f);
        tool.Drag(bar, bar with { Y = page.Bottom });
        Assert.Equal(reading.LastScroll, reading.Scroll, tolerance: 1f);
    }

    /// <summary>The page is laid out for the room and the letters that it has.</summary>
    [Fact]
    public void ALargerZoomKeepsEverythingInside()
    {
        panel!.Open("#every-kind-of-block");

        foreach (float zoom in new[] { 0.8f, 1f, 1.5f, 2f })
        {
            tool.Screen.Zoom = zoom;
            tool.Play("wait 2 steps");
            float width = tool.Get("manual page").Area.Width;
            Assert.All(panel.Reading!.Layout.Texts, text => Assert.InRange(text.Area.Right, 0f, width + 1f));
            Assert.All(panel.Reading!.Layout.Pictures, picture => Assert.InRange(picture.Area.Right, 0f, width + 1f));
        }
    }

    [Fact]
    public void AStillPageMakesNoGarbage()
    {
        panel!.Open("#every-kind-of-block");
        tool.Play("wait 60 steps");

        GarbageCheck.AssertMakesNone(() => tool.RunStillSteps(10));
        tool.CheckThatDrawingMakesNoGarbage();
    }

    [Fact]
    public void EveryKindOfBlockLooksRight()
    {
        panel!.Open("#every-kind-of-block");
        tool.PressKeys("down");
        SavedPicture.AssertLooksLike("Manual.png", SavedPicture.Draw(tool.TakeScreenshot));
        tool.Play("press key pageDown\nwait 60 steps");
        SavedPicture.AssertLooksLike("Manual-Scrolled.png", SavedPicture.Draw(tool.TakeScreenshot));
    }

    private void ClickLink(string words)
    {
        ScreenArea page = tool.Get("manual page").Area;
        tool.MoveTo(new Vector2(page.Left, page.Top) + panel!.FindLink(words));
        tool.Play("press press");
    }

    private void Describe(ToolScreen screen)
    {
        screen.BeginArea("manual", AreaSide.Rest);

        if (panel is not null)
        {
            ManualPanelResponse response = screen.Manual(panel);
            leftCount += response.IsLeaving ? 1 : 0;

            if (response.AddressToOpen is string address)
            {
                openedAddresses.Add(address);
            }
        }

        screen.EndArea();
    }
}
