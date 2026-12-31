// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Goes through all nights without playing them. Each can be finished, and every sign tells the truth.</summary>
public sealed class NightCheckTests : IDisposable
{
    private const int MostShownMistakes = 20;

    private readonly TestGameFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void EveryNightIsRightAndAllRoomsAreUsed()
    {
        using GameData data = TestRoom.OpenGame();
        Tunnels tunnels = TestRoom.LoadTunnels(data);
        FightFiles fight = FightFiles.Load(data);
        int parts = Math.Max(Environment.ProcessorCount / 2, 1);
        List<string> mistakes = [];
        HashSet<string> usedRooms = [];

        Parallel.For(0, parts, part =>
        {
            NightCheck check = new(tunnels, fight);
            IEnumerable<int> nights = Enumerable.Range(1, tunnels.File.Nights).Where(number => number % parts == part);
            string[] found = [.. nights.SelectMany(check.FindMistakes).Take(MostShownMistakes)];

            lock (mistakes)
            {
                mistakes.AddRange(found);
                usedRooms.UnionWith(check.UsedRooms);
            }
        });

        Assert.True(mistakes.Count == 0, string.Join('\n', mistakes.Order().Take(MostShownMistakes)));
        Assert.Empty(tunnels.Rooms.Select(room => room.Name).Except(usedRooms));
    }

    /// <summary>The check would be worth nothing if it did not find these.</summary>
    [Theory]
    [InlineData("treasure-vault", "\"#t.....T......t#\"", "\"#t....#T#.....t#\"", null)]
    [InlineData("treasure-vault", "\"#...P......P...#\",\n      \"#t.....T......t#\",\n      \"#..............#\"", "\"#...P####..P...#\",\n      \"#t..#..T.#....t#\",\n      \"#....#####.....#\"", "She cannot get to 'treasure'")]
    [InlineData("rope-chamber", "\"#......H.....#\"", "\"#hP....H.....#\"", null)]
    [InlineData("rope-chamber", "\"#t..........t#\"", "\"##############\"", "She cannot get to the way")]
    [InlineData("rope-chamber", "\"#t..........t#\",", "\"#t.....H....t#\",", "She begins less than")]
    [InlineData("hidden-corners", "\"#h#....t....t....#h#\"", "\"#.#....t....t....#.#\"", "There is nothing behind the soft walls.")]
    [InlineData("hidden-corners", "\"#.W..............W.#\"", "\"#.#..............#.#\"", "She cannot get to the heart")]
    public void AMistakeNamesTheNightTheLevelAndTheFile(string room, string old, string changed, string? expected)
    {
        string fileName = $"rooms/{room}.json";

        if (expected == "She begins less than")
        {
            folder.Change(fileName, "\"#......H.....#\"", "\"#............#\"");
        }

        if (changed.Contains('P') && !old.Contains('P'))
        {
            folder.Change(fileName, "\"#\": { \"shape\": \"solid\" },", "\"#\": { \"shape\": \"solid\" }, \"P\": { \"shape\": \"solid\" },");
        }

        folder.Change(fileName, old, changed);
        using GameData data = folder.Open();
        NightCheck check = new(TestRoom.LoadTunnels(data), FightFiles.Load(data));

        string[] mistakes = [.. Enumerable.Range(1, 300).SelectMany(check.FindMistakes).Distinct()];

        if (expected is null)
        {
            Assert.Empty(mistakes);
            return;
        }

        Assert.NotEmpty(mistakes);
        Assert.All(mistakes, mistake => Assert.Matches($"^Night [0-9]+, level [1-4], row [1-5], {fileName}( mirrored)?: ", mistake));
        Assert.Contains(mistakes, mistake => mistake.Contains(expected, StringComparison.Ordinal));
        Assert.Contains(mistakes, mistake => mistake.Contains(" mirrored", StringComparison.Ordinal));
    }
}
