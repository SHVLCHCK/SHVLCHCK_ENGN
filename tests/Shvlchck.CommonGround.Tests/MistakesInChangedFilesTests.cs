// 261231_code
// 261230_documentation
// Only in Common Ground.
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.CommonGround.Tests;

/// <summary>Changed files whose mistakes only the game itself can find, and a changed picture.</summary>
public sealed class MistakesInChangedFilesTests : IDisposable
{
    /// <summary>
    /// Mistakes that no schema finds, for each corner: names that are nowhere, frames that do not fit on the picture, a jump that nobody can
    /// make, and a map that is checked after its file was read.
    /// </summary>
    private static readonly (string Corner, string Name, string Right, string Wrong)[] WrongFiles =
    [
        ("green", "green/moves.json", "\"stopsFor\": [\"swing\"]", "\"stopsFor\": [\"nothing\"]"),
        ("green", "green/enemies.json", "\"move\": \"leap\"", "\"move\": \"nothing\""),
        ("green", "green/waves.json", "\"mark\": \"toad\"", "\"mark\": \"nowhere\""),
        ("green", "green/green.json", "\"H\": { \"shape\": \"empty\"", "\"heroine\": { \"shape\": \"empty\""),
        ("green", "fonts/plain.json", "\"x\": 36,", "\"x\": 9036,"),
        ("green", "ground/ground.json", "ground/grounds.png", "ground/nowhere.png"),
        ("green", "music.json", "\"state\": \"combat\"", "\"state\": \"nothing\""),
        ("green", "records.json", "\"name\": \"hillside\"", "\"name\": \"green\""),
        ("hillside", "hillside/feel.json", "\"shortestTilesHigh\": 1", "\"shortestTilesHigh\": 5"),
        ("yard", "yard/battle.json", "\"fighter\": \"baker\", \"lastRound\"", "\"fighter\": \"nobody\", \"lastRound\""),
        ("yard", "figures/heroine.json", "\"frame\": { \"width\": 96", "\"frame\": { \"width\": 97"),
        ("lane", "lane/finds.json", "\"needsThing\": \"gate-key\"", "\"needsThing\": \"nothing\""),
        ("cellar", "cellar/placeholder_cellar.json", "\"wantedThing\": \"yellow-block\"", "\"wantedThing\": \"nothing\""),
        ("cellar", "cellar/placeholder_things.json", "\"begins\": { \"small-lamp\": 1 }", "\"begins\": { \"candle\": 1 }"),
        ("lane", "lane/conversations/baker.json", "\"goTo\": \"give\"", "\"goTo\": \"nowhere\""),
    ];

    private readonly ModsFolder mods = new();

    public static TheoryData<string> Corners => [.. CornerList.All.Select(corner => corner.Name)];

    public void Dispose()
    {
        mods.Dispose();
    }

    /// <summary>Each file with a mistake is put aside alone, and all together change nothing.</summary>
    [Theory]
    [MemberData(nameof(Corners))]
    public void AMistakeThatOnlyTheGameFindsGivesTheOriginal(string corner)
    {
        (string Corner, string Name, string Right, string Wrong)[] files = [.. WrongFiles.Where(file => file.Corner == corner)];

        foreach ((_, string name, string right, string wrong) in files)
        {
            string contents = File.ReadAllText(Path.Combine(ModsFolder.DataFolder, name));
            Assert.Contains(right, contents);
            mods.Write(name, contents.Replace(right, wrong, StringComparison.Ordinal));
        }

        using GameData data = mods.OpenData();
        using HeadlessGame<CommonGroundGame> game = ModsFolder.Start(corner, data);
        game.Play("wait 30 steps");

        Assert.Equal(files.Length, data.ChangeProblems.Count);
        Assert.All(files, file => Assert.Single(
            data.ChangeProblems, problem => problem.Contains($"/{file.Name}", StringComparison.Ordinal)));
    }

    [Fact]
    public void AChangedPictureIsSeen()
    {
        Image white = Image.FromPng(File.ReadAllBytes(Path.Combine(ModsFolder.DataFolder, "ground/grounds.png")), "grounds");

        for (int index = 0; index < white.Width * white.Height; index++)
        {
            white.SetPixel(index % white.Width, index / white.Width, Color.White);
        }

        File.WriteAllBytes(mods.Prepare("ground/grounds.png"), white.ToPng());
        using GameData data = mods.OpenData();

        using HeadlessGame<CommonGroundGame> changed = ModsFolder.Start("green", data, canTakeScreenshots: true);
        using HeadlessGame<CommonGroundGame> original = ModsFolder.Start("green", GameData.OpenFolder(ModsFolder.DataFolder), canTakeScreenshots: true);
        changed.Play("wait 5 steps");
        original.Play("wait 5 steps");

        Assert.NotEqual(original.TakeScreenshot().ToPng(), changed.TakeScreenshot().ToPng());
        Assert.Empty(data.ChangeProblems);
    }
}
