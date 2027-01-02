// 270102_code
// 270102_documentation
namespace Shvlchck.Core.Tests;

/// <summary>Typing into a text. The editors try all keys in their own tests, in fields with letters.</summary>
public sealed class TextEditorTests
{
    private readonly TextEditor editor = new() { MostCharacters = 12 };

    [Fact]
    public void ATextIsTypedAndCorrected()
    {
        Type("Woolves");
        Press(EditingKey.Left, EditingKey.Left, EditingKey.Left, EditingKey.Left, EditingKey.Backspace, EditingKey.End);
        Type(" 2");

        Assert.Equal(("Wolves 2", 8), (editor.Text, editor.Cursor));
    }

    [Fact]
    public void WhatIsMarkedIsReplaced()
    {
        editor.Start("New deck");
        editor.MarkAll();
        Type("Bats");

        Assert.Equal(("Bats", false), (editor.Text, editor.HasMarked));
    }

    [Fact]
    public void ALongTextIsCutAndLineBreaksBecomeSpaces()
    {
        Assert.True(editor.Take(Keystroke.ForPaste("one\ntwo three four"), out _));
        Assert.Equal("one two thre", editor.Text);
    }

    /// <summary>Letters that are typed one after another are taken back together, as in every other program.</summary>
    [Fact]
    public void TypingCanBeUndone()
    {
        editor.Start("Old");
        Type("er");
        Assert.True(editor.Take(Keystroke.ForShortcut('z'), out _));
        Assert.Equal(("Old", false, true), (editor.Text, editor.CanUndo, editor.CanRedo));
        Assert.True(editor.Take(Keystroke.ForShortcut('y'), out _));
        Assert.Equal("Older", editor.Text);
    }

    /// <summary>The emoji is two characters for the computer. A place behind the end counts as the end.</summary>
    [Theory]
    [InlineData("", 0, 0)]
    [InlineData("", 3, 0)]
    [InlineData("ab", 0, 0)]
    [InlineData("ab", 2, 1)]
    [InlineData("ab", 9, 1)]
    [InlineData("a\U0001F43A", 3, 1)]
    [InlineData("a\U0001F43A", 9, 1)]
    public void TheStartOfACharacterIsFound(string text, int place, int expected)
    {
        Assert.Equal(expected, TextEditor.FindPrevious(text, place));
    }

    [Fact]
    public void CopiedTextGoesToTheGame()
    {
        editor.Start("Wolves");
        editor.MarkAll();
        Assert.True(editor.Take(Keystroke.ForShortcut('c'), out string? copied));
        Assert.Equal("Wolves", copied);
    }

    private void Type(string text)
    {
        foreach (char letter in text)
        {
            Assert.True(editor.Take(Keystroke.ForText(letter.ToString()), out _));
        }
    }

    private void Press(params EditingKey[] keys)
    {
        Array.ForEach(keys, key => editor.Take(Keystroke.ForKey(key), out _));
    }
}
