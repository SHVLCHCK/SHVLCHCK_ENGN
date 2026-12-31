// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SavedGames.Tests;

public sealed class SingleSaveTests
{
    private static readonly SavedPlace Place = new("Forest", "areas/forest.json", 1f, 2f, "Down");

    [Fact]
    public void AGameGoesOnWhereItWasSaved()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        SingleSave saved = new(files, "Beginning");
        Assert.Null(saved.Place);

        saved.Memory.AddFact("met-the-baker");
        saved.Save(Place);
        SingleSave later = new(files, "Beginning");

        Assert.Equal(Place, later.Place);
        Assert.True(later.Memory.HasFact("met-the-baker"));
    }

    /// <summary>Something can happen before the hero has been anywhere.</summary>
    [Fact]
    public void AGameCanBeSavedWithoutAPlace()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        SingleSave saved = new(files, "Beginning");
        saved.Memory.AddFact("won");
        saved.Save();
        SingleSave later = new(files, "Beginning");

        Assert.Null(later.Place);
        Assert.True(later.Memory.HasFact("won"));
    }

    [Fact]
    public void StartingAgainForgetsEverythingForGood()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        SingleSave saved = new(files, "Beginning");
        saved.Memory.AddFact("won");
        saved.Save(Place);
        saved.StartAgain();

        Assert.All(new[] { saved, new SingleSave(files, "Beginning") }, one =>
        {
            Assert.Null(one.Place);
            Assert.False(one.Memory.HasFact("won"));
        });
    }

    [Fact]
    public void ADamagedFileBeginsANewGameAndSaysSo()
    {
        using TemporaryFolderOfPlayer folder = new();
        new SingleSave(folder.Files, "Beginning").Save(Place);
        folder.Write("saves/slot-1.json", "{ damaged");

        SingleSave saved = new(folder.Files, "Beginning", TextWriter.Null);

        Assert.Equal((null, PlayerFileProblem.Unreadable), (saved.Place, saved.Problem));
    }
}
