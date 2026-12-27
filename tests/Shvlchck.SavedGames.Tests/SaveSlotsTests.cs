// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SavedGames.Tests;

public sealed class SaveSlotsTests
{
    private static readonly SavedPlace Place = new("Forest", "areas/forest.json", 1f, 2f, "Down");

    [Fact]
    public void ANewPlayerHasOnlyEmptySlots()
    {
        SaveSlots slots = Read(PlayerFiles.InMemory());

        Assert.Equal((3, null, 0, PlayerFileProblem.None), (slots.Count, slots.Newest, slots.FirstEmpty, slots.Problem));
        Assert.All(Enumerable.Range(0, 3), slot => Assert.Equal(SlotState.Empty, slots.GetState(slot)));
    }

    [Fact]
    public void TheSlotThatWasSavedLastIsTheNewestAlsoAfterARestart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        SaveSlots slots = Read(files);
        slots.Save(0, new GameMemory(), Place);
        slots.Save(2, new GameMemory(), Place);
        Assert.Equal((2, 1), (Read(files).Newest, Read(files).FirstEmpty));

        Read(files).Save(0, new GameMemory(), Place);

        Assert.Equal((0, 3), (Read(files).Newest, Read(files).GetGame(0)!.Number));
    }

    /// <summary>Another version of the game can have written the file, so it may be worth something.</summary>
    [Theory]
    [InlineData("{ damaged")]
    [InlineData("")]
    [InlineData("""{ "formatVersion": 2, "number": 1 }""")]
    [InlineData("""{ "formatVersion": 1, "number": 1 }""")]
    public void ADamagedFileIsKeptAndTheOtherSlotsStillWork(string content)
    {
        using TemporaryFolderOfPlayer folder = new();
        Read(folder.Files).Save(0, new GameMemory(), Place);
        folder.Write("saves/slot-2.json", content);

        SaveSlots slots = Read(folder.Files);

        Assert.Equal((SlotState.Used, SlotState.Unreadable, SlotState.Empty), (slots.GetState(0), slots.GetState(1), slots.GetState(2)));
        Assert.Equal((0, 2, PlayerFileProblem.Unreadable), (slots.Newest, slots.FirstEmpty, slots.Problem));
        Assert.Null(slots.GetGame(1));

        slots.Save(1, new GameMemory(), Place);

        Assert.Equal((1, PlayerFileProblem.None), (slots.Newest, slots.Problem));
        Assert.Equal(content, File.ReadAllText(folder.PathTo("saves/slot-2.json.unreadable")));
        Assert.Equal(SlotState.Used, Read(folder.Files).GetState(1));
    }

    /// <summary>A file in place of the folder makes writing impossible, as a full disk does.</summary>
    [Fact]
    public void ASaveThatCannotBeWrittenIsReportedUntilOneWorks()
    {
        using TemporaryFolderOfPlayer folder = new();
        folder.Write("saves", "in the way");
        SaveSlots slots = Read(folder.Files);

        slots.Save(0, new GameMemory(), Place);
        Assert.Equal((PlayerFileProblem.NotSaved, SlotState.Used), (slots.Problem, slots.GetState(0)));

        File.Delete(folder.PathTo("saves"));
        slots.Save(0, new GameMemory(), Place);
        Assert.Equal(PlayerFileProblem.None, slots.Problem);
        Assert.Equal(2, Read(folder.Files).GetGame(0)!.Number);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void ASlotThatIsNotThereIsReported(int slot)
    {
        SaveSlots slots = Read(PlayerFiles.InMemory());

        Assert.Contains("The slots are 0 to 2", Assert.Throws<ArgumentOutOfRangeException>(() => slots.GetGame(slot)).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => slots.GetState(slot));
        Assert.Throws<ArgumentOutOfRangeException>(() => slots.Save(slot, new GameMemory(), Place));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SaveSlots(PlayerFiles.InMemory(), count: 0));
    }

    private static SaveSlots Read(PlayerFiles files)
    {
        return new SaveSlots(files, count: 3, TextWriter.Null);
    }
}
