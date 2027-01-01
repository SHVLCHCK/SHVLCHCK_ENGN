// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Platforming;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Moving.RunAndJump;

/// <summary>The player runs and jumps over slopes and ledges. The picture shows everything from the side.</summary>
internal sealed class RunAndJumpSpace : ISpace
{
    private readonly RunAndJumpFile file;
    private readonly SpaceTools tools;
    private readonly TileMap map;
    private readonly Vector2 size;
    private readonly LevelCamera camera;
    private readonly Sound jumpSound;

    public RunAndJumpSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(RunAndJumpFile.FileName, RunAndJumpFile.Format);
        map = TileMap.Load(tools.Data, RunAndJumpFile.FileName, file.Map);
        PlatformerSettings feel = PlatformerSettings.Load(tools.Data, RunAndJumpFile.FeelFileName, tools.StepsPerSecond);
        size = new Vector2(feel.Box.TilesWide, feel.Box.TilesHigh);
        Player = new PlatformerCharacter(
            map, feel, map.FindTile("player", RunAndJumpFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        jumpSound = Sound.Load(tools.Data, file.JumpSound);
    }

    public PlatformerCharacter Player { get; }

    public string TopText => file.TopText;

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Player.Step(new PlatformerInput(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.WasPressed("jump"),
            input.IsDown("jump"),
            input.GetStrength("move-down")));
        camera.Follow(Player.Feet, input.ScreenSize, Player.IsOnGround);

        if (Player.HasJumped)
        {
            tools.Mixer.PlayEffect(jumpSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        tools.Blocks.DrawMap(frame, map);
        tools.Blocks.DrawBlock(
            frame,
            Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend),
            size,
            tools.Blocks.Look.Player,
            Player.FacesRight ? Vector2.UnitX : -Vector2.UnitX);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("isOnGround", Player.IsOnGround);
    }
}
