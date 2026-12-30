// 261230_code
// 261226_documentation
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Items;

namespace Shvlchck.DeepSett.Tests;

/// <summary>Plays the whole adventure from a new game to its end.</summary>
public sealed class AdventureTests(ITestOutputHelper output)
{
    private const string Village = "areas/village.json";
    private const string ForestPath = "areas/forest-path.json";
    private const string OldGrove = "areas/old-grove.json";
    private const string Hollow = "areas/hollow.json";
    private const string Burrow = "areas/burrow.json";
    private const string BadgersDen = "areas/badger-den.json";

    /// <summary>More than this many things done, and the automatic player is going round in circles.</summary>
    private const int MostAttempts = 60;

    /// <summary>
    /// It always does the first thing that the quest page still asks for, so this also shows that the page leads a player from start to end.
    /// With the side quest, it fetches grandmother's comb as soon as it is in the forest.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheAdventureCanBePlayedFromStartToEnd(bool fetchesTheComb)
    {
        using Adventurer adventurer = new();
        QuestEntry main = adventurer.Files.Quests.Main!;
        QuestEntry side = adventurer.Files.Quests.Side!;
        adventurer.AskTheHoneyguide();

        for (int attempt = 0; attempt < MostAttempts && !main.Steps.All(step => IsDone(adventurer, step)); attempt++)
        {
            QuestStep step = main.Steps.First(one => !IsDone(adventurer, one));

            if (fetchesTheComb && adventurer.Knows("visited-forest-path")
                && side.Steps.FirstOrDefault(one => !IsDone(adventurer, one)) is { } sideStep)
            {
                step = sideStep;
            }

            string fact = step.DoneWith[0];
            Do(adventurer, fact);
            output.WriteLine($"{adventurer.MinutesPlayed,5:0.0} min  {adventurer.Game.Area.Name,-14} {fact}: {adventurer.Knows(fact)}");
        }

        Assert.Equal(GameScreen.Ending, adventurer.Game.Flow.Screen);
        output.WriteLine($"Beaten {adventurer.TimesBeaten} times, {adventurer.MinutesPlayed:0.0} minutes of steady play.");
        Assert.Equal(main.Finished, QuestPage.FindNextThing(main, adventurer.Knows));
        Assert.Equal(fetchesTheComb, side.Steps.All(one => IsDone(adventurer, one)));
        Assert.Equal(fetchesTheComb, adventurer.Game.Inventory!.Has("golden-comb"));
        AssertMusicFollowed(adventurer.Music, finishedQuests: fetchesTheComb ? 2 : 1);
        adventurer.MusicSteps.AssertIsAsSaved("Shvlchck.DeepSett.Tests", fetchesTheComb ? "adventure-with-comb" : "adventure");
    }

    /// <summary>The songs follow the places, the badger has its state only in the burrow, and each finished quest is heard.</summary>
    private void AssertMusicFollowed(MusicListener music, int finishedQuests)
    {
        output.WriteLine(string.Join(", ", music.Requests));
        Assert.Equal(["songs/village.song", "songs/forest.song", "songs/burrow.song"], music.Songs.Distinct());
        Assert.Equal("songs/village.song", music.Songs[^1]);
        Assert.All(music.Songs.Zip(music.Songs.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.Equal(finishedQuests, music.Requests.Count(request => request == "questFinished"));
        Assert.Equal("questFinished", music.Requests[^1]);
        Assert.Equal(["songs/burrow.song"], music.SongsWithState("boss"));
        Assert.Contains("songs/forest.song", music.SongsWithState("combat"));
        Assert.Contains("item", music.Requests);
        Assert.Equal(["badgerAppears", "badgerBeaten"], music.Requests.Where(request => request is "badgerAppears" or "badgerBeaten").TakeLast(2));
    }

    private static bool IsDone(Adventurer adventurer, QuestStep step)
    {
        return step.DoneWith.All(adventurer.Knows);
    }

    /// <summary>Does what makes one step of a quest done.</summary>
    private static void Do(Adventurer adventurer, string fact)
    {
        switch (fact)
        {
            case "heard-the-story" or "heard-the-end" or "grandmother-saw-the-comb":
                adventurer.TalkTo(Village, "grandmother");
                break;
            case "found-gate-key":
                adventurer.TalkTo(Village, "smith");
                break;
            case "visited-forest-path":
                adventurer.GoTo(ForestPath);
                break;
            case "visited-old-grove":
                adventurer.GoTo(OldGrove);
                break;
            case "found-root-key":
                adventurer.DigUp(OldGrove, "root-key");
                break;
            case "visited-burrow":
                adventurer.GoTo(Burrow);
                break;
            case "found-deep-key":
                adventurer.OpenChestWith(Burrow, "deep-key");
                break;
            case "visited-badger-den":
                adventurer.GoTo(BadgersDen);
                break;
            case "badger-driven-off":
                adventurer.DriveOffTheBadger(BadgersDen);
                break;
            case "found-golden-comb":
                adventurer.DigUp(Hollow, "golden-comb");
                break;
            default:
                throw new InvalidOperationException($"The automatic player does not know how to do '{fact}'.");
        }
    }
}
