// 261229_code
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

    [Fact]
    public void FilesInMemoryHaveNoFolderToShow()
    {
        GameWindow window = new(window: null, licenses: null);

        Assert.False(window.ShowFolder(Core.PlayerFiles.InMemory().Folder));
        Assert.Empty(window.UnopenedFolders);
    }
}
