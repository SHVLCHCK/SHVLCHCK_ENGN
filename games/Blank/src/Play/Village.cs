// 270101_code
// 270101_documentation
// Only with the pictures.
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Blank.Play;

/// <summary>Somebody who walks through a small village. All pictures are from the library.</summary>
internal sealed class Village : IDisposable
{
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly MapGround ground;
    private readonly MapOrder order = new();
    private readonly WalkingPicture playerPicture;

    public Village(SpaceTools tools)
    {
        VillageFile file = tools.Data.Read(VillageFile.FileName, VillageFile.Format);
        HelpText = file.HelpText;
        map = TileMap.LoadFromAbove(tools.Data, VillageFile.FileName, file.Map);
        ground = MapGround.Load(tools.Data, VillageFile.GroundFileName, map, tools.Graphics);
        Player = new Walker(map, file.Player, map.FindTile("player", VillageFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);

        // Another person of the library is only another name in the file.
        playerPicture = new WalkingPicture(tools.Data, file.PlayerLook, tools.Graphics, tools.StepsPerSecond);
    }

    public Walker Player { get; }

    public string HelpText { get; }

    public void Step(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        camera.Follow(Player.Feet, input.ScreenSize);

        playerPicture.Step(Player.Facing.GetDirection(), Vector2.Distance(Player.PreviousFeet, Player.Feet));
    }

    /// <summary>Whoever stands further down is in front of everything above, such as of a tree.</summary>
    public void Draw(Frame frame, float blend)
    {
        Camera view = camera.GetCamera(blend, frame.ScreenSize);
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        frame.UseCamera(view);

        order.Clear();
        ground.Draw(frame, TilesInView.Find(view, frame.ScreenSize), order);
        order.AddFigure(number: 0, feet.Y);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            if (!ground.DrawStanding(frame, order[index]))
            {
                playerPicture.Draw(frame, feet, blend);
            }
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("movement", playerPicture.Movement);
    }

    public void Dispose()
    {
        ground.Dispose();
        playerPicture.Dispose();
    }
}
