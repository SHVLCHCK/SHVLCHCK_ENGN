// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The meadow with the rats and the boar, seen in 3D. Only the warnings on the ground are drawn.</summary>
internal sealed class SignsGame : Game
{
    private const int StepsPerSecond = 60;

    private static readonly AttackSignLook Look = new()
    {
        Area = new Color(1f, 0.45f, 0.1f, 0.25f),
        Growing = new Color(1f, 0.45f, 0.1f, 0.5f),
        Line = new Color(1f, 0.75f, 0.3f),
        LineWidth = 0.06f,
        Hits = new Color(1f, 1f, 0.8f),
    };

    // Places in the fight are flat. The second part says where such a place is in the world of the game.
    private readonly AttackSigns signs = new(Look, RoomShapes.ToWorld);
    private readonly Camera camera = new();
    private readonly TileMap map;
    private readonly Fight fight;
    private readonly EnemyGroup enemies;
    private readonly Fighter hero;

    public SignsGame(GameStart start)
    {
        MeadowFile file = start.Data.Read(MeadowFile.FileName, MeadowFile.Format);
        map = TileMap.Load(start.Data, MeadowFile.FileName, file.Map, "map");
        map.IsSolidAboveAndBelow = true;
        MovesFile moves = MovesFile.Load(start.Data, "moves.json");
        fight = new Fight(StepsPerSecond, map.IsLineFree);
        enemies = new EnemyGroup(fight, EnemiesFile.Load(start.Data, "enemies.json", moves), map, start.Random, StepsPerSecond);
        Vector2 boar = map.FindMarks("boar").First().Center;
        hero = fight.Add(FightSide.Players, file.Hero, moves, new Vector2(0.6f, 0.4f), boar - new Vector2(2.5f, 0f), "hero");
        enemies.Add("boar", boar);
        camera.LookFrom(RoomShapes.ToWorld(hero.Center) + new Vector3(0f, 9f, 7f), RoomShapes.ToWorld(hero.Center));
    }

    public bool HasWarned { get; private set; }

    protected override void Update(StepTime time, InputState input)
    {
        if (!HasWarned && fight.BeginStep())
        {
            enemies.Step(hero);
            fight.EndStep();
            signs.Step(fight, enemies.All, map.IsLineFree);
            HasWarned = enemies.All[0].Fighter is { Part: WarnPart, PartProgress: > 0.5f };
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(Color.Black);
        frame.UseCamera(camera);
        signs.Draw(frame);
    }
}
