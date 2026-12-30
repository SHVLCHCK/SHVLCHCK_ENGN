// 261230_code
// 261228_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels.Tests;

/// <summary>Every control, once with the mouse and once with the keyboard.</summary>
public sealed class ControlTests
{
    private static readonly string[] Fruits = ["Apple", "Banana", "Cherry"];

    [Fact]
    public void AButtonIsClickedOnceWhenTheMouseIsLetGoOnIt()
    {
        int clicks = 0;
        using TestTool tool = new(screen => clicks += screen.Button("Go") ? 1 : 0);

        tool.PointAt("Go");
        tool.Play("hold press for 30 steps");
        Assert.Equal(0, clicks);
        tool.Play("wait 5 steps");
        Assert.Equal(1, clicks);

        // Whoever changes their mind moves away before letting go.
        tool.Drag(tool.Get("Go").Area.Center, new Vector2(600f, 500f));
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void AButtonIsPressedWithEnterAndSpaceButNotByHoldingThem()
    {
        int clicks = 0;
        using TestTool tool = new(screen => clicks += screen.Button("Go") ? 1 : 0);

        tool.PressKeys("tab", "enter", "space");

        Assert.Equal(2, clicks);
    }

    [Fact]
    public void AToggleButtonAndACheckBoxStayOn()
    {
        bool isOn = false;
        bool isChecked = true;
        int changes = 0;
        using TestTool tool = new(screen =>
        {
            changes += screen.ToggleButton("Repeat", ref isOn) ? 1 : 0;
            changes += screen.CheckBox("Smoke", ref isChecked) ? 1 : 0;
        });

        tool.Click("Repeat");
        tool.Click("Smoke");
        Assert.Equal((true, false, 2), (isOn, isChecked, changes));

        tool.PressKeys("space", "tab", "space");
        Assert.Equal((false, true, 4), (isOn, isChecked, changes));
    }

    [Fact]
    public void ADisabledControlDoesNothingAndIsLeftOut()
    {
        int clicks = 0;
        using TestTool tool = new(screen =>
        {
            screen.Button("First");
            screen.BeginDisabled();
            clicks += screen.Button("Second") ? 1 : 0;
            screen.BeginDisabled(false);
            clicks += screen.Button("Inside") ? 1 : 0;
            screen.EndDisabled();
            screen.EndDisabled();
            screen.Button("Third");
        });

        tool.PressKeys("tab");
        Assert.Equal("First", tool.Keyboard);
        tool.PressKeys("tab");
        Assert.Equal("Third", tool.Keyboard);

        ScreenArea first = tool.Get("First").Area;
        ScreenArea third = tool.Get("Third").Area;
        tool.MoveTo((first.Center + third.Center) / 2f - new Vector2(0f, first.Height / 2f));
        tool.Play("press press");
        Assert.Equal(0, clicks);
        Assert.Null(tool.Screen.FindControl("Second"));
    }

    [Fact]
    public void TabsOpenWithAClickAndWithTheArrowKeys()
    {
        int open = 0;
        using TestTool tool = new(screen => screen.Tabs("pages", Fruits, ref open));

        ScreenArea area = tool.Get("pages").Area;
        tool.MoveTo(new Vector2(area.Left + 100f, area.Center.Y));
        tool.Play("press press");
        Assert.Equal(1, open);

        tool.PressKeys("right", "right");
        Assert.Equal(2, open);
        tool.PressKeys("left", "left", "left");
        Assert.Equal(0, open);
    }

    [Fact]
    public void ASliderFollowsTheMouse()
    {
        float value = 0f;
        int changes = 0;
        bool wasChanging = false;
        using TestTool tool = new(screen =>
        {
            changes += screen.Slider("Smoke", ref value, 0f, 2f) ? 1 : 0;
            wasChanging |= screen.IsChanging;
        });
        ScreenArea area = tool.Get("Smoke").Area;

        tool.Drag(new Vector2(area.Left, area.Center.Y), area.Center);
        Assert.Equal(1f, value, 0.011f);
        Assert.True(wasChanging);
        Assert.False(tool.Screen.IsChanging);

        // The mouse may leave the slider while it holds it.
        tool.Drag(area.Center, new Vector2(area.Right + 500f, area.Bottom + 100f));
        Assert.Equal(2f, value);
        Assert.True(changes > 2);
    }

    [Fact]
    public void ASliderFollowsTheKeys()
    {
        float value = 1f;
        using TestTool tool = new(screen => screen.Slider("Smoke", ref value, 0f, 2f, 0.1f));

        tool.PressKeys("tab", "right", "right", "right");
        Assert.Equal(1.3f, value);
        tool.PressKeys("left with shift");
        Assert.Equal(0.3f, value);
        tool.PressKeys("end");
        Assert.Equal(2f, value);
        tool.PressKeys("home");
        Assert.Equal(0f, value);
    }

    [Fact]
    public void TheNumberOfASliderIsTyped()
    {
        float value = 1f;
        using TestTool tool = new(screen => screen.Slider("Smoke", ref value, 0f, 2f));

        tool.PressKeys("tab", "tab");
        Assert.Equal("Smoke number", tool.Keyboard);
        tool.Play("type \"0,25\"");
        Assert.Equal(1f, value);
        tool.PressKeys("enter");
        Assert.Equal(0.25f, value);

        // Leaving the field counts like Enter. Too much is as much as possible.
        tool.Play("press key a with control\ntype \"99\"");
        tool.PressKeys("tab");
        tool.Play("wait 1 step");
        Assert.Equal(2f, value);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("NaN")]
    [InlineData("1e99")]
    public void WhatIsNoNumberChangesNothing(string typed)
    {
        float value = 1f;
        using TestTool tool = new(screen => screen.NumberField("Seconds", ref value, 0f, 2f));

        tool.Click("Seconds");
        tool.PressKeys("a with control", "delete");

        if (typed.Length > 0)
        {
            tool.Play($"type \"{typed}\"");
        }

        tool.PressKeys("enter");

        Assert.Equal(1f, value);
    }

    [Fact]
    public void ANumberFieldGoesUpAndDown()
    {
        float value = 1f;
        using TestTool tool = new(screen => screen.NumberField("Seconds", ref value, 0f, 2f, 0.1f));

        tool.PressKeys("tab", "up", "up", "down with shift");

        Assert.Equal(0.2f, value);
    }

    [Fact]
    public void ASliderForWholeNumbersHasNoOthers()
    {
        int value = 3;
        using TestTool tool = new(screen => screen.Slider("Sparks", ref value, 0, 1000));
        ScreenArea area = tool.Get("Sparks").Area;

        tool.PressKeys("tab", "right");
        Assert.Equal(4, value);
        tool.Drag(area.Center, new Vector2(area.Right, area.Center.Y));
        Assert.Equal(1000, value);
    }

    [Fact]
    public void AListIsUsedWithMouseWheelAndKeys()
    {
        string[] lines = [.. Enumerable.Range(0, 100).Select(number => $"Line {number.ToString(CultureInfo.InvariantCulture)}")];
        int chosen = 0;
        int entered = 0;
        using TestTool tool = new(screen =>
        {
            screen.List("lines", lines, ref chosen, 200f);
            entered += screen.WasListEntered ? 1 : 0;
        });

        // Each line is 26 pixels high, and a notch of the wheel scrolls 60.
        ScreenArea area = tool.Get("lines").Area;
        tool.MoveTo(new Vector2(area.Left + 20f, area.Top + 5f));
        tool.Play("turn wheel down 3\npress press");
        Assert.Equal(7, chosen);

        tool.PressKeys("down", "down", "up", "pageDown");
        Assert.Equal(15, chosen);
        tool.PressKeys("end");
        Assert.Equal(99, chosen);

        // The chosen line was scrolled into sight, so the last line is at the bottom now.
        tool.MoveTo(new Vector2(area.Left + 20f, area.Bottom - 40f));
        tool.Play("wait 30 steps\npress press\npress press");
        Assert.Equal(98, chosen);
        Assert.Equal(1, entered);
        tool.PressKeys("enter");
        Assert.Equal(2, entered);
    }

    [Fact]
    public void TheBarOfAListIsDragged()
    {
        string[] lines = [.. Enumerable.Range(0, 100).Select(number => $"Line {number.ToString(CultureInfo.InvariantCulture)}")];
        int chosen = -1;
        using TestTool tool = new(screen => screen.List("lines", lines, ref chosen, 200f));
        ScreenArea area = tool.Get("lines").Area;

        tool.Drag(new Vector2(area.Right + 6f, area.Top + 3f), new Vector2(area.Right + 6f, area.Bottom + 50f));
        tool.MoveTo(new Vector2(area.Left + 20f, area.Bottom - 5f));
        tool.Play("press press");

        Assert.Equal(99, chosen);
    }

    [Fact]
    public void AnEmptyListIsNoProblem()
    {
        int chosen = -1;
        using TestTool tool = new(screen =>
        {
            screen.List("lines", [], ref chosen, 100f);
            screen.Choice("Style", [], ref chosen);
        });

        tool.Click("lines");
        tool.PressKeys("down", "end", "enter");
        tool.Click("Style");

        Assert.Equal(-1, chosen);
        Assert.False(tool.Screen.HasPopup);
    }

    [Fact]
    public void AChoiceIsMadeWithTheMouse()
    {
        int chosen = 0;
        int behind = 0;
        using TestTool tool = new(screen =>
        {
            screen.Choice("Fruit", Fruits, ref chosen);
            behind += screen.Button("Behind the list") ? 1 : 0;
        });

        tool.Click("Fruit");
        Assert.True(tool.Screen.HasPopup);
        ScreenArea options = tool.Get("options").Area;
        tool.MoveTo(new Vector2(options.Center.X, options.Top + (options.Height * 5f / 6f)));
        tool.Play("press press\nwait 1 step");
        Assert.Equal(2, chosen);
        Assert.False(tool.Screen.HasPopup);

        // A click beside the list closes it and does nothing else.
        tool.Click("Fruit");
        tool.Click("Behind the list", x: 0.05f);
        Assert.False(tool.Screen.HasPopup);
        Assert.Equal((2, 0), (chosen, behind));
    }

    [Fact]
    public void AChoiceIsMadeWithTheKeyboard()
    {
        int chosen = 0;
        using TestTool tool = new(screen => screen.Choice("Fruit", Fruits, ref chosen));

        tool.PressKeys("tab", "enter", "down", "down");
        Assert.Equal(0, chosen);
        tool.PressKeys("enter");
        Assert.Equal(2, chosen);
        Assert.Equal("Fruit", tool.Keyboard);

        tool.PressKeys("enter", "up", "escape");
        Assert.Equal(2, chosen);
        Assert.False(tool.Screen.HasPopup);
    }

    [Fact]
    public void AColorIsChosenInTheSquare()
    {
        Color color = new(1f, 0f, 0f);
        using TestTool tool = new(screen => screen.ColorField("Main", ref color));

        tool.Click("Main");
        tool.Click("square", x: 0f, y: 0f);
        AssertClose(new Color(1f, 1f, 1f), color);
        tool.Drag(tool.Get("square").Area.Center, tool.Get("square").Area.Center + new Vector2(2000f, 2000f));
        AssertClose(new Color(0f, 0f, 0f), color);

        // Black has no hue of its own, but the box remembers it.
        tool.Click("square", x: 0.999f, y: 0f);
        AssertClose(new Color(1f, 0f, 0f), color);
        tool.Click("hue", x: 1f / 3f);
        AssertClose(new Color(0f, 1f, 0f), color);
    }

    [Fact]
    public void AColorIsTyped()
    {
        Color color = new(1f, 0f, 0f, 1f);
        using TestTool tool = new(screen => screen.ColorField("Fog", ref color, hasAlpha: true));

        tool.Click("Fog");
        tool.Click("Value");
        tool.Play("press key a with control\npaste \"#0080ff80\"\npress key enter\nwait 1 step");
        AssertClose(new Color(0f, 0.5f, 1f, 0.5f), color);

        tool.Play("press key a with control\ntype \"nonsense\"\npress key enter\nwait 1 step");
        AssertClose(new Color(0f, 0.5f, 1f, 0.5f), color);
        tool.PressKeys("escape");
        Assert.False(tool.Screen.HasPopup);
    }

    [Fact]
    public void AColorIsChosenWithTheKeyboard()
    {
        Color color = new(1f, 0f, 0f);
        using TestTool tool = new(screen => screen.ColorField("Main", ref color));

        tool.PressKeys("tab", "enter");
        Assert.Equal("square", tool.Keyboard);
        tool.PressKeys("left with shift", "down with shift");
        AssertClose(new Color(0.9f, 0.09f, 0.09f), color);
        tool.PressKeys("tab", "tab");
        Assert.Equal("Strength", tool.Keyboard);
        tool.PressKeys("home");
        AssertClose(new Color(0.9f, 0.9f, 0.9f), color);
    }

    [Fact]
    public void AQuestionWaitsForItsAnswer()
    {
        bool isAsking = false;
        int? answer = null;
        int behind = 0;
        using TestTool tool = new(screen =>
        {
            isAsking |= screen.Button("Ask");
            behind += screen.Button("Behind") ? 1 : 0;

            if (isAsking && screen.Question("save", "Save?", "It is gone otherwise.", ["Save", "Don't save", "Cancel"]) is int given)
            {
                answer = given;
                isAsking = false;
            }
        });

        tool.Click("Ask");
        Assert.True(tool.Screen.HasPopup);
        tool.Click("Behind");
        Assert.Equal((0, null), (behind, answer));

        tool.Click("Don't save");
        tool.Play("wait 1 step");
        Assert.Equal(1, answer);
        Assert.False(tool.Screen.HasPopup);

        // With the keyboard, the usual answer has it first, and Escape is the last answer.
        tool.PressKeys("tab");
        tool.Screen.GiveKeyboardTo("Ask");
        tool.PressKeys("enter", "enter");
        Assert.Equal(0, answer);
        Assert.Equal("Ask", tool.Keyboard);
        tool.PressKeys("enter", "right", "enter");
        Assert.Equal(1, answer);
        tool.PressKeys("enter", "escape");
        Assert.Equal(2, answer);
    }

    [Fact]
    public void AHintAppearsAfterAMoment()
    {
        using TestTool tool = new(
            screen =>
            {
                screen.Button("Go");
                screen.Hint("What it does");
            },
            canDraw: false);

        tool.PointAt("Go");
        int before = tool.Screen.PaintedCount;
        tool.Play("wait 10 steps");
        Assert.Equal(before, tool.Screen.PaintedCount);
        tool.Play("wait 30 steps");
        Assert.True(tool.Screen.PaintedCount > before);

        tool.MoveTo(new Vector2(500f, 500f));
        Assert.True(tool.Screen.PaintedCount <= before);
    }

    [Fact]
    public void AControlThatCannotBeUsedStillShowsItsHint()
    {
        bool isDisabled = false;
        using TestTool tool = new(
            screen =>
            {
                screen.BeginDisabled(isDisabled);
                screen.Button("Go");
                screen.Hint("Why it is pale");
                screen.EndDisabled();
            },
            canDraw: false);

        ScreenArea area = tool.Get("Go").Area;
        isDisabled = true;
        tool.MoveTo(area.Center);
        int before = tool.Screen.PaintedCount;
        tool.Play("wait 40 steps");

        Assert.True(tool.Screen.PaintedCount > before);
    }

    [Fact]
    public void AnInfoButtonIsPressedLikeAnyButton()
    {
        int presses = 0;
        using TestTool tool = new(screen => presses += screen.InfoButton("About") ? 1 : 0);

        tool.Click("About");

        Assert.Equal(1, presses);
        Assert.Equal(tool.Get("About").Area.Width, tool.Get("About").Area.Height);
    }

    [Fact]
    public void AnIndentedControlStandsFurtherRightAndTheNextOneDoesNot()
    {
        using TestTool tool = new(
            screen =>
            {
                screen.Button("First");
                screen.Indent(100f);
                screen.Button("Second");
                screen.Button("Third");
            },
            canDraw: false);

        float left = tool.Get("First").Area.Left;

        Assert.True(tool.Get("Second").Area.Left > left);
        Assert.Equal(left, tool.Get("Third").Area.Left);
    }

    [Fact]
    public void ANameWidthOfItsOwnCountsForOneControl()
    {
        string first = "";
        string second = "";
        using TestTool tool = new(
            screen =>
            {
                screen.SetNextNameWidth(60f);
                screen.TextField("Title", ref first);
                screen.TextField("Subtitle", ref second);
            },
            canDraw: false);

        Assert.True(tool.Get("Title").Area.Left < tool.Get("Subtitle").Area.Left);
        Assert.Equal(tool.Get("Title").Area.Right, tool.Get("Subtitle").Area.Right);
    }

    [Fact]
    public void ASearchFieldIsEmptiedWithItsCross()
    {
        string searched = "";
        int changes = 0;
        using TestTool tool = new(screen => changes += screen.SearchField("search", ref searched, "Search") ? 1 : 0);

        tool.Click("search");
        tool.Play("type \"ß\"");
        Assert.Equal(("ß", 1), (searched, changes));

        ScreenArea area = tool.Get("search").Area;
        tool.MoveTo(new Vector2(area.Right - 10f, area.Center.Y));
        tool.Play("press press");
        Assert.Equal(("", 2), (searched, changes));
        tool.Play("type \"x\"");
        Assert.Equal("x", searched);
    }

    [Fact]
    public void AnOwnControlIsUsedLikeAButton()
    {
        int clicks = 0;
        int doubleClicks = 0;
        using TestTool tool = new(screen =>
        {
            OwnControl card = screen.AddOwnControl("card", 100f, 80f);
            screen.PaintBox(card.Area, new Color(1f, 1f, 1f));
            clicks += card.WasClicked ? 1 : 0;
            doubleClicks += card.WasDoubleClicked ? 1 : 0;
        });

        Assert.Equal(new Vector2(100f, 80f), new Vector2(tool.Get("card").Area.Width, tool.Get("card").Area.Height));
        tool.Click("card");
        tool.Click("card");
        Assert.Equal((2, 1), (clicks, doubleClicks));
        tool.PressKeys("enter");
        Assert.Equal(3, clicks);
    }

    private static void AssertClose(Color expected, Color actual)
    {
        const float Tolerance = 0.012f;
        Assert.Equal(expected.Red, actual.Red, Tolerance);
        Assert.Equal(expected.Green, actual.Green, Tolerance);
        Assert.Equal(expected.Blue, actual.Blue, Tolerance);
        Assert.Equal(expected.Alpha, actual.Alpha, Tolerance);
    }
}
