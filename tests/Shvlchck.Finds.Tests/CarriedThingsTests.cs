// 261230_code
// 261230_documentation
using Shvlchck.SavedGames;

namespace Shvlchck.Finds.Tests;

/// <summary>What somebody carries, and what comes through facts.</summary>
public sealed class CarriedThingsTests
{
    [Fact]
    public void AThingThatCanOnlyBeOneIsOneAfterASecondOne()
    {
        CarriedThings carried = TestFinds.CreateCarried();

        Assert.Equal(1, carried.Give("gate-key"));
        Assert.Equal(0, carried.Give("gate-key"));
        Assert.Equal(1, carried.Count("gate-key"));
    }

    [Fact]
    public void SeveralOfAThingAreCounted()
    {
        CarriedThings carried = TestFinds.CreateCarried();

        carried.Give("cake", 2);
        carried.Give("cake");

        Assert.Equal(3, carried.Count("cake"));
        Assert.True(carried.Has("cake"));
    }

    [Fact]
    public void TheFirstTimeSetsTheFactThatStaysAfterItIsGone()
    {
        CarriedThings carried = TestFinds.CreateCarried();

        carried.Give("small-key");
        Assert.True(carried.Take("small-key"));

        Assert.False(carried.Has("small-key"));
        Assert.True(carried.Memory.HasFact("found-small-key"));
    }

    [Fact]
    public void TakingMoreThanThereIsChangesNothing()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        carried.Give("cake");

        Assert.False(carried.Take("cake", 2));
        Assert.Equal(1, carried.Count("cake"));
    }

    [Fact]
    public void ListGivesWhatIsCarriedInTheOrderOfTheFile()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        carried.Give("cake", 2);
        carried.Give("gate-key");

        Assert.Equal(["gate-key", "cake"], carried.List().Select(thing => thing.Name));
        Assert.Equal(2, carried.List()[1].Count);
    }

    [Fact]
    public void AnUnknownThingIsAMistakeThatNamesTheKnownOnes()
    {
        CarriedThings carried = TestFinds.CreateCarried();

        ArgumentException mistake = Assert.Throws<ArgumentException>(() => carried.Give("spoon"));

        Assert.Contains("gate-key, small-key, cake", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AGiftComesOnceAlsoAfterLoading()
    {
        GameMemory memory = new();
        CarriedThings carried = TestFinds.CreateCarried(memory);
        memory.AddFact("was-kind");

        Assert.Equal([1], carried.FollowFacts().Select(change => change.Count));
        Assert.Empty(carried.FollowFacts());

        CarriedThings again = TestFinds.CreateCarried(memory);
        Assert.Empty(again.FollowFacts());
        Assert.Equal(1, again.Count("cake"));
    }

    [Fact]
    public void WhatIsTakenGoesOnceAndNeverLater()
    {
        GameMemory memory = new();
        CarriedThings carried = TestFinds.CreateCarried(memory);
        memory.AddFact("was-asked-for-cake");

        Assert.Empty(carried.FollowFacts());
        carried.Give("cake");

        Assert.Empty(carried.FollowFacts());
        Assert.Equal(1, carried.Count("cake"));
    }

    [Fact]
    public void WhatIsTakenIsInTheList()
    {
        GameMemory memory = new();
        CarriedThings carried = TestFinds.CreateCarried(memory);
        carried.Give("cake", 2);
        memory.AddFact("was-asked-for-cake");

        ThingChange change = Assert.Single(carried.FollowFacts());

        Assert.Equal(("cake", -1), (change.Name, change.Count));
        Assert.Equal(1, carried.Count("cake"));
    }

    [Fact]
    public void FollowingTheFactsMakesNoGarbageWhenNothingChanges()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        carried.FollowFacts();

        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 100; step++)
        {
            carried.FollowFacts();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
