// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Inventory;

namespace Shvlchck.InventoryViews.Tests;

/// <summary>A page with a bag, a chest and a place for a hat, and a game that eats apples.</summary>
internal sealed class PageExample : IInventoryGame
{
    public const string FileName = "page.json";
    public const int Bag = 0;
    public const int Chest = 1;
    public const int Worn = 2;

    public const string Look = """
        {
          "formatVersion": 1,
          "layouts": [
            {
              "width": 800, "height": 450, "squareSize": 50, "gap": 10,
              "grids": {
                "bag": { "left": 100, "top": 60, "columns": 3, "heading": "Bag" },
                "chest": { "left": 400, "top": 60, "columns": 2, "heading": "Chest" },
                "worn": { "left": 20, "top": 60, "columns": 1, "heading": "" }
              },
              "message": [400, 220], "hint": [20, 260, 760, 100],
              "buttons": [20, 380], "buttonSize": [110, 40], "buttonColumns": 6
            },
            {
              "width": 400, "height": 800, "squareSize": 50, "gap": 10,
              "grids": {
                "bag": { "left": 20, "top": 60, "columns": 3, "heading": "Bag" },
                "chest": { "left": 20, "top": 240, "columns": 2, "heading": "Chest" },
                "worn": { "left": 300, "top": 60, "columns": 1, "heading": "" }
              },
              "message": [200, 420], "hint": [20, 460, 360, 100],
              "buttons": [20, 600], "buttonSize": [110, 40], "buttonColumns": 3
            }
          ],
          "buttons": [
            { "command": "use", "text": "Use" },
            { "command": "send", "text": "Send" },
            { "command": "halve", "text": "Halve" },
            { "command": "sort", "text": "Sort" },
            { "command": "putDown", "text": "Put down" },
            { "command": "close", "text": "Back" }
          ],
          "colors": {
            "shade": "#000000c0", "panel": "#303030", "edge": "#808080", "square": "#202020", "chosen": "#ffff00", "accepted": "#00ff00",
            "closed": "#000000a0", "better": "#80ff80", "worse": "#ff8080",
            "heading": { "lineHeight": 24, "color": "#ffffff" },
            "text": { "lineHeight": 20, "color": "#ffffff" },
            "small": { "lineHeight": 16, "color": "#ffffff" }
          },
          "nothing": "Nothing lies there.",
          "help": "Click to pick up.",
          "closed": { "chest": "The chest is at home." },
          "answers": {
            "nothingThere": "Nothing there.", "samePlace": "It is there.", "notAccepted": "It does not fit.", "cannotChangePlaces": "They cannot change places.",
            "squareIsFull": "The square is full.", "noRoom": "No room.", "isNeeded": "It is needed.", "tooFew": "Too few.", "cannotBeSorted": "Not sorted.",
            "notAllowed": "Not now."
          },
          "clickDistance": 0.02
        }
        """;

    private readonly bool isChestHere;

    public PageExample(bool isChestHere = true)
    {
        this.isChestHere = isChestHere;
        Grids = CreateGrids();
        Grids.Add(Bag, new ThingStack("apple", 5));
        Grids.Add(Bag, new ThingStack("cap"));
        Page = new InventoryPage(Grids, Load(Look), this);
    }

    public ThingGrids Grids { get; }

    public InventoryPage Page { get; }

    /// <summary>What was laid on the ground.</summary>
    public List<ThingStack> Ground { get; } = [];

    /// <summary>The window, which decides which layout shows.</summary>
    public ScreenSize Screen { get; init; } = new(1600, 900);

    public static InventoryLookFile Load(string contents)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo(FileName), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return InventoryLookFile.Load(data, FileName, CreateGrids().Grids);
    }

    public bool IsOpen(int grid)
    {
        return grid != Chest || isChestHere;
    }

    public int FindGoal(SquarePlace place)
    {
        return place.Grid == Bag ? Chest : Bag;
    }

    public InventoryReply Use(SquarePlace place)
    {
        if (Grids[place].Thing == "cap")
        {
            return InventoryReply.From(Grids.Send(place, place.Grid == Worn ? Bag : Worn));
        }

        Grids.Remove(place.Grid, "apple", 1);
        return new InventoryReply(InventoryDeed.Used, "It was sweet.");
    }

    public InventoryReply PutDown(SquarePlace place)
    {
        MoveAnswer answer = Grids.Take(place, out ThingStack taken);
        Ground.Add(taken);
        return InventoryReply.From(answer, "It lies on the ground.");
    }

    public void Press(InventoryCommand command)
    {
        Page.Step(new InventoryInput(new DragInput { ScreenSize = Screen }, command));
    }

    /// <summary>Goes with the keys.</summary>
    public void Go(int right, int up)
    {
        Page.Step(new InventoryInput(new DragInput { ScreenSize = Screen, StepsRight = right, StepsUp = up }));
    }

    public void PressChoose()
    {
        Page.Step(new InventoryInput(new DragInput { ScreenSize = Screen, IsChoosePressed = true }));
    }

    /// <summary>Moves the mouse there, and presses and lets go of its button.</summary>
    /// <returns>Whether the page closed.</returns>
    public bool Click(Vector2 mouse)
    {
        DragInput there = new() { ScreenSize = Screen, MousePosition = mouse };
        Page.Step(new InventoryInput(there with { HasMouseMoved = true }));
        bool isClosed = Page.Step(new InventoryInput(there with { IsGrabPressed = true }));
        return isClosed || Page.Step(new InventoryInput(there with { IsGrabReleased = true }));
    }

    public bool Click(SquarePlace place)
    {
        return Click(Page.GetCenter(place, Screen));
    }

    public bool Click(InventoryCommand command)
    {
        return Click(Page.GetCenter(command, Screen));
    }

    private static ThingGrids CreateGrids()
    {
        return new ThingGrids(
            new Dictionary<string, ThingRule> { ["apple"] = new("food", 10, 0), ["cap"] = new("hat", 1, 1) },
            [ThingGridRule.CreateOpen("bag", 6), ThingGridRule.CreateOpen("chest", 4), new ThingGridRule("worn", [new SquareRule(["hat"], Word: "Head")])]);
    }
}
