// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;
using Shvlchck.MapRooms;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Figures.WithJoints;

/// <summary>A figure whose parts move at joints. It can wave while it walks, and wear a hat, without a new picture for either.</summary>
internal sealed class JointsSpace : ISpace, IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";
    private const string Wave = "wave";
    private const string Legs = "legs";

    /// <summary>A part that the figure shows only while this is chosen.</summary>
    private const string Hat = "hat";

    private readonly SpaceTools tools;
    private readonly JointsFile file;
    private readonly ShownRoom room;
    private readonly SoftSpot shadow;

    public JointsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(JointsFile.FileName, JointsFile.Format);
        TileMap map = TileMap.LoadFromAbove(tools.Data, JointsFile.FileName, file.Map);
        Player = new Walker(map, file.Player, map.FindTile("player", JointsFile.FileName).BottomCenter, tools.StepsPerSecond);
        room = tools.Rooms.CreateRoom(map, Player.Feet);
        shadow = new SoftSpot(tools.Graphics);

        JointedFigure figure = JointedFigure.Load(tools.Data, JointsFile.FigureFileName, JointsFile.MovementsFileName, tools.Graphics);
        Figure = new JointedActor(figure, Stand, FindGround(Player.Feet), Vector2.UnitY, file.TilesHigh);

        // Waving is only for the upper half. The legs go on with what they do.
        Figure.Player.UseOverFor(Legs, 0f);
    }

    public Walker Player { get; }

    public JointedActor Figure { get; }

    /// <summary>How often a foot came down.</summary>
    public int Footsteps { get; private set; }

    public string TopText => file.TopText.Fill(("below", Figure.Player.Playing), ("over", Figure.Player.PlayingOver ?? "-"));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        float seconds = 1f / tools.StepsPerSecond;
        room.Follow(Player.Feet, seconds);
        Figure.Player.Play(Player.Velocity.Length() > file.WalksFrom ? Walk : Stand);

        if (input.WasPressed("use"))
        {
            Figure.Player.PlayOver(Wave);
        }

        if (input.WasPressed("next-attack") && !Figure.Chosen.Remove(Hat))
        {
            _ = Figure.Chosen.Add(Hat);
        }

        Figure.Step(FindGround(Player.Feet), RoomShapes.ToGround(Player.Facing.GetDirection()), seconds);
        Footsteps += Figure.Player.HasReached("right-foot-down") || Figure.Player.HasReached("left-foot-down") ? 1 : 0;
    }

    public void Draw(Frame frame, float blend)
    {
        frame.Clear(tools.Blocks.Look.Outside);
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Camera view = room.Begin(frame, feet, blend);
        Vector3 ground = FindGround(feet);
        shadow.Draw(frame, ground, new Vector2(0.9f, 0.5f), darkness: 0.5f, away: room.UpOnScreen);
        Figure.Draw(frame, blend, ground, view);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("playing", Figure.Player.Playing);
        state.Add("playingOver", Figure.Player.PlayingOver);
        state.Add("footsteps", Footsteps);
    }

    public void Dispose()
    {
        room.Dispose();
    }

    /// <summary>The box of the rules lies on the ground, and the figure stands in its middle.</summary>
    private Vector3 FindGround(Vector2 feet)
    {
        return RoomShapes.ToWorld(feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f));
    }
}
