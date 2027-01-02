// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;

namespace Shvlchck.Spaces.Tests;

/// <summary>Players can change every file of the game, and a mistake must never stop it.</summary>
public sealed class ChangedFilesTests : IDisposable
{
    /// <summary>Mistakes that no schema finds, such as names that are nowhere, by the space that reads the file.</summary>
    private static readonly (string Space, string Name, string Right, string Wrong)[] WrongFiles =
    [
        ("fights/from-above", "placeholder_moves.json", "\"shot\": \"arrow\"", "\"shot\": \"nothing\""),
        ("fights/from-above", "placeholder_enemies.json", "\"move\": \"red-sword\"", "\"move\": \"nothing\""),
        ("fights/from-the-side", "placeholder_feel.json", "\"shortestTilesHigh\": 1", "\"shortestTilesHigh\": 5"),
        ("fights/on-a-grid", "placeholder_battle.json", "\"fighter\": \"blue-bow\"", "\"fighter\": \"nobody\""),
        ("quests-and-things/quests-keys-and-chests", "placeholder_finds.json", "\"needsThing\": \"key\", \"lockedSays\": \"The chest", "\"needsThing\": \"nothing\", \"lockedSays\": \"The chest"),
        ("story/talking", "placeholder_green-block.json", "\"goTo\": \"yes\"", "\"goTo\": \"nowhere\""),
    ];

    private readonly ModsFolder mods = new();

    public static TheoryData<string> SpacesWithWrongFiles => [.. WrongFiles.Select(file => file.Space).Distinct()];

    public void Dispose()
    {
        mods.Dispose();
    }

    /// <summary>
    /// Every file is nonsense, and the player can go everywhere. When this ends with an error about a file, put the code that reads the file
    /// into <see cref="GameData.ReadChecked"/>.
    /// </summary>
    [Fact]
    public void NoBrokenFileStopsTheGame()
    {
        string[] names = ModsFolder.FindNames();
        Array.ForEach(names, name => mods.Write(name, "This is broken."));
        using GameData data = mods.OpenData();

        foreach (string space in SpaceGames.BuiltNames)
        {
            using HeadlessGame<SpacesGame> game = ModsFolder.Start(space, data);
            game.Play("wait 10 steps");
            Assert.Equal(space, game.Game.Flow.Space?.Name);
        }

        // An effect whose own file is broken is read with its original sounds, so the next test breaks the sounds alone.
        string[] told = FindNamesIn(data.ChangeProblems, names);
        Assert.All(names.Except(told), name => Assert.Matches("^sounds/.*\\.wav$|license", name));
        Assert.Equal(told.Length, data.ChangeProblems.Count);
    }

    [Fact]
    public void NoBrokenSoundStopsAnEffect()
    {
        string[] sounds = [.. ModsFolder.FindNames().Where(name => name.EndsWith(".wav", StringComparison.Ordinal))];
        Array.ForEach(sounds, name => mods.Write(name, "This is broken."));
        using GameData data = mods.OpenData();

        using HeadlessGame<SpacesGame> game = ModsFolder.Start("effects", data);

        for (int effect = 0; effect < 12; effect++)
        {
            game.Play("wait 120 steps\npress move-right");
        }

        Assert.Contains("sounds/placeholder_big-blast.wav", FindNamesIn(data.ChangeProblems, sounds));
    }

    /// <summary>Each file with a mistake is put aside alone, and all together change nothing.</summary>
    [Theory]
    [MemberData(nameof(SpacesWithWrongFiles))]
    public void AMistakeThatOnlyTheGameFindsGivesTheOriginal(string space)
    {
        string[] names = [.. WrongFiles.Where(file => file.Space == space).Select(file => $"{space}/{file.Name}")];

        foreach ((string _, string name, string right, string wrong) in WrongFiles.Where(file => file.Space == space))
        {
            string contents = File.ReadAllText(Path.Combine(ModsFolder.DataFolder, space, name));
            Assert.Contains(right, contents);
            mods.Write($"{space}/{name}", contents.Replace(right, wrong, StringComparison.Ordinal));
        }

        using GameData data = mods.OpenData();
        using HeadlessGame<SpacesGame> game = ModsFolder.Start(space, data);
        game.Play("wait 30 steps");

        Assert.True(names.Length == data.ChangeProblems.Count, string.Join("\n", data.ChangeProblems));
        Assert.All(names, name => Assert.Single(data.ChangeProblems, problem => problem.Contains($"/{name}", StringComparison.Ordinal)));
    }

    private static string[] FindNamesIn(IEnumerable<string> problems, string[] names)
    {
        return [.. names.Where(name => problems.Any(problem => problem.Contains($"/{name}", StringComparison.Ordinal)))];
    }
}
