// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Story.FirstTimeTips;

/// <summary>The player walks around, and a tip shows when something new is beside them. The engine remembers what was read.</summary>
internal sealed class TipsSpace : ISpace
{
    private const string Thing = "thing";
    private const string Door = "door";
    private const string Danger = "danger";
    private const string Walk = "walk";
    private const string Slowly = "slowly";

    private static readonly string[] TipNames = [Danger, Door, Thing, Walk, Slowly];

    private readonly SpaceTools tools;
    private readonly TipsSpaceFile file;
    private readonly TileMap map;
    private readonly Camera camera;
    private readonly Sound takeSound;
    private readonly List<TileMark> left;
    private bool hasWalked;

    public TipsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(TipsSpaceFile.FileName, TipsSpaceFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, TipsSpaceFile.FileName, file.Map);
        Tips = Shvlchck.Tips.FirstTimeTips.Load(
            tools.Data, TipsSpaceFile.TipsFileName, new SafePlayerFiles(tools.PlayerFiles), tools.StepsPerSecond, TipNames);
        Player = new Walker(map, file.Player, map.FindTile("player", TipsSpaceFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = Camera.CreateForMap(map.Columns, map.Rows, tilesAround: 1f);
        takeSound = Sound.Load(tools.Data, file.TakeSound);
        left = [.. map.Marks.Where(mark => mark.Name is Thing or Door or Danger)];
    }

    public Shvlchck.Tips.FirstTimeTips Tips { get; }

    public Walker Player { get; }

    /// <summary>What can still be taken, opened or is dangerous.</summary>
    public IReadOnlyList<TileMark> Left => left;

    public string TopText
    {
        get
        {
            int read = TipNames.Count(Tips.WasRead);
            return Tips.Text is string tip ? file.Texts.Tip.Fill(("tip", tip))
                : !Tips.AreOn ? file.Texts.Off
                : read == TipNames.Length ? file.Texts.AllRead
                : file.Texts.Top.Fill(("read", read), ("all", TipNames.Length));
        }
    }

    public string HelpText => Tips.AreOn ? file.Texts.Help : file.Texts.HelpOff;

    public void Step(InputState input)
    {
        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");
        hasWalked |= way != Vector2.Zero;
        Player.Step(way, isSlow: input.IsDown("walk-slowly"));

        if (input.WasPressed("change"))
        {
            Tips.AreOn = !Tips.AreOn;
        }

        // The same key reads a tip and uses things, so it does only one of them at once.
        if (Tips.Current is not null)
        {
            StepTip(input.WasPressed("use") || input.WasPressed("press"));
        }
        else if (input.WasPressed("use") && left.Find(mark => mark.Name != Danger && IsNear(mark)) is TileMark near)
        {
            Take(near);
        }

        SayWhatIsNeeded();
        Tips.Step();
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera);
        blocks.DrawMap(frame, map);

        foreach (TileMark mark in left)
        {
            if (mark.Name == Danger)
            {
                blocks.DrawGround(frame, new Vector2(mark.Column, mark.Row), Vector2.One, blocks.Look.Warning);
            }
            else
            {
                blocks.DrawThing(frame, mark, mark.Name == Door ? blocks.Look.Door : blocks.Look.Thing, mark.Name == Door ? 1f : 0.5f);
            }

            // A white frame shows what the tip is about.
            if (mark.Name == Tips.Current && IsNear(mark))
            {
                blocks.DrawFrame(frame, new Vector2(mark.Column, mark.Row), Vector2.One, blocks.Look.Mark);
            }
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("left", left.Count(mark => mark.Name != Danger));
        Tips.ReportState(state.AddGroup("tips"));
    }

    /// <summary>A tip goes away when it was read. When the player leaves what it is about, it comes again the next time.</summary>
    private void StepTip(bool isRead)
    {
        bool isAboutMark = Tips.Current is Thing or Door or Danger;

        if (isRead)
        {
            Tips.Close();
        }
        else if (isAboutMark && !left.Exists(mark => mark.Name == Tips.Current && IsNear(mark)))
        {
            Tips.Interrupt();
        }
    }

    /// <summary>The rules of this game for which tip would help now. The engine chooses the most important one that was not read.</summary>
    private void SayWhatIsNeeded()
    {
        foreach (TileMark mark in left)
        {
            if (IsNear(mark))
            {
                Tips.Need(mark.Name);
            }
        }

        // Nobody needs to know how to walk slowly before they have walked at all.
        Tips.Need(hasWalked && Tips.WasRead(Walk) ? Slowly : Walk);
    }

    private void Take(TileMark mark)
    {
        left.Remove(mark);
        map.SetShape(mark.Column, mark.Row, TileShape.Empty);
        tools.Mixer.PlayEffect(takeSound);
    }

    private bool IsNear(TileMark mark)
    {
        Vector2 middle = Player.Feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f);
        return Vector2.Distance(mark.Center, middle) <= file.WithinTiles;
    }
}
