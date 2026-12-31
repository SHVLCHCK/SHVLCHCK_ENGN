// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about a bag and a chest.</summary>
public sealed class ChestGameTests : IDisposable
{
    private readonly GuideGameData folder = new("chest-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ASingleKeyMovesUsesHalvesAndPutsDown()
    {
        using HeadlessGame<ChestGame> game = HeadlessGame.Start(start => new ChestGame(start), data: folder.Data);

        // The first key press shows where the player is. After that, the keys work on the square with the frame.
        game.Play("press menu-right\nwait 1 step\npress menu-left\nwait 1 step\npress bag-send\nwait 1 step");
        AssertState(game, inBag: 2, inChest: 5, eaten: 0);

        game.Play("press menu-right\nwait 1 step\npress bag-use\nwait 1 step");
        AssertState(game, inBag: 1, inChest: 5, eaten: 1);

        game.Play("press bag-put-down\nwait 1 step");
        AssertState(game, inBag: 0, inChest: 5, eaten: 1);
        Assert.Contains("\"lying\": 1", game.GetState().ToJson());
    }

    [Fact]
    public void ThePageShowsBothGridsAndTheThings()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<ChestGame> game = HeadlessGame.Start(start => new ChestGame(start), canTakeScreenshots: true, data: folder.Data);
            game.Play("press menu-right\nwait 2 steps");
            Image picture = game.TakeScreenshot();
            SaveForEyes(picture, "chest-game.png");

            Assert.True(Count(picture, color => color.Red > 0.8f && color.Green > 0.6f && color.Blue < 0.4f) > 300, "The cheese or the frame are missing.");
            Assert.True(Count(picture, color => color.Red > 0.9f && color.Green > 0.9f && color.Blue > 0.9f) > 200, "The headings are missing.");
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    internal static int Count(Image picture, Func<Color, bool> isWanted)
    {
        return Enumerable.Range(0, picture.Width * picture.Height).Count(pixel => isWanted(picture.GetPixel(pixel % picture.Width, pixel / picture.Width)));
    }

    private static void AssertState(HeadlessGame<ChestGame> game, int inBag, int inChest, int eaten)
    {
        string state = game.GetState().ToJson();
        Assert.Contains($"\"cheeseInBag\": {inBag}", state);
        Assert.Contains($"\"cheeseInChest\": {inChest}", state);
        Assert.Contains($"\"eatenCheese\": {eaten}", state);
    }

    internal static void SaveForEyes(Image picture, string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "seen", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, picture.ToPng());
    }
}
