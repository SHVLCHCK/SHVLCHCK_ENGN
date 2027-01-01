// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Moving.FromAbove;

/// <summary>The player walks around on a map, and a small block finds its way to the player.</summary>
internal sealed class FromAboveSpace : ISpace
{
    private readonly FromAboveFile file;
    private readonly BlockPainter blocks;
    private readonly TileMap map;
    private readonly WayFinder wayToPlayer;
    private readonly LevelCamera camera;

    public FromAboveSpace(SpaceTools tools)
    {
        blocks = tools.Blocks;
        file = tools.Data.Read(FromAboveFile.FileName, FromAboveFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, FromAboveFile.FileName, file.Map);
        Player = new Walker(map, file.Player, FindFeet("player"), tools.StepsPerSecond);
        Follower = new Walker(map, file.Follower, FindFeet("follower"), tools.StepsPerSecond);
        wayToPlayer = new WayFinder(map, file.Follower.Box);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
    }

    public Walker Player { get; }

    public Walker Follower { get; }

    public string TopText => file.TopText;

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"), isSlow: input.IsDown("walk-slowly"));
        StepFollower();
        camera.Follow(Player.Feet, input.ScreenSize);
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);
        DrawWalker(frame, Follower, file.Follower.Box, blocks.Look.Friend, blend);
        DrawWalker(frame, Player, file.Player.Box, blocks.Look.Player, blend);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("follower", Follower.Feet);
        state.Add("tilesToPlayer", wayToPlayer.CountTilesLeft(Follower.Feet));
    }

    private void StepFollower()
    {
        // The goal is the middle of the player's box, because the feet can be on the edge between two tiles.
        wayToPlayer.SetGoal(Player.Feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f));
        bool isNear = Vector2.Distance(Follower.Feet, Player.Feet) <= file.FollowerDistance;

        if (!isNear && wayToPlayer.FindNextFeet(Follower.Feet) is Vector2 next)
        {
            Follower.StepTo(next);
        }
        else
        {
            // Without a step, the block would tremble, because its place before this one would stay behind.
            Follower.Step(Vector2.Zero);
        }
    }

    private void DrawWalker(Frame frame, Walker walker, BoxSize box, Color color, float blend)
    {
        Vector2 feet = Vector2.Lerp(walker.PreviousFeet, walker.Feet, blend);
        blocks.DrawBlock(frame, feet, new Vector2(box.TilesWide, box.TilesHigh), color, walker.Facing.GetDirection());
    }

    private Vector2 FindFeet(string mark)
    {
        return map.FindTile(mark, FromAboveFile.FileName).BottomCenter;
    }
}
