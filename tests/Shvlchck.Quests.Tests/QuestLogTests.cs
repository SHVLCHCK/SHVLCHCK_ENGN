// 270101_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.SavedGames;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Quests.Tests;

/// <summary>Following quests through the facts of a saved game.</summary>
public sealed class QuestLogTests
{
    private const string Usual = """
        {
          "formatVersion": 1,
          "quests": [
            {
              "id": "the-feast",
              "name": "The feast",
              "steps": [
                { "doneWith": ["heard"], "says": "Talk to the baker." },
                { "doneWith": ["picked-a", "picked-b"], "says": "Pick both." },
                { "doneWithOneOf": ["baked", "bought"], "says": "Get a cake." }
              ],
              "finished": "The feast begins."
            },
            {
              "id": "the-song",
              "name": "The song",
              "beginsWith": ["finished-the-feast"],
              "steps": [ { "doneWith": ["sung"], "says": "Sing." } ],
              "failsWith": ["hoarse"],
              "failed": "No song today.",
              "finished": "A song was sung."
            }
          ]
        }
        """;

    private static QuestsFile Load(string contents = Usual)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("quests.json"), contents);
        return QuestsFile.Load(GameData.OpenFolder(folder.FullPath), "quests.json");
    }

    private static (GameMemory Memory, QuestLog Log) Begin()
    {
        GameMemory memory = new();
        return (memory, new QuestLog(Load(), memory));
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((QuestsFileContents.Format.CreateSchema(), "schemas/quests.schema.json"));
    }

    [Fact]
    public void AQuestWithoutBeginIsOpenFromTheStartAndOneWithBeginIsNot()
    {
        (_, QuestLog log) = Begin();

        Assert.Equal(new QuestState("the-feast", "The feast", QuestStatus.Open, "Talk to the baker."), log.Quests[0]);
        Assert.Equal(QuestStatus.NotBegun, log.Quests[1].Status);
        Assert.Empty(log.Step());
    }

    [Fact]
    public void EachStepTellsWhatIsNew()
    {
        (GameMemory memory, QuestLog log) = Begin();

        memory.AddFact("heard");
        QuestEvent news = Assert.Single(log.Step());

        Assert.Equal((QuestEventKind.NewStep, "Pick both."), (news.Kind, news.Quest.Says));
        Assert.Empty(log.Step());
    }

    [Fact]
    public void AStepThatWasDoneEarlierIsSkipped()
    {
        (GameMemory memory, QuestLog log) = Begin();
        memory.AddFact("baked");
        memory.AddFact("heard");

        Assert.Equal("Pick both.", Assert.Single(log.Step()).Quest.Says);
        memory.AddFact("picked-a");
        Assert.Empty(log.Step());
        memory.AddFact("picked-b");

        Assert.Equal([QuestEventKind.Finished, QuestEventKind.Began], log.Step().Select(one => one.Kind));
    }

    [Fact]
    public void AFinishedQuestStaysFinishedAndSetsItsFact()
    {
        (GameMemory memory, QuestLog log) = Begin();

        foreach (string fact in (string[])["heard", "picked-a", "picked-b", "bought"])
        {
            memory.AddFact(fact);
        }

        log.Step();

        Assert.True(memory.HasFact("finished-the-feast"));
        Assert.Equal((QuestStatus.Finished, "The feast begins."), (log.Quests[0].Status, log.Quests[0].Says));
        Assert.Equal((QuestStatus.Open, "Sing."), (log.Quests[1].Status, log.Quests[1].Says));
    }

    [Fact]
    public void AQuestCanFailAndStaysFailed()
    {
        (GameMemory memory, QuestLog log) = Begin();
        memory.AddFact("hoarse");

        Assert.Equal(QuestEventKind.Failed, Assert.Single(log.Step()).Kind);
        memory.AddFact("finished-the-feast");
        memory.AddFact("sung");
        log.Step();

        Assert.Equal((QuestStatus.Failed, "No song today."), (log.Quests[1].Status, log.Quests[1].Says));
    }

    [Fact]
    public void AfterLoadingNothingIsToldAgain()
    {
        (GameMemory memory, QuestLog log) = Begin();

        foreach (string fact in (string[])["heard", "picked-a", "picked-b", "bought"])
        {
            memory.AddFact(fact);
        }

        log.Step();
        QuestLog again = new(Load(), memory);

        Assert.Empty(again.Step());
        Assert.Equal(log.Quests, again.Quests);
    }

    [Fact]
    public void AnOldSavedGameLoadsWithANewQuest()
    {
        GameMemory memory = new();
        memory.AddFact("heard");
        QuestsFile newer = Load(Usual.Replace(
            "\"quests\": [",
            "\"quests\": [ { \"id\": \"new\", \"name\": \"New\", \"steps\": [ { \"doneWith\": [\"x\"], \"says\": \"Do x.\" } ], \"finished\": \"Done.\" },",
            StringComparison.Ordinal));

        QuestLog log = new(newer, memory);

        Assert.Equal("Do x.", log.Quests[0].Says);
        Assert.Equal("Pick both.", log.Quests[1].Says);
    }

    [Fact]
    public void StepMakesNoGarbageWhenNothingIsNew()
    {
        (_, QuestLog log) = Begin();
        log.Step();

        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 100; step++)
        {
            log.Step();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void TheReportShowsEveryQuest()
    {
        (_, QuestLog log) = Begin();
        GameState state = new();

        log.ReportState(state);

        Assert.Contains("\"id\": \"the-song\"", state.ToJson(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"doneWith\": [\"heard\"], ", "", "A step needs facts")]
    [InlineData("\"doneWith\": [\"heard\"], ", "\"doneWith\": [\"heard\"], \"doneWithOneOf\": [\"x\"], ", "and not in both")]
    [InlineData("\"id\": \"the-song\"", "\"id\": \"the-feast\"", "two quests 'the-feast'")]
    [InlineData("\"failed\": \"No song today.\",", "", "needs both 'failsWith' and 'failed'")]
    [InlineData("\"steps\": [ { \"doneWith\": [\"sung\"], \"says\": \"Sing.\" } ]", "\"steps\": []", "has no steps")]
    public void AWrongFileIsRefused(string old, string changed, string message)
    {
        string contents = Usual.Replace(old, changed, StringComparison.Ordinal);
        Assert.NotEqual(Usual, contents);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(contents));

        Assert.Equal("SHV25001", mistake.Code);
        Assert.Contains(message, mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMistakeSaysWhereTheStepIs()
    {
        string mistake = Load().FindMistakes(new HashSet<string> { "heard" })[0];

        Assert.Matches(@"^quests\.json, line 9, column \d+: ", mistake);
        Assert.Contains("'picked-a' and 'picked-b'", mistake, StringComparison.Ordinal);
    }

    [Fact]
    public void ASentenceThatDoesNotFitIsAMistake()
    {
        HashSet<string> everything = ["heard", "picked-a", "picked-b", "baked", "sung", "finished-the-feast", "hoarse"];

        IReadOnlyList<string> mistakes = Load().FindMistakes(
            everything, sentence => sentence.Contains("feast begins", StringComparison.Ordinal) ? "Too long." : null);

        Assert.EndsWith(": Too long.", Assert.Single(mistakes), StringComparison.Ordinal);
    }

    [Fact]
    public void TheWaysToFinishAreListedForTheCheck()
    {
        IReadOnlyList<FactRule> ways = Load().ListFactRules();

        Assert.Contains(ways, way => way.Needs.SequenceEqual(["hoarse"]) && way.Sets.SequenceEqual(["failed-the-song"]));
        Assert.Contains(ways, way => way.Needs.SequenceEqual(["bought"]) && way.Sets.SequenceEqual(["finished-the-feast-step-3"]));
        Assert.Contains(
            ways, way => way.Sets.SequenceEqual(["finished-the-feast"]) && way.Needs.Contains("finished-the-feast-step-3"));
    }
}
