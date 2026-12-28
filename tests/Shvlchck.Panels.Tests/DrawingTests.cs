// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Panels.Tests;

/// <summary>What the controls cost, and that they can be drawn.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class DrawingTests
{
    private static readonly string[] Options = ["One", "Two", "Three"];

    private bool isOn = true;
    private string text = "Größe";
    private float number = 1f;
    private int chosen = 1;
    private Color color = new(1f, 0.5f, 0f);

    /// <summary>Editors run for hours, so a screen that nobody touches must not make the runtime clean up.</summary>
    [Fact]
    public void AScreenThatNobodyTouchesMakesNoGarbage()
    {
        using TestTool tool = new(DescribeEverything);
        tool.Play("wait 60 steps");

        GarbageCheck.AssertMakesNone(() => tool.RunStillSteps(60));
    }

    [Fact]
    public void AFieldWithABlinkingCursorMakesNoGarbage()
    {
        using TestTool tool = new(DescribeEverything);
        tool.Click("Name");

        GarbageCheck.AssertMakesNone(() => tool.RunStillSteps(60));
    }

    [Fact]
    public void DrawingMakesNoGarbage()
    {
        SavedPicture.Draw(() =>
        {
            using TestTool tool = new(DescribeEverything, canDraw: true);
            tool.CheckThatDrawingMakesNoGarbage();
            return tool.TakeScreenshot();
        });
    }

    /// <summary>The three sizes that Windows offers most often.</summary>
    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    [InlineData(200)]
    public void TheControlsLookAsTheyWereChecked(int percent)
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using TestTool tool = new(DescribeEverything, 7 * percent, 5 * percent, percent / 100f, canDraw: true);
            tool.PressKeys("tab", "tab");
            return tool.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike($"controls-{percent}.png", picture);
    }

    [Fact]
    public void EverythingThatOpensLooksAsItWasChecked()
    {
        int step = 0;
        Image picture = SavedPicture.Draw(() =>
        {
            using TestTool tool = new(
                screen =>
                {
                    step++;
                    DescribeEverything(screen);
                    screen.Question("save", "Save the changes?", "They are gone otherwise.", ["Save", "Don't save", "Cancel"]);
                },
                700,
                500,
                canDraw: true);
            tool.Play("wait 2 steps");
            return tool.TakeScreenshot();
        });

        Assert.True(step > 0);
        SavedPicture.AssertLooksLike("question.png", picture);
    }

    [Fact]
    public void TheFrameAroundTabsEndsWithTheLastTab()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using TestTool tool = new(screen => screen.Tabs("tabs", Options, ref chosen), canDraw: true);
            tool.Play("press key tab\nwait 1 step");
            return tool.TakeScreenshot();
        });

        int[] columns =
        [
            .. from x in Enumerable.Range(0, picture.Width)
               from y in Enumerable.Range(0, picture.Height)
               where picture.GetPixel(x, y) is { Red: < 0.02f, Blue: > 0.98f }
               select x,
        ];
        Assert.NotEmpty(columns);
        Assert.InRange(columns.Max(), 100, 250);
    }

    private void DescribeEverything(ToolScreen screen)
    {
        screen.BeginArea("left", AreaSide.Left, 300f);
        screen.Heading("Heading");
        screen.Text("A text that is so long that it needs more than one line in this narrow area.");
        screen.Button("Größe##1");
        screen.ToggleButton("Toggle", ref isOn);
        screen.Hint("A hint");
        screen.CheckBox("Check", ref isOn);
        screen.Tabs("tabs", Options, ref chosen);
        screen.EndArea();
        screen.BeginArea("rest", AreaSide.Rest);
        screen.TextField("Name", ref text);
        screen.SearchField("search", ref text, "Search");
        screen.Slider("Slider", ref number, 0f, 2f);
        screen.NumberField("Number", ref number, 0f, 2f);
        screen.Choice("Choice", Options, ref chosen);
        screen.ColorField("Color", ref color);
        screen.List("list", Options, ref chosen, 60f);
        screen.EndArea();
    }
}
