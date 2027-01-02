// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Records;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Menus.SavingAndBestResults;

/// <summary>The player takes all blocks as fast as possible. The game can be saved in the middle, and the best times are kept.</summary>
internal sealed class SavingSpace : ISpace, IDisposable
{
    /// <summary>The name of the list in <c>placeholder_records.json</c>. The results of players are kept under it.</summary>
    private const string TimesList = "all-blocks";

    /// <summary>The name of the number in the memory of a saved game. Steps are whole numbers, and seconds are not.</summary>
    private const string StepsNumber = "steps";

    private readonly SpaceTools tools;
    private readonly SavingFile file;
    private readonly TileMap map;
    private readonly TileMark[] blocks;
    private readonly LevelCamera camera;
    private readonly GameRecords records;
    private readonly MenuStyle style;
    private readonly Font font;
    private readonly MenuPainter painter;
    private readonly Sound takeSound;
    private readonly Sound saveSound;
    private GameMemory memory = new();
    private int steps;
    private Menu<SavingLine>? page;
    private ResultsMenu? results;

    public SavingSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(SavingFile.FileName, SavingFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, SavingFile.FileName, file.Map);
        blocks = [.. map.FindMarks("block")];
        Slots = new SaveSlots(tools.PlayerFiles, count: 2);
        records = GameRecords.Load(tools.Data, SavingFile.RecordsFileName, new SafePlayerFiles(tools.PlayerFiles), [TimesList]);
        Player = CreatePlayer();
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        style = tools.Data.Read(MenusFile.FileName, MenusFile.Format).Style;
        _ = CreatePage();
        font = Font.Load(tools.Data, style.Font, tools.Graphics);
        painter = new MenuPainter(style, font, tools.Graphics);
        takeSound = Sound.Load(tools.Data, file.TakeSound);
        saveSound = Sound.Load(tools.Data, file.SaveSound);
    }

    public Walker Player { get; private set; }

    public SaveSlots Slots { get; }

    /// <summary>The blocks that nobody has taken yet.</summary>
    public IEnumerable<TileMark> BlocksLeft => blocks.Where(block => !memory.HasFact(NameFact(block)));

    public double Seconds => (double)steps / tools.StepsPerSecond;

    public bool IsPageOpen => page is not null;

    public bool AreResultsOpen => results is not null;

    public bool KeepsAllKeys => IsPageOpen || AreResultsOpen;

    public string TopText => KeepsAllKeys ? "" : file.TopText.Fill(("left", BlocksLeft.Count()), ("time", Format(Seconds)));

    public string HelpText => KeepsAllKeys ? "" : file.HelpText;

    public IReadOnlyList<GameResult> GetResults()
    {
        return records.GetResults(TimesList);
    }

    public void Step(InputState input)
    {
        if (results is not null)
        {
            results = results.Step(input).IsLeaving ? null : results;
        }
        else if (page is not null)
        {
            StepPage(page, MenuInput.Read(input));
        }
        else if (input.WasPressed("use"))
        {
            page = CreatePage();
        }
        else
        {
            steps++;
            Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
            camera.Follow(Player.Feet, input.ScreenSize);
            TakeBlocks();
        }
    }

    public void Draw(Frame frame, float blend)
    {
        float moment = KeepsAllKeys ? 1f : blend;
        frame.UseCamera(camera.GetCamera(moment, frame.ScreenSize));
        tools.Blocks.DrawMap(frame, map);

        foreach (TileMark block in BlocksLeft)
        {
            tools.Blocks.DrawThing(frame, block, tools.Blocks.Look.Thing, 0.5f);
        }

        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, moment);
        tools.Blocks.DrawBlock(frame, feet, size, tools.Blocks.Look.Player, Player.Facing.GetDirection());

        if (results is not null)
        {
            painter.Draw(frame, results);
        }
        else if (page is not null)
        {
            painter.Draw(frame, page);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("blocksLeft", BlocksLeft.Count());
        state.Add("seconds", Seconds);
        page?.ReportState(state);
        results?.ReportState(state);
        records.ReportState(state);
    }

    public void Dispose()
    {
        font.Dispose();
    }

    private static string NameFact(TileMark block)
    {
        return $"taken {block.Column} {block.Row}";
    }

    private void TakeBlocks()
    {
        foreach (TileMark block in BlocksLeft.Where(block => Vector2.Distance(block.BottomCenter, Player.Feet) < 0.8f).ToArray())
        {
            memory.AddFact(NameFact(block));
            tools.Mixer.PlayEffect(takeSound);
        }

        if (!BlocksLeft.Any())
        {
            // Offering saves the result at once.
            int? place = records.Offer(TimesList, Seconds);
            results = ResultsMenu.AfterGame(file.ResultsPage, style, CreateList(), Format(Seconds), place);
            BeginAgain(new GameMemory(), place: null);
        }
    }

    private void StepPage(Menu<SavingLine> open, in MenuInput input)
    {
        SavingLine? chosen = input.IsBackPressed ? SavingLine.Back : open.Step(input).Chosen;
        page = chosen is null ? open : null;

        switch (chosen)
        {
            case SavingLine.SaveFirst or SavingLine.SaveSecond:
                Save(slot: chosen == SavingLine.SaveFirst ? 0 : 1);
                break;

            case SavingLine.LoadFirst or SavingLine.LoadSecond:
                Load(slot: chosen == SavingLine.LoadFirst ? 0 : 1);
                break;

            case SavingLine.Results:
                results = new ResultsMenu(file.ResultsPage, style, [CreateList()]);
                break;
        }
    }

    private void Save(int slot)
    {
        memory.SetNumber(StepsNumber, steps);
        Slots.Save(slot, memory, new SavedPlace(file.Page.Heading, SavingFile.FileName, Player.Feet.X, Player.Feet.Y, Player.Facing.ToString()));
        tools.Mixer.PlayEffect(saveSound);
    }

    /// <summary>An empty slot changes nothing.</summary>
    private void Load(int slot)
    {
        if (Slots.GetGame(slot) is SavedGame saved)
        {
            BeginAgain(new GameMemory(saved), new Vector2(saved.X, saved.Y));
            tools.Mixer.PlayEffect(saveSound);
        }
    }

    private void BeginAgain(GameMemory with, Vector2? place)
    {
        memory = with;
        steps = memory.GetNumber(StepsNumber) ?? 0;
        Player = CreatePlayer();

        if (place is Vector2 feet)
        {
            Vector2 begin = Player.Feet;
            Player.PlaceAt(feet);

            // The map can have another wall since the game was saved.
            Player.PlaceAt(Player.IsFree ? feet : begin);
        }
    }

    private Walker CreatePlayer()
    {
        return new Walker(map, file.Player, map.FindTile("player", SavingFile.FileName).BottomCenter, tools.StepsPerSecond);
    }

    private Menu<SavingLine> CreatePage()
    {
        MenuItem<SavingLine>[] lines = [.. file.Page.Items.Select(
            item => item with { Text = item.Text.Fill(("saved", DescribeSlot(item.Action is SavingLine.SaveFirst or SavingLine.LoadFirst ? 0 : 1))) })];
        return new Menu<SavingLine>(file.Page with { Items = lines }, style);
    }

    private string DescribeSlot(int slot)
    {
        return Slots.GetGame(slot) is not SavedGame saved
            ? file.EmptyText
            : file.UsedText.Fill(
                ("count", saved.Facts.Count),
                ("time", Format((double)saved.Numbers.GetValueOrDefault(StepsNumber) / tools.StepsPerSecond)));
    }

    private ResultsList CreateList()
    {
        return new ResultsList(file.ResultsName, [.. GetResults().Select(result => new ResultLine(Format(result.Value)))]);
    }

    private string Format(double seconds)
    {
        return records.Format(TimesList, seconds);
    }
}
