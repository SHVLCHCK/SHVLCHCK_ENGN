// 261228_code
// 261228_documentation
namespace Shvlchck.Panels.Tests;

/// <summary>Typing, marking, copying and pasting in a field.</summary>
public sealed class FieldTests : IDisposable
{
    private readonly TestTool tool;
    private string text = "";
    private string other = "";
    private int buttonClicks;
    private int most = 1000;
    private bool wasUndoPressed;

    public FieldTests()
    {
        tool = new TestTool(screen =>
        {
            screen.TextField("Name", ref text, "Example", most);
            screen.TextField("Other", ref other);
            buttonClicks += screen.Button("Press") ? 1 : 0;
            wasUndoPressed |= screen.WasShortcutPressed('z');
        });
    }

    public void Dispose()
    {
        tool.Dispose();
    }

    [Fact]
    public void EveryLetterArrives()
    {
        tool.Click("Name");
        tool.Play("type \"Größe für Zoë, déjà vu, Łódź\"");

        Assert.Equal("Größe für Zoë, déjà vu, Łódź", text);
        Assert.Equal(Core.TypingMode.Text, tool.Screen.Typing);
    }

    [Fact]
    public void TypingGoesOnlyIntoTheFieldWithTheKeyboard()
    {
        tool.Play("type \"nobody\"");
        Assert.Equal(("", ""), (text, other));

        tool.Click("Name");
        tool.Play("type \"a b\"");
        tool.PressKeys("tab");
        tool.Play("type \"c\"");

        Assert.Equal(("a b", "c", 0), (text, other, buttonClicks));
    }

    [Fact]
    public void AClickPutsTheCursorBetweenTwoLetters()
    {
        text = "iiiiiiiiii";
        tool.Play("wait 1 step");

        // Beside the right end of the text, and then before its start.
        tool.Click("Name", x: 0.95f);
        tool.Play("type \"E\"");
        tool.Click("Name", x: 0.001f);
        tool.Play("type \"S\"");

        Assert.Equal("SiiiiiiiiiiE", text);
    }

    [Fact]
    public void KeysMoveMarkAndRemove()
    {
        tool.Click("Name");
        tool.Play("type \"one two three\"");
        tool.PressKeys("left with shift and control");
        tool.Play("type \"3\"");
        Assert.Equal("one two 3", text);

        tool.PressKeys("home", "delete", "right", "backspace", "end", "backspace with control");
        Assert.Equal("e two ", text);

        tool.PressKeys("a with control", "backspace");
        Assert.Equal("", text);
    }

    [Fact]
    public void MarkedTextIsCopiedCutAndPasted()
    {
        text = "Straße";
        tool.PressKeys("tab");
        tool.PressKeys("c with control");
        Assert.Equal(("Straße", "Straße"), (tool.CopiedText, text));

        tool.PressKeys("end", "left with shift", "x with control");
        Assert.Equal(("e", "Straß"), (tool.CopiedText, text));

        tool.Play("paste \"é\"");
        Assert.Equal("Straßé", text);
    }

    [Fact]
    public void PastedLinesBecomeOneLine()
    {
        tool.Click("Name");
        tool.Play("paste \"one\\r\\ntwo\\tthree\"");

        Assert.DoesNotContain('\n', text);
        Assert.DoesNotContain('\r', text);
        Assert.StartsWith("one", text);
        Assert.EndsWith("three", text);
    }

    [Fact]
    public void ADoubleClickMarksAWord()
    {
        text = "one twotwotwotwotwotwotwotwotwo";
        tool.Play("wait 1 step");
        tool.PointAt("Name", x: 0.6f);
        tool.Play("press press\npress press\ntype \"2\"");

        Assert.Equal("one 2", text);
    }

    [Fact]
    public void DraggingMarksText()
    {
        text = "abcdef";
        tool.Play("wait 1 step");
        Graphics.ScreenArea area = tool.Get("Name").Area;

        tool.Drag(new(area.Right - 5f, area.Center.Y), new(area.Left - 20f, area.Center.Y));
        tool.Play("type \"x\"");

        Assert.Equal("x", text);
    }

    [Fact]
    public void EscapeBringsBackTheTextFromBefore()
    {
        text = "before";
        tool.PressKeys("tab");
        tool.Play("type \"after\"");
        Assert.Equal("after", text);
        Assert.True(tool.Screen.IsChanging);

        tool.PressKeys("escape");
        Assert.Equal("before", text);
        Assert.False(tool.Screen.IsChanging);
    }

    [Fact]
    public void EnterEndsTheChange()
    {
        tool.Click("Name");
        tool.Play("type \"a\"");
        Assert.True(tool.Screen.IsChanging);

        tool.PressKeys("enter");
        Assert.False(tool.Screen.IsChanging);
        tool.PressKeys("escape");

        Assert.Equal("a", text);
    }

    /// <summary>While something was typed, Control and Z take that back. After that it belongs to the program again.</summary>
    [Fact]
    public void TheFieldHasAnUndoOfItsOwn()
    {
        tool.Click("Name");
        tool.Play("type \"one\"\npress key left\ntype \"two\"");
        Assert.Equal("ontwoe", text);

        tool.PressKeys("z with control");
        Assert.Equal("one", text);
        tool.PressKeys("y with control");
        Assert.Equal("ontwoe", text);
        Assert.False(wasUndoPressed);

        tool.PressKeys("enter", "z with control");
        Assert.True(wasUndoPressed);
        Assert.Equal("ontwoe", text);
    }

    [Fact]
    public void AFullFieldTakesNoMore()
    {
        most = 4;
        tool.Click("Name");
        tool.Play("type \"abc\"\ntype \"de\"\npaste \"xyz\"");

        Assert.Equal("abcd", text);
    }

    /// <summary>Such a sign is several characters for the program, but one for the player.</summary>
    [Fact]
    public void AnEmojiIsRemovedAsAWhole()
    {
        tool.Click("Name");
        tool.Play("type \"a👩‍🚀\"");
        tool.PressKeys("backspace");

        Assert.Equal("a", text);
    }

    [Fact]
    public void AProgramCanChangeTheTextMeanwhile()
    {
        tool.Click("Name");
        tool.Play("type \"long text\"");
        text = "x";
        tool.Play("wait 1 step\ntype \"y\"");

        Assert.Contains("y", text);
        Assert.Equal(2, text.Length);
    }

    [Fact]
    public void AClickBesideEverythingEndsTheTyping()
    {
        tool.Click("Name");
        tool.MoveTo(new(400f, 550f));
        tool.Play("press press\ntype \"lost\"");

        Assert.Equal("", text);
        Assert.Equal(Core.TypingMode.Controls, tool.Screen.Typing);
    }
}
