// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Numbers;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.QuestsAndThings.Upgrades;

/// <summary>Which of the offered upgrades a line of the page is.</summary>
internal enum OfferLine
{
    First,
    Second,
    Third,
}

/// <summary>The player collects blocks, and chooses one of three upgrades for every few of them.</summary>
internal sealed class UpgradesSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly UpgradesFile file;
    private readonly UpgradeOffers offers;
    private readonly TileMap map;
    private readonly TileMark[] places;
    private readonly List<TileMark> lying = [];
    private readonly LevelCamera camera;
    private readonly MenuStyle pageStyle;
    private readonly Font font;
    private readonly MenuPainter pagePainter;
    private readonly Sound takeSound;
    private readonly Sound chooseSound;
    private IReadOnlyDictionary<string, NumberResult> numbers;
    private Menu<OfferLine>? page;
    private int collected;

    public UpgradesSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(UpgradesFile.FileName, UpgradesFile.Format);

        foreach (string number in new[] { UpgradesFile.Speed, UpgradesFile.Reach, UpgradesFile.Worth })
        {
            _ = file.Numbers.ContainsKey(number) ? number : throw DataMistake.In(UpgradesFile.FileName, $"'numbers' needs '{number}'.");
        }

        offers = UpgradeOffers.Create(file.Numbers, file.Upgrades);
        UpgradesCheck.ThrowIfWrong(tools.Data, UpgradesFile.FileName, offers);
        numbers = offers.CountNumbers(Owned);

        map = TileMap.LoadFromAbove(tools.Data, UpgradesFile.FileName, file.Map);
        places = [.. map.FindMarks("block")];

        if (places.Length <= file.BlocksLying)
        {
            throw DataMistake.In(UpgradesFile.FileName, "The map needs more tiles with the mark 'block' than 'blocksLying' says.");
        }

        while (lying.Count < file.BlocksLying)
        {
            LayBlock();
        }

        Player = CreatePlayer(map.FindTile("player", UpgradesFile.FileName).BottomCenter);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        pageStyle = tools.Data.Read(MenusFile.FileName, MenusFile.Format).Style;
        font = Font.Load(tools.Data, pageStyle.Font, tools.Graphics);
        pagePainter = new MenuPainter(pageStyle, font, tools.Graphics);
        takeSound = Sound.Load(tools.Data, file.TakeSound);
        chooseSound = Sound.Load(tools.Data, file.ChooseSound);
    }

    public Walker Player { get; private set; }

    /// <summary>How often the player has each upgrade.</summary>
    public IReadOnlyDictionary<string, int> Owned { get; private set; } = new Dictionary<string, int>();

    /// <summary>The names of the upgrades that the player can choose now. It is empty while the player walks.</summary>
    public IReadOnlyList<string> Offered { get; private set; } = [];

    /// <summary>Where the blocks lie.</summary>
    public IReadOnlyList<TileMark> Lying => lying;

    public string TopText
    {
        get
        {
            string owned = string.Join(", ", Owned.Select(upgrade => $"{file.Upgrades[upgrade.Key].Text} x{upgrade.Value}"));
            string text = file.Upgrades.Keys.Any(name => offers.IsUseful(name, Owned)) ? file.TopText : file.AllOwnedText;
            return page is not null ? "" : text.Fill(("count", file.WorthPerUpgrade - collected), ("owned", owned.Length == 0 ? "-" : owned));
        }
    }

    public string HelpText => page is null ? file.HelpText : "";

    public void Step(InputState input)
    {
        if (page is not null)
        {
            Choose(page.Step(MenuInput.Read(input)));
        }
        else
        {
            Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
            TakeBlocks();
        }

        camera.Follow(Player.Feet, input.ScreenSize);
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);

        foreach (TileMark block in lying)
        {
            blocks.DrawThing(frame, block, blocks.Look.Thing, 0.5f);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
        blocks.DrawRing(frame, feet + new Vector2(0f, size.Y / 2f), numbers[UpgradesFile.Reach].Value, blocks.Look.Ledge);

        if (page is not null)
        {
            pagePainter.Draw(frame, page);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("collected", collected);
        state.Add("offered", string.Join(", ", Offered));

        foreach ((string name, NumberResult number) in numbers)
        {
            state.Add(name, number.Value);
        }
    }

    public void Dispose()
    {
        font.Dispose();
    }

    private void TakeBlocks()
    {
        Vector2 middle = Player.Feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f);
        int taken = lying.RemoveAll(block => Vector2.Distance(block.Center, middle) <= numbers[UpgradesFile.Reach].Value);

        if (taken == 0)
        {
            return;
        }

        tools.Mixer.PlayEffect(takeSound);
        collected += taken * (int)numbers[UpgradesFile.Worth].Value;

        while (lying.Count < file.BlocksLying)
        {
            LayBlock();
        }

        if (collected >= file.WorthPerUpgrade)
        {
            collected = 0;
            OpenPage();
        }
    }

    /// <summary>A new block never lies where one is already, and never beside the player.</summary>
    private void LayBlock()
    {
        TileMark[] free = [.. places.Where(place => !lying.Contains(place))];
        TileMark[] far = [.. free.Where(place => Player is null || Vector2.Distance(place.Center, Player.Feet) > 3f)];
        lying.Add(tools.Random.Pick(far.Length > 0 ? far : free));
    }

    /// <summary>The engine offers only upgrades that still change something.</summary>
    private void OpenPage()
    {
        Offered = offers.Choose(Owned, Enum.GetValues<OfferLine>().Length, tools.Random.NextInteger(0, int.MaxValue));

        if (Offered.Count == 0)
        {
            return;
        }

        page = new Menu<OfferLine>(
            new MenuScreen<OfferLine>
            {
                Heading = file.Page.Heading,
                HeadingTop = file.Page.HeadingTop,
                Note = file.Page.Note,
                NoteTop = file.Page.NoteTop,
                ItemsTop = file.Page.ItemsTop,
                Items = [.. Offered.Select((name, line) => new MenuItem<OfferLine> { Text = file.Upgrades[name].Text, Action = (OfferLine)line })],
            },
            pageStyle);
    }

    private void Choose(MenuResponse<OfferLine> response)
    {
        if (!response.HasChosen || response.Chosen is not OfferLine line)
        {
            return;
        }

        Owned = UpgradeOffers.AddOne(Owned, Offered[(int)line]);
        numbers = offers.CountNumbers(Owned);
        Offered = [];
        page = null;
        Vector2 direction = Player.Facing.GetDirection();
        Player = CreatePlayer(Player.Feet);
        Player.TurnTo(direction);
        tools.Mixer.PlayEffect(chooseSound);
    }

    private Walker CreatePlayer(Vector2 feet)
    {
        return new Walker(map, file.Player with { TilesPerSecond = numbers[UpgradesFile.Speed].Value }, feet, tools.StepsPerSecond);
    }
}
