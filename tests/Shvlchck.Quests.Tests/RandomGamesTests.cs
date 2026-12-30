// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.SavedGames;

namespace Shvlchck.Quests.Tests;

/// <summary>Many small games made by chance: what the check says about them is what a player finds.</summary>
public sealed class RandomGamesTests
{
    private const int Games = 1000;

    [Fact]
    public void TheCheckSaysCorrectlyWhetherAGameCanBeFinished()
    {
        using TemporaryFolder folder = new();
        QuestRules quests = LoadQuests(folder);
        int passed = 0;
        int stuck = 0;

        for (int seed = 0; seed < Games; seed++)
        {
            SmallGame game = SmallGame.Create(new Random(seed));
            FindsRules finds = LoadFinds(folder, game);
            FindsCheckResult result = Check(finds, quests, game);
            (bool doesEveryOrderFinish, HashSet<string> everOpened) = TryEveryOrder(finds, quests, game);
            bool isAllRight = doesEveryOrderFinish && game.Openables.All(everOpened.Contains);

            Assert.True(
                isAllRight == (result.Mistakes.Count == 0),
                $"Seed {seed}: the check says {string.Join(' ', result.Mistakes)}, and playing says that everything is "
                    + $"{(isAllRight ? "all right" : "not all right")}.");
            passed += result.Mistakes.Count == 0 ? 1 : 0;
            stuck += result.Mistakes.Any(mistake => mistake.Contains("stuck", StringComparison.Ordinal)) ? 1 : 0;
        }

        // Both answers and the hardest mistake have to come up often, or the test says little.
        Assert.InRange(passed, Games / 10, Games * 9 / 10);
        Assert.True(stuck >= 10, $"Only {stuck} games could get stuck.");
    }

    [Fact]
    public void EverythingIsTheSameAfterSavingAndLoadingAtAnyMoment()
    {
        using TemporaryFolder folder = new();
        using TemporaryFolder playerFolder = new();
        QuestRules quests = LoadQuests(folder);
        SaveSlots slots = new(PlayerFiles.InFolder(playerFolder.FullPath), count: 1);

        for (int seed = 0; seed < 100; seed++)
        {
            Random random = new(seed);
            SmallGame game = SmallGame.Create(random);
            FindsRules finds = LoadFinds(folder, game);
            SmallGame.Player player = new(finds, quests, game, new GameMemory());

            while (player.FindOpenable() is { Count: > 0 } openable)
            {
                (string area, string name) = openable[random.Next(openable.Count)];
                player.Open(area, name);
                slots.Save(0, player.Memory, new SavedPlace("Test", area, 1f, 1f, "up"));
                SaveSlots again = new(PlayerFiles.InFolder(playerFolder.FullPath), count: 1);
                SmallGame.Player loaded = new(finds, quests, game, new GameMemory(again.GetGame(0)!));

                Assert.Equal(player.Quests.Quests, loaded.Quests.Quests);
                Assert.Equal(
                    player.Carried.List().Select(thing => (thing.Name, thing.Count)),
                    loaded.Carried.List().Select(thing => (thing.Name, thing.Count)));
                Assert.All(player.ListAll(), one => Assert.Equal(player.IsOpen(one.Area, one.Name), loaded.IsOpen(one.Area, one.Name)));
                Assert.Equal(player.FindOpenable(), loaded.FindOpenable());
                player = loaded;
            }
        }
    }

    private static QuestRules LoadQuests(TemporaryFolder folder)
    {
        File.WriteAllText(folder.PathTo("quests.json"), SmallGame.QuestsContents);
        return QuestRules.Load(GameData.OpenFolder(folder.FullPath), "quests.json");
    }

    private static FindsRules LoadFinds(TemporaryFolder folder, SmallGame game)
    {
        File.WriteAllText(folder.PathTo("finds.json"), game.WriteFinds());
        return FindsRules.Load(GameData.OpenFolder(folder.FullPath), "finds.json");
    }

    private static FindsCheckResult Check(FindsRules finds, QuestRules quests, SmallGame game)
    {
        return FindsCheck.Walk(finds, new FindsWorld(game.CreateAreas(), new MarkInArea("room-0", "arrival"))
        {
            Sources = [.. quests.ListFactRules().Select(rule => new FactSource(rule))],
            Goals = ["finished-the-crown"],
        });
    }

    /// <summary>Plays every order in which things can be opened.</summary>
    private static (bool DoesEveryOrderFinish, HashSet<string> EverOpened) TryEveryOrder(
        FindsRules finds, QuestRules quests, SmallGame game)
    {
        HashSet<string> seen = [];
        HashSet<string> everOpened = [];
        bool doesEveryOrderFinish = true;
        Stack<List<(string Area, string Name)>> next = new();
        next.Push([]);

        while (next.TryPop(out List<(string Area, string Name)>? order))
        {
            SmallGame.Player player = new(finds, quests, game, new GameMemory());
            order.ForEach(one => player.Open(one.Area, one.Name));
            List<(string Area, string Name)> openable = player.FindOpenable();

            if (openable.Count == 0)
            {
                doesEveryOrderFinish &= player.HasFinished;
            }

            foreach ((string area, string name) in openable)
            {
                everOpened.Add(name);

                if (seen.Add(string.Join(' ', order.Append((area, name)).Select(one => one.Item2).Order())))
                {
                    next.Push([.. order, (area, name)]);
                }
            }
        }

        return (doesEveryOrderFinish, everOpened);
    }
}
