// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A bag with cheese and boots, and a chest. The page is always open here. A game opens and closes it with the key for the bag.</summary>
internal sealed class ChestGame : Game, IInventoryGame
{
    private readonly GameData data;
    private readonly InventoryFile things;
    private readonly InventoryLookFile look;
    private readonly ThingGrids grids;
    private readonly GroundThings ground;
    private readonly int bag;
    private readonly int chest;
    private readonly Dictionary<string, InventoryHint> hints;
    private InventoryPage page;
    private InventoryPainter? painter;
    private int eatenCheese;

    public ChestGame(GameStart start)
    {
        data = start.Data;
        things = InventoryFile.Load(data, "inventory.json");
        grids = things.CreateGrids();
        look = InventoryLookFile.Load(data, "bag-page.json", grids.Grids);
        bag = things.GetGridNumber("bag");
        chest = things.GetGridNumber("chest");
        ground = new GroundThings(grids, bag, reach: 0.6f);
        page = new InventoryPage(grids, look, this);

        // They are made once, because the page asks for one in every frame.
        hints = things.Things.ToDictionary(thing => thing.Key, thing => new InventoryHint(thing.Value.Name, thing.Value.Sentence));
    }

    /// <summary>The chest could be shut, or too far away.</summary>
    public bool IsOpen(int grid)
    {
        return true;
    }

    /// <summary>Where a thing goes with a single key.</summary>
    public int FindGoal(SquarePlace place)
    {
        return place.Grid == bag ? chest : bag;
    }

    /// <summary>Only the game knows what its things are good for.</summary>
    public InventoryReply Use(SquarePlace place)
    {
        if (grids[place].Thing != "cheese")
        {
            return InventoryReply.Refuse("Nobody can eat this.");
        }

        grids.Remove(place.Grid, "cheese", count: 1);
        eatenCheese++;
        return new InventoryReply(InventoryDeed.Used, "That was good.");
    }

    public InventoryReply PutDown(SquarePlace place)
    {
        MoveAnswer answer = grids.Take(place, out ThingStack taken);

        if (answer == MoveAnswer.Done)
        {
            ground.Lay(taken, Vector2.Zero, isPutDown: true);
        }

        return InventoryReply.From(answer);
    }

    protected override void Load(GameDevices devices)
    {
        Font font = Font.Load(data, "fonts/plain.json", devices.Graphics);
        painter = new InventoryPainter(devices.Graphics, look, font, InventoryPainter.LoadPictures(data, devices.Graphics, things));
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (page.Step(InventoryInput.Read(input)))
        {
            page = new InventoryPage(grids, look, this);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.2f, 0.35f, 0.3f));
        InventoryHint? hint = page.Told is SquarePlace place ? hints[grids[place].Thing] : null;
        painter!.Draw(frame, page, hint);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("cheeseInBag", grids.Count(bag, "cheese"));
        state.Add("cheeseInChest", grids.Count(chest, "cheese"));
        state.Add("eatenCheese", eatenCheese);
        state.Add("lying", ground.All.Count);
        page.ReportState(state);
    }
}
