// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Panels.Tests;

/// <summary>Typing, breaking, scrolling and pointing in a field of several lines.</summary>
public sealed class TextAreaTests : IDisposable
{
    private const int Lines = 4;

    private readonly TestTool tool;
    private string text = "";
    private string other = "";

    public TextAreaTests()
    {
        tool = new TestTool(screen =>
        {
            screen.TextArea("Details", ref text, "Say more, such as how the game looks and which keys it uses.", Lines, mostCharacters: 2000);
            screen.TextField("Other", ref other);
        });
    }

    public void Dispose()
    {
        tool.Dispose();
    }

    [Fact]
    public void EnterBeginsANewLineAndTabGoesOn()
    {
        tool.Click("Details");
        tool.Play("type \"one\"");
        tool.PressKeys("enter");
        tool.Play("type \"two\"");
        tool.PressKeys("tab");
        tool.Play("type \"three\"");

        Assert.Equal(("one\ntwo", "three"), (text, other));
    }

    [Fact]
    public void PastedLinesStayLines()
    {
        tool.Click("Details");
        tool.Play("paste \"one\\r\\ntwo\\n\\nthree\\tfour\"");

        Assert.Equal("one\ntwo\n\nthree four", text);
    }

    [Fact]
    public void ComingWithTheKeyboardDoesNotReplaceTheText()
    {
        text = "kept";
        tool.PressKeys("tab");
        tool.Play("type \"!\"");

        Assert.Equal("kept!", text);
    }

    [Fact]
    public void UpDownHomeAndEndGoByLines()
    {
        tool.Click("Details");
        tool.Play("paste \"first\\nsecond\\nthird\"");
        tool.PressKeys("up", "home");
        tool.Play("type \"2\"");
        tool.PressKeys("up", "end");
        tool.Play("type \"1\"");
        tool.PressKeys("down", "down", "end");
        tool.Play("type \"3\"");
        tool.PressKeys("home with control");
        tool.Play("type \"0\"");

        Assert.Equal("0first1\n2second\nthird3", text);
    }

    [Fact]
    public void ALongLineBreaksBetweenWords()
    {
        tool.Click("Details");
        tool.Play("paste \"" + string.Join(' ', Enumerable.Repeat("word", 100)) + "\"");
        tool.PressKeys("up", "home");
        tool.Play("type \"X\"");

        // The line that the cursor went up to begins with a whole word, and it is not the first one of the text.
        int place = text.IndexOf('X');
        Assert.InRange(place, 1, text.Length - 1);
        Assert.Equal(" Xword", text.Substring(place - 1, 6));
        Assert.DoesNotContain('\n', text);
    }

    [Fact]
    public void AWordThatIsWiderThanTheFieldBreaksToo()
    {
        tool.Click("Details");
        tool.Play("paste \"" + new string('m', 300) + "\"");
        tool.PressKeys("up", "home");
        tool.Play("type \"X\"");

        Assert.InRange(text.IndexOf('X'), 1, 299);
    }

    [Fact]
    public void AClickAndADragFindTheLine()
    {
        text = "aaaa\nbbbb\ncccc";
        tool.Play("wait 1 step");
        ScreenArea area = tool.Get("Details").Area;
        float lineHeight = (area.Height - tool.Screen.Style.Sizes.ControlPadding) / Lines;
        float secondLine = area.Top + (tool.Screen.Style.Sizes.ControlPadding / 2f) + (lineHeight * 1.5f);

        tool.MoveTo(new Vector2(area.Right - 20f, secondLine));
        tool.Play("press press\ntype \"!\"");
        Assert.Equal("aaaa\nbbbb!\ncccc", text);

        tool.Drag(new Vector2(area.Left + 2f, secondLine), new Vector2(area.Right - 20f, secondLine));
        tool.Play("type \"B\"");
        Assert.Equal("aaaa\nB\ncccc", text);
    }

    [Fact]
    public void TheWheelScrollsToTheLinesAbove()
    {
        text = string.Join('\n', Enumerable.Range(1, 30).Select(number => $"line {number}"));
        tool.Play("wait 1 step");
        ScreenArea area = tool.Get("Details").Area;
        Vector2 top = new(area.Right - 20f, area.Top + 10f);

        // Typing at the end scrolls down, and the wheel goes back up.
        tool.PressKeys("tab");
        tool.Play("type \"!\"");
        tool.MoveTo(top);
        tool.Play("press press\ntype \"?\"");
        Assert.Contains("line 27?\n", text);

        tool.Play("turn wheel up 20");
        tool.MoveTo(top);
        tool.Play("wait 40 steps\npress press\ntype \"*\"");
        Assert.StartsWith("line 1*\n", text);
    }

    [Fact]
    public void EscapeBringsBackTheTextFromBefore()
    {
        text = "before";
        tool.Click("Details");
        tool.Play("type \" and after\"");
        tool.PressKeys("escape");

        Assert.Equal("before", text);
    }

    [Fact]
    public void ALongTextStopsAtTheMostCharacters()
    {
        tool.Click("Details");
        tool.Play("paste \"" + new string('a', 2500) + "\"");

        Assert.Equal(2000, text.Length);
    }

    [Fact]
    public void AStillStepMakesNoGarbage()
    {
        text = string.Join('\n', Enumerable.Repeat("a line of text", 20));
        tool.Click("Details");
        tool.RunStillSteps(2);
        long before = GC.GetAllocatedBytesForCurrentThread();
        tool.RunStillSteps(100);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
