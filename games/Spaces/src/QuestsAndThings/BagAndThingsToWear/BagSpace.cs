// 270101_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;
using Shvlchck.Numbers;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.QuestsAndThings.BagAndThingsToWear;

/// <summary>The player takes things, puts them into a chest, and walks faster with the right ones on.</summary>
internal sealed class BagSpace : ISpace, IInventoryGame, IDisposable
{
    private readonly SpaceTools tools;
    private readonly BagFile file;
    private readonly InventoryFile things;
    private readonly InventoryLookFile pageLook;
    private readonly TileMap map;
    private readonly TileMark chestTile;
    private readonly LevelCamera camera;
    private readonly Font font;
    private readonly IReadOnlyDictionary<string, Texture> pictures;
    private readonly InventoryPainter pagePainter;
    private readonly Dictionary<string, InventoryHint> hints;
    private readonly Sound moveSound;
    private readonly Sound refusedSound;
    private readonly int worn;
    private readonly int bag;
    private readonly int chest;
    private int countedChanges;

    public BagSpace(SpaceTools tools)
    {
        this.tools = tools;
        things = InventoryFile.Load(tools.Data, BagFile.ThingsFileName);
        file = BagFile.Load(tools.Data, things);
        (worn, bag, chest) = (things.GetGridNumber("worn"), things.GetGridNumber("bag"), things.GetGridNumber("chest"));
        Grids = things.CreateGrids();
        pageLook = InventoryLookFile.Load(tools.Data, BagFile.PageFileName, Grids.Grids);

        map = TileMap.LoadFromAbove(tools.Data, BagFile.FileName, file.Map);
        chestTile = map.FindMarks("chest").FirstOrDefault() ?? throw DataMistake.In(BagFile.FileName, "The map has no tile with the mark 'chest'.");
        Ground = new GroundThings(Grids, bag, file.WithinTiles);

        foreach (TileMark mark in map.Marks.Where(mark => things.Things.ContainsKey(mark.Name)))
        {
            Ground.Lay(new ThingStack(mark.Name), mark.Center);
        }

        Player = CreatePlayer(map.FindTile("player", BagFile.FileName).BottomCenter);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        font = Font.Load(tools.Data, "fonts/plain.json", tools.Graphics);
        pictures = InventoryPainter.LoadPictures(tools.Data, tools.Graphics, things);
        pagePainter = new InventoryPainter(tools.Graphics, pageLook, font, pictures);
        hints = things.Things.ToDictionary(thing => thing.Key, thing => CreateHint(thing.Key, thing.Value));
        moveSound = Sound.Load(tools.Data, file.MoveSound);
        refusedSound = Sound.Load(tools.Data, file.RefusedSound);
    }

    public Walker Player { get; private set; }

    /// <summary>What the player wears and carries, and what is in the chest.</summary>
    public ThingGrids Grids { get; }

    public GroundThings Ground { get; }

    /// <summary>The page with the bag while it is open, or null.</summary>
    public InventoryPage? Page { get; private set; }

    public float Speed { get; private set; }

    public string TopText => Page is null ? WriteSpeed(file.Texts.Top, Speed) : "";

    public string HelpText => Page is not null ? ""
        : IsOpen(chest) ? file.Texts.Chest
        : Ground.All.Any(thing => thing.IsRefused) ? file.Texts.NoRoom
        : file.Texts.Help;

    public void Step(InputState input)
    {
        InventoryInput wish = InventoryInput.Read(input);

        // Everything waits while the page is open. The key that closes it also opens it.
        if (Page is not null)
        {
            bool isLeft = Page.Step(wish);
            PlaySound(Page.Deed);
            Page = isLeft ? null : Page;
        }
        else if (wish.Command == InventoryCommand.Close)
        {
            Page = new InventoryPage(Grids, pageLook, this);
        }
        else
        {
            Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
            Ground.Step(Player.Feet);
            PlaySound(Ground.Taken.Count > 0 ? InventoryDeed.Moved : Ground.WasRefused ? InventoryDeed.Refused : InventoryDeed.None);
        }

        // What somebody wears counts at once.
        if (countedChanges != Grids.ChangeCount)
        {
            Vector2 direction = Player.Facing.GetDirection();
            Player = CreatePlayer(Player.Feet);
            Player.TurnTo(direction);
        }

        camera.Follow(Player.Feet, input.ScreenSize);
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);
        blocks.DrawThing(frame, chestTile, blocks.Look.Door, 0.9f);

        foreach (GroundThing thing in Ground.All)
        {
            const float Tiles = 0.5f;
            blocks.DrawBlock(frame, thing.Place - new Vector2(0f, Tiles / 2f), new Vector2(Tiles), file.Colors[thing.Stack.Thing], Vector2.Zero);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
        DrawWorn(frame, feet, size);

        if (Page is not null)
        {
            InventoryHint? hint = Page.Told is SquarePlace place ? hints[Grids[place].Thing] : null;
            pagePainter.Draw(frame, Page, hint, nameKeys: tools.NameControls);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("speed", Speed);
        state.Add("lying", string.Join(", ", Ground.All.Select(thing => thing.Stack.Thing)));
        state.Add("isBagOpen", Page is not null);
        Page?.ReportState(state.AddGroup("bag"));
    }

    /// <summary>The chest can only be used beside it. Everything else is always there.</summary>
    public bool IsOpen(int grid)
    {
        return grid != chest || Vector2.Distance(chestTile.Center, Player.Feet) <= file.WithinTiles * 1.5f;
    }

    public int FindGoal(SquarePlace place)
    {
        return place.Grid == bag ? chest : bag;
    }

    /// <summary>To use something is to put it on, or to take it off.</summary>
    public InventoryReply Use(SquarePlace place)
    {
        return InventoryReply.From(Grids.Send(place, place.Grid == worn ? bag : worn));
    }

    public InventoryReply PutDown(SquarePlace place)
    {
        MoveAnswer answer = Grids.Take(place, out ThingStack taken);

        if (answer == MoveAnswer.Done)
        {
            Ground.Lay(taken, Player.Feet, isPutDown: true);
        }

        return InventoryReply.From(answer);
    }

    public void Dispose()
    {
        font.Dispose();

        foreach (Texture picture in pictures.Values)
        {
            picture.Dispose();
        }
    }

    private Walker CreatePlayer(Vector2 feet)
    {
        countedChanges = Grids.ChangeCount;
        Speed = CountSpeed(ListWorn());
        return new Walker(map, file.Player with { TilesPerSecond = Speed }, feet, tools.StepsPerSecond);
    }

    private IEnumerable<string> ListWorn()
    {
        return Grids.GetSquares(worn).ToArray().Where(stack => !stack.IsEmpty).Select(stack => stack.Thing);
    }

    private float CountSpeed(IEnumerable<string> wornThings)
    {
        NumberSource[] sources = [.. wornThings.Select(thing => new NumberSource(thing, Group: 0, Count: 1, file.Worn.GetValueOrDefault(thing, [])))];
        return NumberCounter.Count(file.Numbers, sources)[BagFile.Speed].Value;
    }

    private InventoryHint CreateHint(string name, InventoryThing thing)
    {
        return file.Worn.ContainsKey(name)
            ? new InventoryHint(thing.Name, thing.About, Lines: [new InventoryHintLine(WriteSpeed(file.Texts.Speed, CountSpeed([name])), Sign: 1)])
            : new InventoryHint(thing.Name, thing.About);
    }

    /// <summary>Each thing that the player wears is a line in its color, the first at the top of the block.</summary>
    private void DrawWorn(Frame frame, Vector2 feet, Vector2 size)
    {
        ReadOnlySpan<ThingStack> squares = Grids.GetSquares(worn);

        for (int square = 0; square < squares.Length; square++)
        {
            if (!squares[square].IsEmpty)
            {
                float height = size.Y * (1f - ((square + 0.5f) / squares.Length));
                Vector2 middle = feet + new Vector2(0f, height);
                Vector2 half = new(size.X / 2f, 0f);
                tools.Blocks.DrawLine(frame, middle - half, middle + half, file.Colors[squares[square].Thing]);
            }
        }
    }

    private void PlaySound(InventoryDeed deed)
    {
        if (deed != InventoryDeed.None)
        {
            tools.Mixer.PlayEffect(deed == InventoryDeed.Refused ? refusedSound : moveSound);
        }
    }

    private static string WriteSpeed(string text, float speed)
    {
        return text.Replace("{speed}", speed.ToString("0.#", CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
