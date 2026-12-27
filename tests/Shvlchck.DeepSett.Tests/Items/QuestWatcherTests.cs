// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Items;
using Shvlchck.Games.DeepSett.Saving;

namespace Shvlchck.DeepSett.Tests.Items;

public sealed class QuestWatcherTests
{
    private static readonly QuestsFile Quests = new() { Main = CreateQuest("first", "second"), Side = CreateQuest("side") };

    private readonly QuestWatcher watcher = new();
    private readonly Playthrough playthrough = new(
        new SaveSlots(PlayerFiles.InMemory(), Playthrough.SlotCount, TextWriter.Null), new GameChoice(Slot: 0, IsNew: true));

    [Fact]
    public void EachQuestIsFinishedOnceWithItsLastStep()
    {
        Assert.False(watcher.Step(Quests, playthrough));

        playthrough.Memory.AddFact("second");
        Assert.False(watcher.Step(Quests, playthrough));

        playthrough.Memory.AddFact("first");
        Assert.True(watcher.Step(Quests, playthrough));
        Assert.False(watcher.Step(Quests, playthrough));

        playthrough.Memory.AddFact("side");
        Assert.True(watcher.Step(Quests, playthrough));
        Assert.False(watcher.Step(Quests, playthrough));
    }

    [Fact]
    public void AGameWithAFinishedQuestThatGoesOnIsNoNews()
    {
        Assert.False(watcher.Step(Quests, playthrough: null));
        playthrough.Memory.AddFact("side");

        Assert.False(watcher.Step(Quests, playthrough));
        Assert.False(watcher.Step(Quests, playthrough));
    }

    [Fact]
    public void AQuestWhoseEndWasLostCanBeFinishedAgain()
    {
        watcher.Step(Quests, playthrough);
        playthrough.Memory.AddFact("side");
        Assert.True(watcher.Step(Quests, playthrough));

        playthrough.GoBackToLastSave();
        Assert.False(watcher.Step(Quests, playthrough));
        playthrough.Memory.AddFact("side");

        Assert.True(watcher.Step(Quests, playthrough));
    }

    [Fact]
    public void AGameWithoutQuestsHasNoneToFinish()
    {
        Assert.False(watcher.Step(new QuestsFile(), playthrough));
        Assert.False(watcher.Step(new QuestsFile(), playthrough));
    }

    /// <summary>Garbage in every step would make the game stutter when it is collected.</summary>
    [Fact]
    public void WatchingMakesNoGarbage()
    {
        watcher.Step(Quests, playthrough);
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 1000; step++)
        {
            watcher.Step(Quests, playthrough);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static QuestEntry CreateQuest(params string[] facts)
    {
        return new QuestEntry
        {
            Name = "Quest",
            Steps = [.. facts.Select(fact => new QuestStep { DoneWith = [fact], Says = "Do it." })],
            Finished = "Done.",
        };
    }
}
