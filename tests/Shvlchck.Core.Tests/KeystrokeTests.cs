// 261228_code
// 261228_documentation
namespace Shvlchck.Core.Tests;

public sealed class KeystrokeTests
{
    [Fact]
    public void AShortcutIsKnownByItsLetterAndShift()
    {
        Keystroke undo = Keystroke.ForShortcut('z');

        Assert.True(undo.HasControl);
        Assert.True(undo.IsShortcut('z'));
        Assert.False(undo.IsShortcut('z', hasShift: true));
        Assert.False(undo.IsShortcut('y'));
        Assert.Equal("", undo.Text);
    }

    [Theory]
    [InlineData('Z')]
    [InlineData('ä')]
    [InlineData(' ')]
    public void OnlySmallLettersAndDigitsAreShortcuts(char letter)
    {
        Assert.Throws<ArgumentException>(() => Keystroke.ForShortcut(letter));
    }

    [Fact]
    public void AKeyIsFoundWhateverElseIsHeld()
    {
        Assert.True(Keystroke.ForKey(EditingKey.Left, hasShift: true, hasControl: true).Is(EditingKey.Left));
        Assert.False(Keystroke.ForText("Left").Is(EditingKey.Left));
    }

    [Theory]
    [InlineData("png")]
    [InlineData(".")]
    [InlineData(".tar.gz")]
    [InlineData("*.png")]
    public void AWrongEndingIsExplained(string ending)
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => new FileQuestion("open", FileQuestionKind.OpenFile) { Endings = [ending] });

        Assert.Contains("Write it like this: .png", error.Message);
    }

    [Fact]
    public void AQuestionNeedsANameWithoutSpaces()
    {
        Assert.Throws<ArgumentException>(() => new FileQuestion("open song", FileQuestionKind.OpenFile));
        Assert.Throws<ArgumentException>(() => new FileQuestion("", FileQuestionKind.OpenFile));
    }
}
