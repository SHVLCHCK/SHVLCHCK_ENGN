// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A fight of blocks in which the player is the smith from the library of pictures already.</summary>
internal sealed class SmithFightGame(GameStart start) : Game
{
    private const int StepsPerSecond = 60;
    private static readonly Vector2 Body = new(0.8f, 0.8f);

    private TileMap? map;
    private Fight? fight;
    private Fighter? player;
    private EnemyGroup? enemies;
    private FightPainter? painter;
    private WalkingPicture? playerPicture;

    protected override void Load(GameDevices devices)
    {
        map = new TileMap(new TileShape[12, 20]);
        MovesFile moves = MovesFile.Load(start.Data, "fights/from-above/placeholder_moves.json");
        fight = new Fight(StepsPerSecond, map.IsLineFree);
        EnemiesFile kinds = EnemiesFile.Load(start.Data, "fights/from-above/placeholder_enemies.json", moves);
        enemies = new EnemyGroup(fight, kinds, map, new RandomNumbers(0), StepsPerSecond);
        FighterSettings settings = new()
        {
            Health = 6,
            WhenHit = new WhenHit { DazedSeconds = 0.2f, StopsMove = true },
            BeatenSeconds = 1f,
        };
        player = fight.Add(FightSide.Players, settings, moves, Body, new Vector2(10f, 6f), "player");

        MapFigureLook look = new() { Animations = ["pictures/smith/smith.json"], ShadowTilesWide = 0.9f, ShadowTilesDown = 0.05f };
        playerPicture = new WalkingPicture(start.Data, look, devices.Graphics, StepsPerSecond);
        BlockPainter blocks = new PlaceholderPainters(start.Data, devices.Graphics, StepsPerSecond).Blocks;
        painter = new FightPainter(blocks, shotLineTiles: 0.8f) { DrawPicture = DrawPlayer };
    }

    protected override void Update(StepTime time, InputState input)
    {
        fight!.BeginStep();
        player!.MoveTo(player.Feet);
        fight.EndStep();
        playerPicture!.Step(player.Aim, Vector2.Distance(player.PreviousFeet, player.Feet));
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(new Camera { ViewHeight = map!.Rows, Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f) });
        painter!.Draw(frame, map, fight!, player!, enemies!, frame.Blend);
    }

    private bool DrawPlayer(Frame frame, Fighter fighter, float blend)
    {
        if (fighter != player || fighter.IsBeaten)
        {
            return false;
        }

        playerPicture!.Draw(frame, Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend), blend);
        return true;
    }
}
