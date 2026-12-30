// 261230_code
// 261229_documentation
using Shvlchck.Cli.Tests;

namespace Shvlchck.Engine.Tests;

public sealed class GameWindowTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void AGameIsSilentOnlyInTheBackgroundAndOnlyWhenThePlayerWantsIt(bool isWanted, bool hasFocus, bool isSilent)
    {
        GameWindow window = new(window: null, licenses: null) { IsSilentInBackground = isWanted };

        Assert.Equal(isSilent, window.IsSilentWhen(hasFocus));
    }

    [Fact]
    public void WithoutAWindowAFolderIsOnlyRemembered()
    {
        GameWindow window = new(window: null, licenses: null);
        string saves = folder.PathTo("saves");

        Assert.True(window.ShowFolder(saves));

        Assert.Equal([saves], window.UnopenedFolders);
        Assert.False(Directory.Exists(saves));
    }

    [Theory]
    [InlineData("Create a new game")]
    [InlineData(null)]
    public void WithoutAWindowTheTextOfTheTitleBarIsOnlyRemembered(string? text)
    {
        GameWindow window = new(window: null, licenses: null) { TitleBarText = "Before" };

        window.TitleBarText = text;

        Assert.Equal(text, window.TitleBarText);
    }

    [Fact]
    public void FilesInMemoryHaveNoFolderToShow()
    {
        GameWindow window = new(window: null, licenses: null);

        Assert.False(window.ShowFolder(Core.PlayerFiles.InMemory().Folder));
        Assert.Empty(window.UnopenedFolders);
    }

    [Fact]
    public void WithoutAWindowAWebPageIsOnlyRemembered()
    {
        GameWindow window = new(window: null, licenses: null);

        Assert.True(window.ShowWebPage("https://example.com/a#b"));

        Assert.Equal(["https://example.com/a#b"], window.UnopenedWebPages);
    }

    /// <summary>The system would start a program for some of these.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("file:///C:/Windows/notepad.exe")]
    [InlineData("mailto:somebody@example.com")]
    public void OnlyPagesOnTheWebAreShown(string address)
    {
        GameWindow window = new(window: null, licenses: null);

        Assert.Throws<ArgumentException>(() => window.ShowWebPage(address));
        Assert.Empty(window.UnopenedWebPages);
    }
}
