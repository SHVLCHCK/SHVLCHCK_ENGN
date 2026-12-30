// 261228_code
// 261228_documentation
namespace Shvlchck.Panels.Tests;

public sealed class ChangeHistoryTests
{
    private readonly ChangeHistory<string> history = new("a");

    [Fact]
    public void ChangesAreTakenBackAndDoneAgain()
    {
        history.Change("first", "b");
        history.Settle();
        history.Change("second", "c");

        Assert.Equal("second", history.UndoName);
        Assert.True(history.Undo());
        Assert.Equal(("b", "first", "second"), (history.Current, history.UndoName, history.RedoName));
        Assert.True(history.Undo());
        Assert.Equal("a", history.Current);
        Assert.False(history.Undo());
        Assert.True(history.Redo());
        Assert.True(history.Redo());
        Assert.Equal("c", history.Current);
        Assert.False(history.Redo());
    }

    [Fact]
    public void EverythingDuringOneDragCountsAsOneChange()
    {
        foreach (string value in new[] { "b", "c", "d" })
        {
            history.Change("Smoke", value);
        }

        history.Undo();

        Assert.Equal("a", history.Current);
        history.Redo();
        Assert.Equal("d", history.Current);
    }

    [Fact]
    public void ADragAfterAnotherOneCountsOnItsOwn()
    {
        history.Change("Smoke", "b");
        history.Settle();
        history.Change("Smoke", "c");

        history.Undo();

        Assert.Equal("b", history.Current);
    }

    [Fact]
    public void AnotherNameIsAnotherChange()
    {
        history.Change("Smoke", "b");
        history.Change("Sparks", "c");

        history.Undo();

        Assert.Equal("b", history.Current);
    }

    [Fact]
    public void ANewChangeForgetsWhatWasTakenBack()
    {
        history.Change("first", "b");
        history.Undo();
        history.Change("second", "c");

        Assert.False(history.CanRedo);
        Assert.Null(history.RedoName);
    }

    [Fact]
    public void NothingChangedIsNoChange()
    {
        history.Change("first", "a");

        Assert.False(history.CanUndo);
        Assert.False(history.HasUnsavedChanges);
    }

    [Fact]
    public void GoingBackToWhatWasSavedCountsAsSaved()
    {
        history.Change("first", "b");
        Assert.True(history.HasUnsavedChanges);
        history.MarkSaved();
        Assert.False(history.HasUnsavedChanges);

        history.Undo();
        Assert.True(history.HasUnsavedChanges);
        history.Redo();
        Assert.False(history.HasUnsavedChanges);
    }

    [Fact]
    public void AChangeAfterSavingCanBeUndoneOnItsOwn()
    {
        history.Change("Smoke", "b");
        history.MarkSaved();
        history.Change("Smoke", "c");

        history.Undo();

        Assert.Equal("b", history.Current);
    }

    [Fact]
    public void AnotherFileStartsAnew()
    {
        history.Change("first", "b");
        history.Restart("z");

        Assert.Equal("z", history.Current);
        Assert.False(history.CanUndo);
        Assert.False(history.HasUnsavedChanges);
    }

    [Fact]
    public void OnlyTheNewestChangesAreKept()
    {
        ChangeHistory<string> numbers = new("0", most: 3);

        for (int number = 1; number <= 10; number++)
        {
            numbers.Change("count", number.ToString(System.Globalization.CultureInfo.InvariantCulture));
            numbers.Settle();
        }

        while (numbers.Undo())
        {
        }

        Assert.Equal("7", numbers.Current);
    }
}
