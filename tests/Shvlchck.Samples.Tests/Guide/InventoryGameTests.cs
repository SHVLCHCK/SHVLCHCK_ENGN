// 261227_code
// 261227_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>
/// Checks what docs/man/AI-Guide.md promises about drag and drop, with things in the squares of an inventory. It shows that dragging
/// needs neither cards nor a 3D table.
/// </summary>
[Collection(SavedPicture.CollectionName)]
public sealed class InventoryGameTests
{
    private const string Beginning = "Shovel, Apple, -, Rope, -";

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(500, 900)]
    public void AThingIsDraggedToAFreeSquare(int width, int height)
    {
        ScreenSize screen = new(width, height);
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<InventoryGame> game = HeadlessGame.Start(_ => new InventoryGame(), screenSize: screen, data: data);

        game.Play($"{MoveTo(0, screen)}\nhold menu-click for 1 step\n{MoveTo(2, screen)}\nhold menu-click for 1 step");
        Assert.Equal((Beginning, "Shovel", "2"), Read(game));
        game.Play("wait 1 step");

        Assert.Equal(("-, Apple, Shovel, Rope, -", null, null), Read(game));
    }

    [Theory]
    [InlineData(0, 4, "Shovel, Apple, -, Rope, -")]
    [InlineData(1, 4, "Shovel, -, -, Rope, Apple")]
    [InlineData(0, 3, "Shovel, Apple, -, Rope, -")]
    public void ASquareDecidesWhatItAccepts(int from, int to, string items)
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<InventoryGame> game = Start(data);

        game.Play($"{MoveTo(from)}\nhold menu-click for 1 step\n{MoveTo(to)}\nhold menu-click for 1 step\nwait 1 step");

        Assert.Equal((items, null, null), Read(game));
    }

    [Fact]
    public void ClicksAndKeysDoTheSame()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<InventoryGame> game = Start(data);

        game.Play($"{MoveTo(3)}\npress menu-click\n{MoveTo(2)}\nwait 1 step\npress menu-click");
        Assert.Equal("Shovel, Apple, Rope, -, -", Read(game).Items);

        // The first key shows where the keys are. The shovel does not go into the last square, so the keys leave it out.
        game.Play("press menu-right\npress menu-select\npress menu-left\npress menu-select");
        Assert.Equal("-, Apple, Rope, Shovel, -", Read(game).Items);
    }

    [Fact]
    public void LosingTheFocusMovesNothing()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<InventoryGame> game = Start(data);

        game.Play($"{MoveTo(0)}\nhold menu-click for 1 step\n{MoveTo(2)}\nhold menu-click for 1 step\nlose focus\nwait 2 steps");

        Assert.Equal((Beginning, null, null), Read(game));
    }

    [Fact]
    public void TheCarriedThingIsDrawnBelowTheMouse()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using GameData data = GuideTests.OpenStarterData();

        try
        {
            using HeadlessGame<InventoryGame> game = HeadlessGame.Start(_ => new InventoryGame(), canTakeScreenshots: true, data: data);
            game.Play($"{MoveTo(1)}\nhold menu-click for 1 step\nmove mouse to 640 100\nhold menu-click for 1 step");

            Color carried = game.TakeScreenshot().GetPixel(640, 100);

            Assert.True(carried.Red > 0.7f && carried.Green < 0.3f, $"The color below the mouse is {carried}.");
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static HeadlessGame<InventoryGame> Start(GameData data)
    {
        return HeadlessGame.Start(_ => new InventoryGame(), data: data);
    }

    private static (string? Items, string? Carried, string? Target) Read(HeadlessGame<InventoryGame> game)
    {
        JsonNode state = JsonNode.Parse(game.GetState().ToJson())!;
        return ((string?)state["items"], (string?)state["carried"], (string?)state["target"]);
    }

    private static string MoveTo(int square, ScreenSize? screen = null)
    {
        Camera camera = new() { ViewHeight = 10f, MinimumViewWidth = 12f };
        Vector2 place = camera.WorldToScreen(new Vector3(Inventory.GetCenter(square), 0f), screen ?? new ScreenSize(1280, 720))!.Value;
        return FormattableString.Invariant($"move mouse to {(int)place.X} {(int)place.Y}");
    }
}
