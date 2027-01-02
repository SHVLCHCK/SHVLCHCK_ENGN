// 270101_code
// 261231_documentation
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;
using Shvlchck.Travel;

namespace Shvlchck.Games.Spaces.Moving.BetweenAreas;

/// <summary>The player walks onto a colored tile, the picture gets dark, and the player stands in another area.</summary>
internal sealed class BetweenAreasSpace : ISpace
{
    private readonly BetweenAreasFile file;
    private readonly SpaceTools tools;
    private readonly Dictionary<string, Area> areas;
    private readonly Sound leaveSound;
    private ExitWatcher exits;
    private LevelCamera camera;
    private AreaJourney? journey;

    public BetweenAreasSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(BetweenAreasFile.FileName, BetweenAreasFile.Format);
        areas = file.Areas.ToDictionary(name => name, name => new Area(tools.Data, name));

        // An exit that leads nowhere is a mistake now, and not when a player gets there.
        ExitCheck.ThrowIfWrong(tools.Data, areas.Values.Select(area => area.Links));
        leaveSound = Sound.Load(tools.Data, file.LeaveSound);
        Arrive(file.Areas[0], "player");
    }

    public Area Area { get; private set; }

    public Walker Player { get; private set; }

    public bool IsOnTheWay => journey is not null;

    public string TopText => file.TopText.Replace("{area}", Area.File.Name, StringComparison.Ordinal);

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        if (journey is null)
        {
            Walk(input);
        }
        else
        {
            GoOnWithJourney(journey);
        }

        camera.Follow(Player.Feet, input.ScreenSize);
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, Area.Map);

        foreach (TileMark mark in Area.Map.Marks.Where(mark => Area.File.Exits.ContainsKey(mark.Name)))
        {
            blocks.DrawThing(frame, mark, Area.File.ExitColor);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());

        if (journey is not null)
        {
            blocks.CoverPicture(frame, file.Fade.Color, journey.Cover);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("area", Area.FileName);
        state.Add("player", Player.Feet);
        state.Add("isOnTheWay", IsOnTheWay);
    }

    private void Walk(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));

        if (exits.Step(FindMark(Player.Feet)) is AreaExit exit)
        {
            journey = new AreaJourney(exit, file.Fade, tools.StepsPerSecond);
            tools.Mixer.PlayEffect(leaveSound);
        }
    }

    /// <summary>The other area begins while the picture is covered, so nobody sees the change.</summary>
    private void GoOnWithJourney(AreaJourney now)
    {
        now.Step();

        // The player comes to a stand. Without this step, the block would tremble.
        Player.Step(Vector2.Zero);

        if (now.IsTimeToChangeArea)
        {
            Arrive(now.Exit.LeadsTo, now.Exit.Place);
        }

        if (now.IsOver)
        {
            journey = null;
        }
    }

    [MemberNotNull(nameof(Area), nameof(Player), nameof(exits), nameof(camera))]
    private void Arrive(string areaFileName, string place)
    {
        Area = areas[areaFileName];
        Vector2 feet = Area.Map.FindTile(place, areaFileName).BottomCenter;
        Player = new Walker(Area.Map, file.Player, feet, tools.StepsPerSecond);

        // The watcher knows where the player arrives, so that a player on an exit does not go back at once.
        exits = new ExitWatcher(Area.File.Exits, FindMark(feet));
        camera = file.View.CreateCamera(Area.Map.Size, feet, tools.StepsPerSecond);
    }

    private string? FindMark(Vector2 feet)
    {
        return Area.Map.FindMark(feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f));
    }
}
